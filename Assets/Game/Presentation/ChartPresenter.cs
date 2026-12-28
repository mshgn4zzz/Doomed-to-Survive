using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using Landing.World;
using UnityEngine;

namespace Landing.Presentation
{
    public class ChartPresenter
    {
        private const float OpeningTime = .72f;
        private const float ClosingTime = .395f;
        private const float MinScale = 10.79f;
        private const float MaxScale = 87;
        private const float Unit = ChartPage.CellsPerMetre;
        private readonly Expedition _session;
        private readonly ChartBook _book;
        private readonly ChartView _view;
        private readonly Soundstage _audio;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly PlayerArms _arms;
        private readonly FieldOptions _options;
        private readonly FieldFeedback _feedback;
        private readonly FieldInteraction _use;
        private bool _isUnfolding;
        private bool _isFit;
        private int _hits;
        private int _revision;
        private int _lastLean;
        private float _target;
        private float _firstGuide = 6.7f;
        private float _turn;
        private Vector2 _aim;

        public ChartPresenter(Expedition session, ChartBook book, ChartView view, Soundstage audio, PlayerMotor motor,
            PlayerSight sight, PlayerArms arms, FieldOptions options, FieldFeedback feedback, FieldInteraction use)
        {
            _session = session;
            _book = book;
            _view = view;
            _audio = audio;
            _motor = motor;
            _sight = sight;
            _arms = arms;
            _options = options;
            _feedback = feedback;
            _use = use;
        }

        public ChartPage Sheet { get; private set; }
        public bool IsVisible { get; private set; }
        public float Fraction { get; private set; }
        public float Scale { get; private set; }
        public Vector2 Centre { get; private set; }

        public FieldInput Read(FieldInput input)
        {
            if (input.IsPack || input.IsCards || input.IsCommand || input.IsArmory)
            {
                if (IsVisible)
                {
                    Lower();
                }

                return input;
            }

            if (input.IsMap)
            {
                if (_isUnfolding)
                {
                    Fold();
                }
                else
                {
                    Unfold();
                }
            }

            if (IsVisible == false)
            {
                return input;
            }

            if (input.IsPause || input.IsHeavy || input.IsSprint)
            {
                Fold();
            }

            _turn = 0;
            var reading = new FieldInput
            {
                IsObserving = true,
                IsCrouch = input.IsCrouch,
                IsHint = input.IsHint,
                Move = input.Move * .37f
            };

            if (_isUnfolding)
            {
                Browse(input);
            }

            if (input.IsHeld == false)
            {
                reading.Look = input.Look;
                _turn = input.Look.x;
            }

            _lastLean = input.Lean;
            return reading;
        }

        public void Advance(float dt)
        {
            if (IsVisible == false)
            {
                return;
            }

            if (_hits != _session.Player.Body.Hits || _session.Player.Body.IsDown || _session.PlayerUse.IsActive)
            {
                _audio.Play("cloth2", .51f, .98f);
                Lower();
                return;
            }

            if (_isUnfolding)
            {
                Fraction = Mathf.MoveTowards(Fraction, 1, dt / OpeningTime);
            }
            else
            {
                Fraction = Mathf.MoveTowards(Fraction, 0, dt / ClosingTime);

                if (Fraction == 0)
                {
                    Lower();
                    return;
                }
            }

            if (_isFit && Sheet.Revision != _revision)
            {
                Fit();
            }

            float follow = 1 - Mathf.Exp(-dt * 16);
            Scale = Mathf.Lerp(Scale, _target, follow);
            Centre = Vector2.Lerp(Centre, _aim, follow);
            _view.Display(Sheet, _book, Centre, Scale, _motor.Position, _sight.Yaw);
            _firstGuide -= dt;
            bool isGuideVisible = _options.IsShowingHints ||
                _firstGuide > 0 && _options.IsHintChoiceExplicit == false;
            _view.Animate(Fraction, dt, _motor.Energy, _turn, isGuideVisible);
        }

        private void Unfold()
        {
            if (_session.Player.Body.IsDown || _feedback.Resting > .18f || _book.Current == null)
            {
                return;
            }

            if (_session.PlayerUse.IsActive || _session.Arms.Action != WeaponMotion.Ready || _use.Fraction > 0)
            {
                _feedback.Tell("Руки заняты", 1.54f);
                return;
            }

            IsVisible = true;
            _isUnfolding = true;
            _hits = _session.Player.Body.Hits;
            _lastLean = 0;
            _arms.CancelInput();
            _use.Clear();
            Select(_book.Current);
            _audio.Play("bookFlip1", .49f, .74f, Bus.Interface);
        }

        private void Fold()
        {
            if (_isUnfolding)
            {
                _isUnfolding = false;
                _audio.Play("bookClose", .35f, 1.26f, Bus.Interface);
            }
        }

        private void Lower()
        {
            _isUnfolding = false;
            IsVisible = false;
            Fraction = 0;
            _arms.WaitForRelease();
            _view.Lower();
        }

        private void Browse(FieldInput input)
        {
            if (input.Lean != 0 && _lastLean != input.Lean)
            {
                ChartPage next = _book.FindNext(Sheet, input.Lean);

                if (next != Sheet)
                {
                    _audio.Play("bookFlip1", .47f, 1.07f, Bus.Interface);
                    Select(next);
                }
            }

            if (input.IsJump)
            {
                Fit();
                return;
            }

            if (input.Wheel != 0)
            {
                _isFit = false;
                _target = Mathf.Clamp(_target * Mathf.Pow(1.386f, -input.Wheel), MinScale, MaxScale);
            }

            if (input.IsHeld && input.Look.sqrMagnitude > .01f)
            {
                _isFit = false;
                _aim -= input.Look / (Scale * Mathf.Max(.12f, _view.Density));
                _aim.x = Mathf.Clamp(_aim.x, Sheet.WestEdge / Unit, Sheet.EastEdge / Unit);
                _aim.y = Mathf.Clamp(_aim.y, Sheet.SouthEdge / Unit, Sheet.NorthEdge / Unit);
            }
        }

        private void Select(ChartPage page)
        {
            Sheet = page;
            Fit();
            Centre = _aim;
            Scale = _target;
        }

        private void Fit()
        {
            float width = (Sheet.EastEdge - Sheet.WestEdge + 1) / Unit + 1.55f;
            float height = (Sheet.NorthEdge - Sheet.SouthEdge + 1) / Unit + 1.55f;
            float east = (Sheet.EastEdge + Sheet.WestEdge + 1) / (2 * Unit);
            float north = (Sheet.NorthEdge + Sheet.SouthEdge + 1) / (2 * Unit);
            _aim = new Vector2(east, north);
            _target = Mathf.Clamp(Mathf.Min(819 / width, 549 / height), MinScale, MaxScale);
            _revision = Sheet.Revision;
            _isFit = true;
        }
    }
}
