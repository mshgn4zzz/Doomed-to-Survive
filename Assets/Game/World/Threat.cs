using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class Threat
    {
        private readonly string[] _charge = { "RunA", "RunB", "RunC", "RunB" };
        private readonly string[] _skitter = { "SkitterA", "SkitterB", "SkitterC", "SkitterB" };
        private float _lastStep;
        private float _breath;
        private float _posture;
        private float _recovery;
        private bool _isFlip;

        public Threat(Walker actor, Predator mind)
        {
            Actor = actor;
            Mind = mind;
            Anchor = actor.Position;
            LastSeen = Anchor;
        }

        public Walker Actor { get; }
        public Predator Mind { get; }
        public Vector3 Anchor { get; }
        public Vector3 Position => Actor.Position;
        public Vector3 LastSeen { get; set; }
        public Vector3 LockedSpot { get; set; }
        public bool IsLockedOnMila { get; set; }
        public bool IsSeen { get; set; }
        public float CorpseTime { get; private set; }
        public float Attention { get; private set; }

        public Vector3 GetEyes()
        {
            if (Mind.Kind == Breed.Butcher)
            {
                return Position + Vector3.up * 1.8f;
            }

            return Position + Vector3.up * 1.37f;
        }

        public Vector3 GetWeakPoint()
        {
            if (Mind.Kind == Breed.Butcher)
            {
                return Position + Vector3.up * 1.89f;
            }

            return Position + Vector3.up * 1.43f;
        }

        public bool IsCritical(Vector3 spot)
        {
            float height = spot.y - Position.y;

            if (Mind.Kind == Breed.Butcher)
            {
                return height >= 1.69f;
            }

            if (Mind.Pending == AttackKind.Web)
            {
                return height >= .74f;
            }

            return height >= 1.16f;
        }

        public bool TryStep()
        {
            if (Mind.IsDead || Actor.IsMoving == false)
            {
                return false;
            }

            float stride = 1.24f;

            if (Mind.Kind == Breed.Weaver)
            {
                stride = .78f;
            }

            if (Actor.Phase - _lastStep < stride)
            {
                return false;
            }

            _lastStep = Actor.Phase;
            return true;
        }

        public void Agitate(float duration)
        {
            Attention = duration;
            Actor.Ink.Flash();
        }

        public void Show(float dt, Transform eye)
        {
            Actor.Advance(dt);
            Attention -= dt;
            _breath += dt * 3.1f;
            _recovery -= dt;
            bool isButcher = Mind.Kind == Breed.Butcher;
            string frame = "Weaver";

            if (isButcher)
            {
                frame = "Zina";
            }

            if (Mind.IsDead)
            {
                ShowCorpse(dt);
                return;
            }

            float side = Vector3.Dot((LastSeen - Position).normalized, eye.right);

            if (Mathf.Abs(side) > .16f)
            {
                _isFlip = side < 0;
            }

            if (Mind.State == Tactic.Windup)
            {
                _recovery = .32f;
                frame = "Cleave";

                if (Mind.Pending == AttackKind.Web)
                {
                    frame = "Venom";
                }
                else if (Mind.Pending == AttackKind.Sidearm)
                {
                    frame = "Shoot";
                }
            }
            else if (isButcher && _recovery > 0 && Mind.State == Tactic.Recover)
            {
                frame = "Slash";
            }

            float height = 1 + .014f * Mathf.Cos(_breath);

            if (Mind.State == Tactic.Stagger)
            {
                frame = "Stunned";
                height = 1.05f;

                if (isButcher)
                {
                    frame = "Stumble";
                    height = 1.02f;
                }
            }
            else if (Mind.State == Tactic.Windup)
            {
                height = 1.08f;
            }
            else if (Actor.IsMoving && Mind.State != Tactic.Recover)
            {
                int step = Mathf.FloorToInt(Actor.Phase * 2.7f) % _charge.Length;
                frame = _skitter[step];

                if (isButcher)
                {
                    frame = _charge[step];
                }

                height += .019f * Mathf.Sin(Actor.Phase * 5.34f);
            }

            _posture = Mathf.Lerp(_posture, height - 1, 1 - Mathf.Exp(-15 * dt));
            Actor.Ink.Show(frame, _isFlip, 1 + _posture);
        }

        private void ShowCorpse(float dt)
        {
            CorpseTime += dt;
            Actor.Ink.Pivot.localPosition = Vector3.zero;
            bool isButcher = Mind.Kind == Breed.Butcher;
            string frame = "Lost";
            float scale = .42f;

            if (isButcher)
            {
                frame = "Fallen";
                scale = .434f;
            }

            if (CorpseTime < .15f)
            {
                frame = "Stunned";
                scale = 1.09f;

                if (isButcher)
                {
                    frame = "Stumble";
                    scale = 1.03f;
                }
            }
            else if (CorpseTime < .36f)
            {
                frame = "Fold";
                scale = .71f;

                if (isButcher)
                {
                    frame = "Knees";
                    scale = .72f;
                }
            }

            Actor.Ink.Show(frame, _isFlip, scale);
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
