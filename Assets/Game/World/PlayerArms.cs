using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public class PlayerArms
    {
        private readonly Expedition _session;
        private readonly WeaponCycle _cycle;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly PaperHands _pose;
        private readonly Soundstage _audio;
        private readonly ImpactPool _effects;
        private readonly ShootingGallery _gallery;
        private readonly Encounter _encounter;
        private readonly LootYard _stock;
        private readonly FieldFeedback _feedback;
        private readonly FieldNames _names;
        private float _buffer;
        private float _empty;
        private float _recover;
        private WeaponMotion _request;
        private float _balance;

        public PlayerArms(Expedition session, PlayerMotor motor, PlayerSight sight, PaperHands pose, Soundstage audio,
            ImpactPool effects, ShootingGallery gallery, Encounter encounter, LootYard stock, FieldFeedback feedback,
            FieldNames names)
        {
            _session = session;
            _cycle = session.Arms;
            _motor = motor;
            _sight = sight;
            _pose = pose;
            _audio = audio;
            _effects = effects;
            _gallery = gallery;
            _encounter = encounter;
            _stock = stock;
            _feedback = feedback;
            _names = names;
        }

        public float Bloom => _balance;

        public void Advance(FieldInput input, float dt)
        {
            _empty -= dt;
            _recover -= dt;
            _buffer -= dt;
            _balance = Mathf.MoveTowards(_balance, 0, dt * 13.2f);
            ResolveEvents(_cycle.Advance(dt));

            if (_session.Player.Body.IsDown)
            {
                _buffer = 0;
                return;
            }

            if (input.Selected != 0)
            {
                Equip((WeaponId)(input.Selected - 1));
            }
            else if (input.Wheel != 0)
            {
                int size = _cycle.Kit.Size;
                int index = ((int)_cycle.Current.Id + input.Wheel + size) % size;
                Equip((WeaponId)index);
            }

            Weapon gun = _cycle.Current;

            if (gun.IsAutomatic && input.IsHeld == false && _request == WeaponMotion.Fire)
            {
                _buffer = 0;
            }

            if (input.IsReload && _cycle.TryReload(Random.value))
            {
                _audio.Play("MagazineOut", .53f, 1, Bus.Guns);
                _buffer = 0;
            }

            if (input.IsBash)
            {
                Buffer(WeaponMotion.Shove);
            }
            else if (gun.IsMelee && input.IsHeavy)
            {
                Buffer(WeaponMotion.Heavy);
            }
            else if (gun.IsMelee && input.IsPressed)
            {
                Buffer(WeaponMotion.Quick);
            }
            else if (gun.IsMelee == false && (input.IsPressed || gun.IsAutomatic && input.IsHeld))
            {
                Buffer(WeaponMotion.Fire);
            }

            if (_buffer > 0)
            {
                TryStart(_request);
            }
        }

        public void Equip(WeaponId slot)
        {
            if (_cycle.TryEquip(slot))
            {
                _buffer = 0;
                _audio.Play("beltHandle1", .49f, Random.Range(.94f, 1.12f), Bus.Guns);
            }
        }

        public void CancelInput()
        {
            _buffer = 0;
        }

        private void Buffer(WeaponMotion action)
        {
            _request = action;
            _buffer = .144f;

            if (_cycle.Current.IsAutomatic)
            {
                _buffer = .048f;
            }
        }

        private bool TryStart(WeaponMotion move)
        {
            if (move == WeaponMotion.Fire)
            {
                if (_cycle.TryFire())
                {
                    _buffer = 0;
                    Fire();
                    return true;
                }

                if (_cycle.Current.Loaded <= 0 && _cycle.Action == WeaponMotion.Ready && _empty <= 0)
                {
                    _empty = .39f;
                    _audio.Play("Empty", .52f, 1, Bus.Guns);
                    _feedback.Tell("Пусто.   R   Перезарядить", 1.14f);
                    _buffer = 0;
                }

                return false;
            }

            if (_cycle.TryStrike(move))
            {
                _buffer = 0;
                _feedback.CountStrike();
                float tone = 1.06f;

                switch (move)
                {
                    case WeaponMotion.Heavy:
                        tone = .74f;
                        break;

                    case WeaponMotion.Shove:
                        tone = .93f;
                        break;
                }

                _audio.Play("Swing", .52f, tone, Bus.Guns);
                return true;
            }

            if (_session.Player.Body.IsExhausted && _recover <= 0)
            {
                _feedback.Tell("Выдохлись. Дайте рукам отдохнуть", .93f);
                _recover = 1.1f;
            }

            return false;
        }

        private void ResolveEvents(CycleEvent signal)
        {
            if (signal == CycleEvent.None)
            {
                return;
            }

            if ((signal & CycleEvent.Strike) != 0)
            {
                Strike();
            }

            if ((signal & CycleEvent.Pumped) != 0)
            {
                _audio.Play("Pump", .78f, .98f, Bus.Guns);
            }

            if ((signal & CycleEvent.Insert) != 0)
            {
                if (_cycle.Current.Id == WeaponId.Pump)
                {
                    _audio.Play("Shell", .63f, 1.07f, Bus.Guns);
                }
                else
                {
                    _audio.Play("MagazineIn", .62f, 1.05f, Bus.Guns);
                }
            }

            if ((signal & CycleEvent.Loaded) != 0 && _cycle.Action == WeaponMotion.Ready)
            {
                _audio.Play("Ready", .49f, 1, Bus.Guns);
            }

            if ((signal & CycleEvent.Dropped) != 0)
            {
                Vector3 at = _motor.Position + Vector3.ProjectOnPlane(_sight.Eye.forward, Vector3.up) * .78f;
                _stock.Scatter(at, _cycle.Current.Ammo, _cycle.Dropped);
                _audio.At("Metal", at, .71f, 1.14f);
                _feedback.Tell("Не удержал магазин. Подберите его под ногами", 3);
            }
        }

        private void Fire()
        {
            Weapon gun = _cycle.Current;
            Transform eye = _sight.Eye;
            string shot = "Sidearm";
            float shake = .64f;

            switch (gun.Id)
            {
                case WeaponId.Carbine:
                    shot = "Automatic";
                    shake = .39f;
                    break;

                case WeaponId.Pump:
                    shot = "Blast";
                    shake = 1.22f;
                    break;
            }

            _audio.Play(shot, .89f, Random.Range(.968f, 1.03f), Bus.Guns);
            _effects.Fire(eye.TransformPoint(.167f, -.076f, .59f), true);
            _feedback.CountShot();
            _feedback.Hear(eye.position, 34);
            float dispersion = gun.Spread;

            if (gun.Id != WeaponId.Pump)
            {
                dispersion *= 1 + .26f * _motor.Energy + .076f * _balance;
                dispersion *= 1 - .91f * _sight.Aim;

                if (_motor.IsDucked)
                {
                    dispersion *= .71f;
                }
            }
            else
            {
                dispersion *= 1 - _sight.Aim * .28f;
            }

            for (int i = 0; i < gun.Pellets; i++)
            {
                Vector3 direction = GetTrace(i, gun.Pellets, dispersion);

                if (Physics.Raycast(eye.position, direction, out RaycastHit hit, gun.Reach, FieldRig.ShootingMask,
                    QueryTriggerInteraction.Collide))
                {
                    ResolveShot(hit, direction, gun.Damage);
                }
            }

            _balance = Mathf.Min(8, _balance + 2.71f * shake);
            _sight.Fire(_cycle.LastKick, shake);
            _pose.Shoot();
        }

        private Vector3 GetTrace(int index, int total, float cone)
        {
            Vector2 point = Vector2.zero;

            if (total > 1 && index > 0)
            {
                float angle = 2.39996f * index;
                point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Sqrt((float)index / (total - 1));
            }
            else if (total == 1 && _sight.Aim < .96f)
            {
                point = Random.insideUnitCircle;
            }

            Vector2 offset = point * Mathf.Tan(cone * Mathf.Deg2Rad);
            return _sight.Bore * new Vector3(offset.x, offset.y, 1).normalized;
        }

        private void ResolveShot(RaycastHit hit, Vector3 direction, float damage)
        {
            Threat hostile = _encounter.Find(hit.collider);

            if (hostile != null)
            {
                _encounter.Damage(hostile, damage, hit.point, direction, 0, true);
                return;
            }

            bool isTarget = hit.collider.gameObject.layer == FieldRig.TargetLayer;

            if (isTarget)
            {
                bool isWeak = _gallery.Score(hit);

                if (isWeak)
                {
                    damage *= 2.25f;
                }

                _feedback.Mark(damage, isWeak, false, true);
            }

            _effects.HitWall(hit.point, hit.normal, isTarget);
        }

        private void Strike()
        {
            Transform eye = _sight.Eye;
            float reach = _cycle.Current.Reach;
            float width = .61f;
            bool isHeavy = _cycle.Action == WeaponMotion.Heavy;
            bool isShove = _cycle.Action == WeaponMotion.Shove;

            if (isShove)
            {
                reach = 1.87f;
                width = .55f;
            }
            else if (isHeavy)
            {
                reach = _cycle.Current.GetHeavyReach();
                width = .43f;
            }

            int hits = 0;
            float closest = float.MaxValue;
            Threat selected = null;
            Vector3 location = Vector3.zero;

            foreach (Threat enemy in _encounter.Threats)
            {
                if (enemy.Mind.IsDead)
                {
                    continue;
                }

                Vector3 point = GetContact(enemy, eye);
                Vector3 to = point - eye.position;
                float dot = Vector3.Dot(to.normalized, eye.forward);
                float distance = to.magnitude - enemy.Actor.Body.radius;

                if (distance > reach || dot < width || Physics.Linecast(eye.position, point,
                    FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if (isHeavy && _cycle.Current.Id != WeaponId.Knife)
                {
                    hits++;
                    _encounter.Damage(enemy, _cycle.GetStrikeDamage(), point, eye.forward, _cycle.GetImpulse(), true);
                    continue;
                }

                float rank = distance + (1 - dot) * 2.46f;

                if (rank < closest)
                {
                    closest = rank;
                    selected = enemy;
                    location = point;
                }
            }

            if (selected != null)
            {
                _encounter.Damage(selected, _cycle.GetStrikeDamage(), location, eye.forward, _cycle.GetImpulse(), true);
                hits++;
            }

            _feedback.Hear(eye.position, 7.6f);

            if (hits == 0)
            {
                if (Physics.Raycast(eye.position, eye.forward, out RaycastHit wall, reach, FieldRig.ShootingMask,
                    QueryTriggerInteraction.Collide))
                {
                    ResolveShot(wall, eye.forward, _cycle.GetStrikeDamage());
                    _sight.Shake(.39f);
                }

                return;
            }

            float intensity = .59f;
            string cue = "Cut";

            if (isHeavy)
            {
                intensity = .97f;
            }

            if (isShove || _cycle.Current.Id == WeaponId.Pipe)
            {
                cue = "Thud";
            }

            _audio.Play(cue, .87f, Random.Range(.87f, 1.02f), Bus.Guns);
            _sight.Shake(intensity);
        }

        private Vector3 GetContact(Threat enemy, Transform eye)
        {
            Vector3 center = enemy.Position + Vector3.up * 1.08f;
            float distance = Vector3.Dot(center - eye.position, eye.forward);
            Vector3 point = eye.position + eye.forward * distance;
            center.y = Mathf.Clamp(point.y, enemy.Position.y + .18f,
                enemy.Position.y + enemy.Actor.Body.height - .112f);
            return center;
        }
    }
}
