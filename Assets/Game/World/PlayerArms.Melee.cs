using Landing.Audio;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class PlayerArms
    {
        private void Strike()
        {
            Vector3 eye = _sight.Eye.position;
            Vector3 direction = _sight.Bore * Vector3.forward;
            float reach = _cycle.Current.Reach;
            float width = _cycle.GetStrikeThreshold();
            bool isHeavy = _cycle.Action == WeaponMotion.Heavy;
            bool isShove = _cycle.Action == WeaponMotion.Shove;

            if (isShove)
            {
                reach = 1.87f;
            }
            else if (isHeavy)
            {
                reach = _cycle.Current.GetHeavyReach();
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

                Vector3 point = GetContact(enemy, eye, direction);
                Vector3 to = point - eye;
                float dot = Vector3.Dot(to.normalized, direction);
                float distance = to.magnitude - enemy.Actor.Body.radius;

                if (distance > reach || dot < width || Physics.Linecast(eye, point,
                    FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if (isHeavy && _cycle.Current.Id != WeaponId.Knife)
                {
                    hits++;
                    _encounter.Damage(enemy, _cycle.GetStrikeDamage(), point, direction, _cycle.GetImpulse(), true);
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
                _encounter.Damage(selected, _cycle.GetStrikeDamage(), location, direction, _cycle.GetImpulse(), true);
                hits++;
            }

            _feedback.Hear(eye, 7.6f);

            if (hits == 0)
            {
                if (Physics.Raycast(eye, direction, out RaycastHit wall, reach, FieldRig.ShootingMask,
                    QueryTriggerInteraction.Collide))
                {
                    _cycle.RegisterImpact(true);
                    StrikeSurface(wall, _cycle.GetStrikeDamage());
                    _sight.Shake(.39f);
                }

                return;
            }

            _cycle.RegisterImpact();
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

        private Vector3 GetContact(Threat enemy, Vector3 eye, Vector3 direction)
        {
            Vector3 center = enemy.Position + Vector3.up * 1.08f;
            float distance = Vector3.Dot(center - eye, direction);
            Vector3 point = eye + direction * distance;
            center.y = Mathf.Clamp(point.y, enemy.Position.y + .18f,
                enemy.Position.y + enemy.Actor.Body.height - .112f);
            return center;
        }
    }
}
