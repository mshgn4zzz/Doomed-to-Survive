using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial struct HandPose
    {
        private void SetSwing(WeaponCycle arms, float phase)
        {
            var path = new StrikePath();
            path.SetPath(arms);
            float contact = arms.GetContactPoint();
            float release = arms.GetSwingPoint();
            float wind = Ramp(phase, 0, release);
            float approach = Mathf.InverseLerp(release, contact, phase);
            approach *= .173f + .827f * approach;
            float lift = Mathf.Sin(approach * Mathf.PI);
            Vector3 point = Vector3.Lerp(path.Wind, path.Impact, approach);
            Vector3 angles = Vector3.Lerp(path.WindAngle, path.ImpactAngle, approach);
            bool isHeavy = arms.Action == WeaponMotion.Heavy;
            float offset = .038f;

            if (isHeavy)
            {
                offset = .062f;
                float cock = Ramp(phase, 0, release) * (1 - approach);
                float rise = Mathf.Sin(Mathf.PI * cock);
                point += new Vector3(.012f, -.024f, -.064f) * rise;
                angles += new Vector3(12, -9, 6) * rise;
            }

            point += new Vector3(0, offset * lift, .046f * lift);

            if (phase >= contact)
            {
                float follow = Mathf.InverseLerp(contact, 1, phase);

                if (arms.IsRebounding)
                {
                    follow = Mathf.InverseLerp(arms.ImpactPhase, 1, phase);
                    float pass = .268f;
                    float give = .51f;

                    if (arms.IsSolidHit)
                    {
                        pass = .039f;
                        give = 1;
                    }

                    float stop = 1 - Mathf.Pow(1 - Mathf.Clamp01(follow / .243f), 2);
                    float spring = Window(follow, .017f, .236f, .271f, .698f) * give;
                    point += (path.End - path.Impact) * (pass * stop) + path.Rebound * spring;
                    angles += (path.EndAngle - path.ImpactAngle) * (pass * stop);
                    angles += new Vector3(-16, 5, 6) * spring;
                }
                else
                {
                    float pass = 1 - Mathf.Pow(1 - Mathf.Clamp01(follow / .387f), 2.45f);
                    point = Vector3.Lerp(path.Impact, path.End, pass);
                    angles = Vector3.Lerp(path.ImpactAngle, path.EndAngle, pass);
                }

                float settle = Ramp(follow, .293f, 1);
                point += new Vector3(0, -.063f, -.026f) * Mathf.Sin(Mathf.PI * settle);
                wind = 1 - settle;
            }

            MoveGrip(point, angles, wind);

            if (path.Support != Vector3.zero)
            {
                BraceHandle(path.Support, phase);
            }
        }

        private void BraceHandle(Vector3 point, float phase)
        {
            if (phase <= .027f || phase >= .934f)
            {
                return;
            }

            Left = GripShape.Brace;
            float hold = Window(phase, .027f, .217f, .722f, .934f);
            var reach = new Vector3(-.171f, -.37f, .393f);
            Vector3 entry = Quaternion.Inverse(Quaternion.Euler(Euler)) * (reach - Position);
            Support = Vector3.Lerp(entry, point, hold);
            SupportSpin = Quaternion.Euler(0, Mathf.Lerp(-28, -6, hold), (1 - hold) * -19);
            SupportScale = .978f;
        }
    }
}
