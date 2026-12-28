using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class Threat
    {
        private readonly string[] _march = { "MarchA", "MarchB", "MarchC", "MarchB" };
        private readonly string[] _drift = { "DriftA", "DriftB", "DriftC", "DriftB" };
        private readonly string[] _charge = { "Ram", "RushA", "RushB", "RushC" };
        private readonly ThroatLight _throat;
        private float _lastStep;
        private float _breath;
        private float _posture;
        private float _release;

        public Threat(Walker actor, Predator mind)
        {
            Actor = actor;
            Mind = mind;
            Pose = new ThreatPose(actor, mind);
            Anchor = actor.Position;
            LastSeen = Anchor;

            if (Mind.Kind == Breed.Announcer)
            {
                _throat = new ThroatLight(Actor.Ink);
            }
        }

        public Walker Actor { get; }
        public ThreatPose Pose { get; }
        public Predator Mind { get; }
        public Vector3 Anchor { get; }
        public Vector3 Position => Actor.Position;
        public Vector3 LastSeen { get; set; }
        public RushLane Lane { get; private set; }
        public Vector3 HookAxis { get; private set; }
        public bool IsLockedOnMila { get; set; }
        public bool IsSeen { get; set; }
        public float CorpseTime { get; private set; }
        public float Attention { get; private set; }

        public Vector3 GetEyes()
        {
            return GetWeakPoint();
        }

        public Vector3 GetWeakPoint()
        {
            return Actor.Ink.GetSightPoint();
        }

        public bool IsCritical(Vector3 spot)
        {
            float radius = .159f;

            if (Mind.Kind == Breed.Announcer)
            {
                radius = .22f;

                if (Mind.IsCalling())
                {
                    radius = .27f;
                }
            }

            return (spot - GetWeakPoint()).sqrMagnitude <= radius * radius;
        }

        public bool TryStep()
        {
            if (Mind.IsDead || Actor.IsMoving == false || Mind.Kind == Breed.Announcer)
            {
                return false;
            }

            if (Actor.Phase - _lastStep < 1.24f)
            {
                return false;
            }

            _lastStep = Actor.Phase;
            return true;
        }

        public void Brace(ArtLibrary art, Vector3 target)
        {
            EndRush();
            Actor.Stop();
            Lane = new RushLane(art, Actor, target);
        }

        public void DrawBack(Vector3 feet)
        {
            Actor.Stop();
            HookAxis = Vector3.ProjectOnPlane(feet - Position, Vector3.up).normalized;
        }

        public void Swing()
        {
            _release = .387f;
        }

        public void EndRush()
        {
            Lane?.Dispose();
            Lane = null;
        }

        public void Agitate(float duration)
        {
            Attention = duration;
            Actor.Ink.Flash();

            if (Mind.State != Tactic.Rush && Mind.Pending != AttackKind.Ram)
            {
                EndRush();
            }
        }

        public void Show(float dt)
        {
            Actor.Advance(dt);
            Attention -= dt;
            _breath += dt * 3.1f;
            _release -= dt;

            if (Mind.IsDead)
            {
                _throat?.Extinguish();
                ShowCorpse(dt);
                Pose.Show(dt, 0, CorpseTime);
                return;
            }

            if (Mind.Kind == Breed.Porter)
            {
                ShowPorter(dt);
                Pose.Show(dt, _release, 0);
                return;
            }

            ShowAnnouncer(dt);
            Pose.Show(dt, _release, 0);
            _throat.Show(Mind, _breath, _release);
        }

        private float GetHover()
        {
            return .092f + .064f * Mathf.Sin(_breath * 1.6f);
        }

        private void ShowPorter(float dt)
        {
            string frame = "Porter";
            float height = 1;

            switch (Mind.State)
            {
                case Tactic.Stagger:
                    frame = "Reel";
                    height = 1.02f;
                    break;

                case Tactic.Windup:
                    if (Mind.Pending == AttackKind.Hook)
                    {
                        frame = "Wind";
                        height = 1.141f;
                        break;
                    }

                    frame = "Brace";
                    height = .863f;
                    Lane?.Warn(Mind.TimeToStrike);
                    break;

                case Tactic.Recover:
                    if (_release > .255f)
                    {
                        frame = "Swing";
                    }
                    else if (_release > 0)
                    {
                        frame = "Drag";
                        height = .84f;
                    }

                    break;

                case Tactic.Rush:
                    int lunge = Mathf.FloorToInt(_breath * 3.83f) % _charge.Length;
                    frame = _charge[lunge];
                    height = .974f + .03f * Mathf.Sin(Actor.Phase * 2.8f);
                    break;

                default:
                    if (Actor.IsMoving)
                    {
                        int step = Mathf.FloorToInt(Actor.Phase * 2.44f) % _march.Length;
                        frame = _march[step];
                        height += .018f * Mathf.Sin(Actor.Phase * 5.34f);
                    }

                    break;
            }

            ShowPose(frame, height, dt);
        }

        private void ShowAnnouncer(float dt)
        {
            Actor.Ink.Pivot.localPosition = Vector3.up * GetHover();
            string frame = "Announcer";
            float height = 1;

            if (Mind.State == Tactic.Stagger)
            {
                frame = "Stunned";
            }
            else if (Mind.State == Tactic.Windup)
            {
                _release = .48f;
                frame = "Tune";
                height = 1.044f - .046f * Mind.TimeToStrike;

                if (Mind.Pending == AttackKind.Echo && Mind.TimeToStrike > .794f)
                {
                    frame = "Shout";
                }
            }
            else if (_release > 0 && Mind.State == Tactic.Recover)
            {
                frame = "Shout";
            }
            else if (Actor.IsMoving)
            {
                int step = Mathf.FloorToInt(Actor.Phase * 1.64f) % _drift.Length;
                frame = _drift[step];
            }

            ShowPose(frame, height, dt);
        }

        private void ShowPose(string frame, float height, float dt)
        {
            _posture = Mathf.Lerp(_posture, height - 1, 1 - Mathf.Exp(-15 * dt));
            Actor.Ink.Show(frame, false, 1 + _posture);
        }

        private void ShowCorpse(float dt)
        {
            CorpseTime += dt;
            Actor.Ink.Pivot.localPosition = Vector3.zero;
            bool isPorter = Mind.Kind == Breed.Porter;
            string frame = "Lost";
            float scale = .29f;

            if (isPorter)
            {
                frame = "Fallen";
                scale = .374f;
            }

            if (CorpseTime < .15f)
            {
                frame = "Stunned";
                scale = 1.04f;

                if (isPorter)
                {
                    frame = "Reel";
                    scale = 1.03f;
                }
            }
            else if (CorpseTime < .36f)
            {
                frame = "Fold";
                scale = .71f;

                if (isPorter)
                {
                    frame = "Knees";
                    scale = .72f;
                }
            }

            Actor.Ink.Show(frame, false, scale);
            var shade = new Color(.71f, .55f, .51f);
            float fade = Mathf.SmoothStep(0, 1, CorpseTime / .75f);
            Actor.Ink.Surface.color = Color.Lerp(Color.white, shade, fade);

            if (CorpseTime > 3.08f)
            {
                float sink = Mathf.SmoothStep(0, 1, (CorpseTime - 3.08f) / .46f);
                Actor.Ink.Pivot.localPosition = Vector3.down * sink;
            }
        }
    }
}
