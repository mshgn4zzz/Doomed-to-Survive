using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private readonly Vector3[] _positions =
        {
            new Vector3(-3.13f, 0, .88f),
            new Vector3(-4.05f, 0, 2.61f),
            new Vector3(3.46f, 0, 2.11f),
            new Vector3(3.69f, 0, 3.78f),
            new Vector3(-2.87f, 0, 7.41f),
            new Vector3(-2.69f, 0, 9.24f),
            new Vector3(.02f, 0, 10.36f),
            new Vector3(1.69f, 0, 9.25f),
            new Vector3(2.56f, 0, -5.32f),
            new Vector3(-5.09f, 0, -2.37f)
        };

        private Threat SelectEnemy()
        {
            Threat best = null;
            float score = float.MaxValue;
            Vector3 eye = _mila.Position + Vector3.up * 1.43f;

            foreach (Threat enemy in _enemies.Threats)
            {
                if (enemy.Mind.IsDead)
                {
                    continue;
                }

                float distance = Vector3.Distance(_mila.Position, enemy.Position);

                if (distance > 25 || _floor.HasView(eye, enemy.GetWeakPoint()) == false)
                {
                    continue;
                }

                if (enemy.Mind.State == Tactic.Windup)
                {
                    distance *= .58f;
                }

                if (enemy == _enemy)
                {
                    distance *= .83f;
                }

                if (distance < score)
                {
                    score = distance;
                    best = enemy;
                }
            }

            return best;
        }

        private bool TryChooseCover(out Vector3 cover)
        {
            float nearest = 5.61f;
            bool isFound = false;
            cover = _mila.Position;

            EncounterArea area = _rig.FindArea(_mila.Position);

            if (area != null)
            {
                foreach (Transform spot in area.Points)
                {
                    if (spot != null && TryUseCover(spot.position, ref nearest, ref cover))
                    {
                        isFound = true;
                    }
                }

                return isFound;
            }

            foreach (Vector3 spot in _positions)
            {
                if (TryUseCover(spot, ref nearest, ref cover))
                {
                    isFound = true;
                }
            }

            return isFound;
        }

        private bool TryUseCover(Vector3 spot, ref float nearest, ref Vector3 cover)
        {
            Vector3 from = _mila.Position;
            float length = Vector3.Distance(spot, from);

            if (length >= nearest || Mathf.Abs(spot.y - from.y) > 1 ||
                _floor.HasView(_enemy.GetEyes(), spot + Vector3.up * .76f) ||
                _floor.TryFind(spot, out Vector3 valid, .65f) == false ||
                _floor.TryMeasure(from, valid, out float travel) == false || travel >= nearest)
            {
                return false;
            }

            cover = valid;
            nearest = travel;
            return true;
        }

        private void Fight(float dt)
        {
            if (TryStartPush())
            {
                return;
            }

            if (_switchTime > 0 && _enemy != null)
            {
                _mila.Actor.Stop();
                float before = ChangeProgress;
                _switchTime = Mathf.Max(0, _switchTime - dt);
                _mila.ChangeWeapon(_enemy.GetWeakPoint(), ChangeProgress);
                if (before < .427f && ChangeProgress >= .427f)
                {
                    _audio.At("cloth1", _mila.GetChest(), .49f, 1.12f, Bus.Guns);
                }

                return;
            }

            if (_session.Activity == Plan.SeekCover)
            {
                if (IsNear(_cover, .55f))
                {
                    _mila.Actor.Stop();
                    _mila.Show("Ready", _cover, true);
                }
                else
                {
                    Travel(_cover, 5.72f, .29f);
                }

                return;
            }

            if (_session.Activity == Plan.Reload)
            {
                Vector3 look = _motor.Position;

                if (_enemy != null)
                {
                    look = _enemy.GetWeakPoint();
                }

                Reload(look, dt);
                return;
            }

            if (_enemy == null || _enemy.Mind.IsDead)
            {
                _update = 0;
                return;
            }

            Vector3 target = _enemy.GetWeakPoint();
            float distance = Vector3.Distance(_mila.Position, _enemy.Position);

            if (_session.Activity == Plan.Withdraw)
            {
                Withdraw(target);
            }
            else if (_stepTime > 0 && IsNear(_firingLane, .34f) == false)
            {
                Travel(_firingLane, 4.12f, .22f);
                return;
            }
            else
            {
                _mila.Actor.Stop();
            }

            if (_session.IsHoldingFire || _session.Ammunition == 0)
            {
                _mila.Show("Ready", target, _motor.IsDucked && _session.Order == Order.Follow);
                return;
            }

            Vector3 low = _mila.Position + Vector3.up * .835f;
            bool isLow = distance > 6 && (_motor.IsDucked || _enemy.Mind.Kind == Breed.Announcer) &&
                _floor.HasView(low, target) && IsLineBlocked(low, target) == false;
            float aimTime = .37f;

            if (distance > 11)
            {
                aimTime = .62f;
            }

            bool isWeak = _enemy.Mind.Pending != AttackKind.None || (_shots + 1) % 3 == 0;
            Vector3 centre = _enemy.Position + Vector3.up * .986f;
            Vector3 sight = _mila.Position + Vector3.up * 1.376f;

            if (isLow)
            {
                sight = low;
            }

            if (isWeak == false && _floor.HasView(sight, centre))
            {
                target = centre;
            }

            _mila.Aim(target, isLow, _action / (aimTime * .915f));

            if (_nextShot > 0 || _action < aimTime || _aim < 0)
            {
                return;
            }

            Fire(sight, target);
        }

        private void Withdraw(Vector3 target)
        {
            Vector3 away = Vector3.ProjectOnPlane(_mila.Position - target, Vector3.up).normalized;
            Vector3 escape = _mila.Position + away * 3.36f;

            if (_floor.TryFind(escape, out Vector3 valid) == false || IsNear(valid, 1.21f))
            {
                valid = _mila.Position + Vector3.Cross(away, Vector3.up) * 2.81f;
            }

            _mila.Actor.Move(valid, 4.26f * _session.Mila.Body.GetMovementFactor(), .51f);
        }

        private void Fire(Vector3 sight, Vector3 target)
        {
            MilaFirearm gun = _mila.Arms.Weapon;
            Vector3 muzzle = gun.GetBarrel();
            Vector3 axis = (target - muzzle).normalized;
            bool isBlocked = _floor.HasView(sight, muzzle) == false || _floor.HasView(muzzle, target) == false;

            if (isBlocked || IsLineBlocked(sight, target) || IsLineBlocked(muzzle, target))
            {
                if (_session.Order != Order.Hold && _session.Activity == Plan.Engage && _stepTime <= 0)
                {
                    FindFiringLane(axis, target);
                }

                return;
            }

            if (_session.TryCompanionShot() == false)
            {
                return;
            }

            _shots++;
            _mila.Arms.Fire(_session.Ammunition == 0);
            _effects.Fire(gun);
            _feedback.Hear(muzzle, 28);

            if (_session.PartnerArms.IsCarbineEquipped())
            {
                ShootBurst(muzzle, target, axis);
                return;
            }

            _nextShot = .72f + Random.Range(-.075f, .21f);
            _aim = -.24f;
            _audio.At("Sidearm", muzzle, .59f, 1.15f, Bus.Guns);
            _enemies.Damage(_enemy, 20, target, axis, 0, false);
        }

        private void ShootBurst(Vector3 muzzle, Vector3 target, Vector3 axis)
        {
            _burst++;
            _nextShot = .119f;

            if (_burst >= 3 || _session.Ammunition == 0)
            {
                _burst = 0;
                _nextShot = Random.Range(1.12f, 1.38f);
                _aim = -.38f;
            }

            _audio.At("Automatic", muzzle, .51f, Random.Range(.94f, 1.04f), Bus.Guns);
            _enemies.Damage(_enemy, 14, target, axis, 0, false);
        }

        private bool IsLineBlocked(Vector3 from, Vector3 target)
        {
            Vector3 ally = _motor.Position;
            float baseLevel = ally.y;
            ally.y = from.y;
            Vector3 end = Vector3.ProjectOnPlane(target - from, Vector3.up);
            float length = Vector3.Dot(ally - from, end.normalized);

            if (length <= 0 || length >= end.magnitude)
            {
                return false;
            }

            float level = Mathf.Lerp(from.y, target.y, length / end.magnitude);
            Vector3 direction = from + end.normalized * length - ally;
            return level >= baseLevel && level <= baseLevel + _motor.EyeHeight + .21f &&
                direction.sqrMagnitude < .36f;
        }

        private void FindFiringLane(Vector3 axis, Vector3 target)
        {
            Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;

            for (int i = 0; i < 2; i++)
            {
                Vector3 point = _mila.Position + side * (1.58f * _stepSign);
                _stepSign *= -1;

                if (_floor.TryFind(point, out Vector3 valid, .61f) == false)
                {
                    continue;
                }

                Vector3 sight = valid + Vector3.up * 1.43f;

                if (_floor.HasView(sight, target) && IsLineBlocked(sight, target) == false &&
                    _floor.CanReach(_mila.Position, valid))
                {
                    _stepTime = .93f;
                    _firingLane = valid;
                    return;
                }
            }

            _nextShot = .38f;
        }

        private void Reload(Vector3 target, float dt)
        {
            _mila.Actor.Stop();
            CompanionArms arms = _session.PartnerArms;
            CycleEvent signal = arms.AdvanceReload(_session.Mila, dt);
            if (arms.ReloadPhase <= 0)
            {
                _update = 0;
                return;
            }

            _mila.Reload(target, arms.ReloadPhase, arms.IsDryReload);
            Vector3 grip = _mila.Arms.Weapon.Frame.position;
            if ((signal & CycleEvent.Withdraw) != 0)
            {
                _audio.At("MagazineOut", grip, .42f, 1.11f, Bus.Guns);
            }

            if ((signal & CycleEvent.Insert) != 0)
            {
                _audio.At("MagazineIn", grip, .59f, 1.03f, Bus.Guns);
            }

            if ((signal & CycleEvent.Chamber) != 0)
            {
                _audio.At("Ready", grip, .43f, 1.04f, Bus.Guns);
            }

            if (arms.ReloadPhase >= 1)
            {
                _update = 0;
                _nextShot = .071f;
            }
        }
    }
}
