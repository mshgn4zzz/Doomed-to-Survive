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
        public float Fraction => _clock.Fraction;
        public SupplyPoint Focus => _point;
        public bool IsMila { get; private set; }

        public void Advance(FieldInput input, float dt)
        {
            IsTalking = false;

            if (_session.Player.Body.IsDown || _session.Arms.IsAttacking())
            {
                Clear();
                return;
            }

            Collider target = Trace();

            if (target != _current)
            {
                ChangeTarget(target);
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

            if (_point.Station == Station.Rest)
            {
                if (_clock.TryComplete(_point, input.IsUseHeld, dt, 1.28f))
                {
                    Rest();
                }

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
        }

        private void InteractWithMila(FieldInput input, float dt)
        {
            if (_session.Mila.Body.IsDown)
            {
                _isReviving = true;
                Prompt = "Поднять Милу  ·  держать";

                if (_clock.TryComplete(_mila, input.IsUseHeld, dt, 2.45f) && _session.TryRescue(_session.Mila))
                {
                    _feedback.Say("Спасибо… Думала, что ты уйдёшь.", 3.2f);
                    _audio.Play("cloth2", .74f);
                }

                return;
            }

            if (_isReviving)
            {
                _isReviving = false;
                _clock.Clear();
            }

            Prompt = "Мила   ·   поговорить";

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

            if (_session.Mila.Body.IsDown && CanHelp(eye))
            {
                return _mila.Actor.Body;
            }

            if (Physics.Raycast(ray, out RaycastHit hit, Reach, FieldRig.UseMask, QueryTriggerInteraction.Collide) &&
                hit.collider.gameObject.layer != 0)
            {
                return hit.collider;
            }

            if (Physics.SphereCast(ray, .114f, out RaycastHit near, Reach, FieldRig.UseMask,
                QueryTriggerInteraction.Collide) && near.collider.gameObject.layer != 0 &&
                Physics.Linecast(eye.position, near.point, FieldRig.BuildingMask) == false)
            {
                return near.collider;
            }

            return null;
        }

        private bool CanHelp(Transform eye)
        {
            const float AidRange = 2.46f;
            const float MinAlignment = .845f;
            Vector3 target = _mila.GetChest();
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
                _mila.Actor.Ink.Highlight(Color.clear);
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
                _mila.Actor.Ink.Highlight(_rig.Outline);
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
                    break;

                case Station.Weapon:
                    Prompt = _names.GetName(_point.Weapon) + "   ·   взять";
                    break;

                case Station.Rest:
                    Prompt = "Отдохнуть   ·   держать";
                    break;

                case Station.Clinic:
                    Prompt = "Медпункт   ·   восстановиться";
                    break;

                case Station.Butcher:
                    Prompt = "Выпустить Зину";
                    break;

                case Station.Weaver:
                    Prompt = "Выпустить ткача";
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
                _feedback.Say("Всю ночь снились лестницы. А тебе?");
            }

            _feedback.ShowRest();
            _audio.Play("cloth1", .54f, .8f);
        }

        private void Use(SupplyPoint point)
        {
            switch (point.Station)
            {
                case Station.Supplies:
                    if (point.TryTake(_session.Player))
                    {
                        _audio.Play("cloth2", .63f, Random.Range(.94f, 1.09f));
                        _feedback.Tell(_names.GetName(point.Item) + "   +" + point.Amount, 1.34f);
                        ChangeTarget(null);
                    }

                    break;

                case Station.Weapon:
                    Weapon weapon = _session.Arms.Kit.Get(point.Weapon);
                    _arms.Equip(point.Weapon);

                    if (weapon.IsMelee == false)
                    {
                        _session.Player.Pack.Add(weapon.Ammo, weapon.Capacity * 2);
                        _feedback.Tell(_names.GetName(point.Weapon) + "   ·   боезапас пополнен");
                    }
                    else
                    {
                        _feedback.Tell(_names.GetName(point.Weapon));
                    }

                    break;

                case Station.Clinic:
                    _session.Player.Body.Restore();
                    _session.Supply(_session.Player, 1);

                    if (_orders.IsTogether())
                    {
                        _session.Mila.Body.Restore();
                        _session.Supply(_session.Mila, 1);
                    }

                    _feedback.Tell("Силы и запасы восстановлены");
                    _audio.Play("beltHandle1");
                    break;

                case Station.Butcher:
                    _enemies.Spawn(Breed.Butcher);
                    break;

                case Station.Weaver:
                    _enemies.Spawn(Breed.Weaver);
                    break;

                case Station.Pair:
                    _enemies.Spawn(Breed.Butcher);
                    _enemies.Spawn(Breed.Weaver);
                    break;
            }
        }
    }
}
