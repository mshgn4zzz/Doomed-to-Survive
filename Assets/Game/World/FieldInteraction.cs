using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class FieldInteraction
    {
        private readonly Expedition _session;
        private readonly InteractionClock _clock;
        private readonly PlayerSight _sight;
        private readonly PlayerArms _arms;
        private readonly MilaPawn _mila;
        private readonly LootYard _stock;
        private readonly Soundstage _audio;
        private readonly FieldRig _rig;
        private readonly FieldFeedback _feedback;
        private readonly FieldNames _names;
        private readonly Encounter _enemies;
        private readonly MilaOrders _orders;
        private SupplyPoint _point;
        private Collider _current;
        private bool _isReviving;
        private bool _isOutlined;

        public FieldInteraction(Expedition session, InteractionClock clock, PlayerSight sight, PlayerArms arms,
            MilaPawn mila, LootYard stock, Soundstage audio, FieldRig rig, FieldFeedback feedback, FieldNames names,
            Encounter enemies, MilaOrders orders)
        {
            _session = session;
            _clock = clock;
            _sight = sight;
            _arms = arms;
            _mila = mila;
            _stock = stock;
            _audio = audio;
            _rig = rig;
            _feedback = feedback;
            _names = names;
            _enemies = enemies;
            _orders = orders;
        }

        public string Prompt { get; private set; }
        public bool IsTalking { get; private set; }
        public WeaponPickup Pickup { get; } = new WeaponPickup();
        public SupplyPoint Handled { get; private set; }
        public float Fraction => _clock.Fraction;
        public SupplyPoint Focus => _point;
        public bool IsMila { get; private set; }

        public bool IsHoldingMila()
        {
            return IsMila && _clock.Fraction > 0 && _mila.Assist.Rescue.IsVisible;
        }

        public bool CanRequestSupply()
        {
            return _orders.CanRequest(_point);
        }

        public Vector2 ApproachMila(Vector2 movement)
        {
            if (movement.sqrMagnitude > .013f || _clock.Fraction > .45f)
            {
                return movement;
            }

            Vector3 offset = _mila.Position - _sight.Eye.position;
            offset.y = 0;
            float length = offset.magnitude;
            if (length <= 1.234f)
            {
                return movement;
            }

            Vector3 travel = Quaternion.Euler(0, -_sight.Yaw, 0) * offset.normalized;
            return new Vector2(travel.x, travel.z) * Mathf.Clamp01((length - 1.187f) * 3.06f);
        }

        public void GuideRescue(FieldInput input, float dt)
        {
            if (input.Look.sqrMagnitude > .81f || _clock.Fraction <= 0)
            {
                return;
            }

            _sight.Face(GetHelpTarget(), dt);
        }

        private Vector3 GetHelpTarget()
        {
            float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.378f, .964f, _clock.Fraction));
            return _mila.GetChest() + Vector3.up * (.568f * lift);
        }

        public void Advance(FieldInput input, float dt)
        {
            IsTalking = false;
            Handled = null;

            if (_session.Player.Body.IsDown || _session.Arms.IsAttacking() || _session.PlayerUse.IsActive ||
                _session.IsOccupiedTogether())
            {
                Clear();
                return;
            }

            if (input.IsObserving && input.IsUseHeld == false && input.IsUse == false && Pickup.IsActive == false)
            {
                Clear();
                return;
            }

            if (Pickup.IsActive)
            {
                if (Pickup.TryGrasp(dt, _sight.Eye, _session.Player.Body.Hits))
                {
                    Equip(Pickup.Rack);
                }

                return;
            }

            Collider target = Trace();

            if (target != _current || target == null && _point != null)
            {
                ChangeTarget(target);
            }

            if (input.IsPoint)
            {
                if (CanRequestSupply())
                {
                    _orders.AssignSupply(_point);
                }
                else
                {
                    _orders.SendToSight();
                }
            }

            if (_current == null)
            {
                return;
            }

            if (IsMila)
            {
                InteractWithMila(input, dt);
                return;
            }

            if (_point == null)
            {
                return;
            }

            if (_point.Station == Station.Breaker)
            {
                UseBreaker(input.IsUse);
                return;
            }

            if (_point.Station == Station.Rest || _point.Station == Station.Clinic)
            {
                HoldAtStation(input.IsUseHeld, dt);
                return;
            }

            if (input.IsUse)
            {
                Use(_point);
            }
        }

        public void Clear()
        {
            ChangeTarget(null);
            IsTalking = false;
            Pickup.Stop();
            Handled = null;
        }

        private void UseBreaker(bool isPressed)
        {
            StairLight light = _point.Breaker;

            if (light.IsReceiver)
            {
                TuneReceiver(light, isPressed);
                return;
            }

            if (isPressed)
            {
                light.SetPower(light.IsLit == false);
                Handled = _point;
                _audio.Play("impactMetal_light_001", .51f);
            }

            Prompt = "Включить свет";

            if (light.IsLit)
            {
                Prompt = "Выключить свет";
            }
        }

        private void TuneReceiver(StairLight light, bool isPressed)
        {
            const float AudibleRadius = 13;

            if (isPressed)
            {
                light.SetPower(light.IsLit == false);
                Handled = _point;
                Vector3 point = light.Mount.position;
                _audio.At("Switch", point, .69f);

                if (light.IsLit)
                {
                    _feedback.Hear(point, AudibleRadius);
                }
            }

            Prompt = "Включить телевизор   ·   шум";

            if (light.IsLit)
            {
                Prompt = "Выключить телевизор";
            }
        }

        private void HoldAtStation(bool isHeld, float dt)
        {
            float duration = 1.28f;
            Prompt = "Отдохнуть   ·   держать";

            if (_point.Station == Station.Clinic)
            {
                duration = 1.81f;
                Prompt = "Медпункт   ·   держать";
            }

            if (isHeld)
            {
                Prompt = "";
            }

            if (_clock.TryComplete(_point, isHeld, dt, duration) == false)
            {
                return;
            }

            if (_point.Station == Station.Rest)
            {
                Rest();
                return;
            }

            _session.CancelUses();
            _session.Player.Body.Restore();
            _session.Supply(_session.Player, 1);

            if (_orders.IsTogether())
            {
                _session.Mila.Body.Restore();
                _session.Supply(_session.Mila, 1);
            }

            _feedback.Tell("Силы и запасы восстановлены");
            _audio.Play("beltHandle1");
        }

        private void OutlineMila(bool isVisible)
        {
            if (_isOutlined == isVisible)
            {
                return;
            }

            _isOutlined = isVisible;
            Color edge = Color.clear;

            if (isVisible)
            {
                edge = _rig.Outline;
            }

            _mila.Actor.Ink.Highlight(edge);
        }

        private void InteractWithMila(FieldInput input, float dt)
        {
            if (_session.Mila.Body.IsDown)
            {
                OutlineMila(_clock.Fraction <= 0);
                _isReviving = true;
                Prompt = "Поднять Милу  ·  держать";

                if (_clock.Fraction > 0)
                {
                    Prompt = "";
                }

                bool isHolding = input.IsUseHeld;
                if (_clock.Fraction > .674f && isHolding == false && input.Look.sqrMagnitude < .01f)
                {
                    _sight.ReleaseHerHand();
                }

                if (_clock.Fraction > .24f && _orders.IsWithinReach() == false)
                {
                    if (_clock.Fraction > .27f || isHolding == false)
                    {
                        _clock.Clear();
                    }
                    else
                    {
                        Prompt = "Подойдите ближе";
                    }

                    return;
                }

                if (_clock.TryComplete(_mila, isHolding, dt, 2.45f) && _session.TryRescue(_session.Mila))
                {
                    _mila.Assist.Rescue.Hide();
                    _feedback.Say("Спасибо… Думала, что ты уйдёшь.", 3.2f, VoiceTone.Quiet);
                    _audio.Play("cloth2", .74f);
                }

                return;
            }

            if (_isReviving)
            {
                _isReviving = false;
                _clock.Clear();
            }

            if (_session.MilaUse.IsCamping && _orders.IsTogether())
            {
                OutlineMila(_session.MilaUse.IsSleeping);

                if (_session.MilaUse.IsApplied)
                {
                    Prompt = "";
                    return;
                }

                Prompt = "Мила   ·   остановить";
                if (_session.MilaUse.IsSleeping)
                {
                    Prompt = "Мила   ·   разбудить";
                }

                if (input.IsUse)
                {
                    bool isAutomatic = _session.MilaUse.IsAutomatic;
                    _session.MilaUse.Cancel();
                    if (isAutomatic)
                    {
                        _orders.Direct(Order.Hold);
                    }

                    _feedback.Say("Я тут. Что случилось?", 2.26f, VoiceTone.Quiet);
                    Clear();
                }

                return;
            }

            Prompt = "Мила   ·   поговорить";

            if (_session.MilaUse.IsActive || _session.Craft.IsActive || _mila.IsJumping ||
                _session.Mila.Body.Stun > 0 ||
                _orders.IsTogether() == false)
            {
                OutlineMila(false);
                Prompt = "";
                return;
            }

            bool isPromptVisible = _enemies.IsSafe() && _session.History.Pause <= 2.024f;
            OutlineMila(isPromptVisible);

            if (isPromptVisible == false)
            {
                Prompt = "";
            }

            if (input.IsUse)
            {
                IsTalking = true;
            }
        }

        private Collider Trace()
        {
            const float Reach = 3.05f;
            Transform eye = _sight.Eye;
            var ray = new Ray(eye.position, eye.forward);

            bool isDown = _session.Mila.Body.IsDown;
            if (isDown && CanHelp(eye))
            {
                return _mila.Actor.Body;
            }

            if (Physics.Raycast(ray, out RaycastHit hit, Reach, FieldRig.UseMask, QueryTriggerInteraction.Collide) &&
                hit.collider.gameObject.layer != 0)
            {
                if (isDown && hit.collider == _mila.Actor.Body)
                {
                    return null;
                }

                return hit.collider;
            }

            if (Physics.SphereCast(ray, .114f, out RaycastHit near, Reach, FieldRig.UseMask,
                QueryTriggerInteraction.Collide) && near.collider.gameObject.layer != 0 &&
                Physics.Linecast(eye.position, near.point, FieldRig.BuildingMask) == false)
            {
                if (isDown && near.collider == _mila.Actor.Body)
                {
                    return null;
                }

                return near.collider;
            }

            return null;
        }

        private bool CanHelp(Transform eye)
        {
            const float AidRange = 2.46f;
            const float MinAlignment = .845f;
            Vector3 target = GetHelpTarget();
            Vector3 gap = target - eye.position;

            if (gap.sqrMagnitude > AidRange * AidRange || Vector3.Dot(eye.forward, gap.normalized) < MinAlignment)
            {
                return false;
            }

            bool isBlocked = Physics.Linecast(eye.position, target, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore);
            return isBlocked == false;
        }

        private void ChangeTarget(Collider collider)
        {
            if (IsMila)
            {
                OutlineMila(false);
            }

            _point?.Highlight(false);
            _clock.Clear();
            _current = collider;
            IsMila = collider == _mila.Actor.Body;
            _point = _stock.Find(collider);
            _isReviving = false;
            Prompt = "";

            if (IsMila)
            {
                return;
            }

            if (_point == null)
            {
                return;
            }

            _point.Highlight(true);

            switch (_point.Station)
            {
                case Station.Supplies:
                    Prompt = _names.GetName(_point.Item) + "   ×" + _point.Amount;

                    if (_point.Drop != null)
                    {
                        Prompt = "Магазин   ·   " + Prompt;
                    }

                    break;

                case Station.Weapon:
                    Prompt = _names.GetName(_point.Weapon) + "   ·   взять";
                    if (_session.PartnerArms.IsCarrying(_point.Weapon))
                    {
                        Prompt = "У Милы   ·   забрать в арсенале";
                    }

                    break;

                case Station.Rest:
                    Prompt = "Отдохнуть   ·   держать";
                    break;

                case Station.Clinic:
                    Prompt = "Медпункт   ·   держать";
                    break;

                case Station.Porter:
                    Prompt = "Выпустить грузчика";
                    break;

                case Station.Announcer:
                    Prompt = "Выпустить глотку";
                    break;

                case Station.Pair:
                    Prompt = "Выпустить обоих";
                    break;
            }
        }

        private void Rest()
        {
            if (_enemies.IsSafe() == false)
            {
                _feedback.Tell("Сначала зачистите площадку");
                return;
            }

            _session.Player.Body.Sleep();

            if (_orders.IsTogether() && _session.Mila.Body.IsDown == false)
            {
                _session.Mila.Body.Sleep();
                _session.History.Remember(SharedMoment.SharedSleep);
                _feedback.Say("Всю ночь снились лестницы. А тебе?");
            }

            _feedback.ShowRest();
            _audio.Play("cloth1", .54f, .8f);
        }

        private void Equip(SupplyPoint point)
        {
            _session.Arms.Kit.SetOwned(point.Weapon, true);
            Weapon weapon = _session.Arms.Kit.Get(point.Weapon);
            bool isCurrent = _session.Arms.Current == weapon;
            _arms.Equip(point.Weapon);
            if (isCurrent)
            {
                _audio.Play("beltHandle1", .51f, 1.095f, Bus.Guns);
            }

            if (weapon.IsMelee)
            {
                _feedback.Tell(_names.GetName(point.Weapon));
                return;
            }

            _session.Player.Pack.Add(weapon.Ammo, weapon.Capacity * 2);
            _feedback.Tell(_names.GetName(point.Weapon) + "   ·   боезапас пополнен");
        }

        private void Use(SupplyPoint point)
        {
            switch (point.Station)
            {
                case Station.Supplies:
                    if (point.TryTake(_session.Player))
                    {
                        Handled = point;
                        _audio.Play("cloth2", .63f, Random.Range(.94f, 1.09f));
                        _feedback.Tell(_names.GetName(point.Item) + "   +" + point.Amount, 1.34f);
                        ChangeTarget(null);
                    }

                    break;

                case Station.Weapon:
                    if (_session.PartnerArms.IsCarrying(point.Weapon))
                    {
                        _feedback.Tell("Верни оружие через арсенал, чтобы снова брать его со стойки");
                        return;
                    }

                    _arms.CancelInput();
                    _session.Arms.Cancel();
                    Pickup.Start(point, _session.Player.Body.Hits);
                    ChangeTarget(null);
                    _audio.Play("cloth2", .51f);

                    break;

                case Station.Porter:
                    Handled = point;
                    _enemies.Spawn(Breed.Porter);
                    break;

                case Station.Announcer:
                    Handled = point;
                    _enemies.Spawn(Breed.Announcer);
                    break;

                case Station.Pair:
                    Handled = point;
                    _enemies.Spawn(Breed.Porter);
                    _enemies.Spawn(Breed.Announcer);
                    break;
            }
        }
    }
}
