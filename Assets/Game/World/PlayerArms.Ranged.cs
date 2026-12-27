using Landing.Audio;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class PlayerArms
    {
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
            _effects.PlayerLight.Show(_pose.GetBarrel());

            if (gun.Id != WeaponId.Pump)
            {
                _effects.Eject(_pose.GetEjectionPoint(), false);
            }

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

                var ray = new Ray(eye.position, direction);
                bool isBlocked = Physics.Raycast(ray, out RaycastHit hit, gun.Reach, FieldRig.ShootingMask,
                    QueryTriggerInteraction.Collide);
                float distance = gun.Reach;

                if (isBlocked)
                {
                    distance = hit.distance;
                }

                if (_encounter.TryShoot(ray, distance, gun.Damage) == false && isBlocked)
                {
                    StrikeSurface(hit, gun.Damage);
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

        private void StrikeSurface(RaycastHit hit, float damage)
        {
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

            _effects.HitWall(hit, isTarget);
        }
    }
}
