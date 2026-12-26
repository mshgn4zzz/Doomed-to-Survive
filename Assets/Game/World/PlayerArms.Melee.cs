using Landing.Audio;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class PlayerArms
    {
        private void Strike()
        {
            Transform eye = _sight.Eye;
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
                    _cycle.RegisterImpact();
                    ResolveShot(wall, eye.forward, _cycle.GetStrikeDamage());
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
