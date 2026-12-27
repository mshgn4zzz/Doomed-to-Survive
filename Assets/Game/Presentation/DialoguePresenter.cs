using Landing.Application;
using Landing.Audio;
using Landing.World;
using UnityEngine;

namespace Landing.Presentation
{
    public class DialoguePresenter
    {
        private readonly DialogueView _view;
        private readonly Conversation _lines;
        private readonly PartnerDialogue _partner;
        private readonly FieldSimulation _simulation;
        private readonly PlayerArms _arms;
        private readonly Soundstage _audio;
        private int _choice;
        private float _remaining;
        private float _elapsed;
        private float _delay;
        private int _hover = -1;
        private bool _isHeld;
        private bool _isLeaving;

        public DialoguePresenter(DialogueView view, Conversation lines, PartnerDialogue partner,
            FieldSimulation simulation, PlayerArms arms, Soundstage audio)
        {
            _view = view;
            _lines = lines;
            _partner = partner;
            _simulation = simulation;
            _arms = arms;
            _audio = audio;
        }

        public bool IsVisible => _lines.IsActive;

        public void Begin()
        {
            if (_partner.TryBegin() == false)
            {
                return;
            }

            _simulation.ReleaseInput();
            _elapsed = 0;
            _choice = -1;
            _delay = 0;
            _hover = -1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _view.Show(_lines);
        }

        public FieldInput Read(FieldInput input)
        {
            if (_lines.IsActive == false)
            {
                if (_isLeaving)
                {
                    input.Look = Vector2.zero;
                    _isLeaving = false;
                }

                if (_isHeld)
                {
                    _isHeld = input.IsHeld || input.IsAiming;
                    input.IsHeld = false;
                    input.IsPressed = false;
                    input.IsHeavy = false;
                    input.IsAiming = false;
                }

                return input;
            }

            _isHeld = input.IsHeld || input.IsAiming;

            if (input.IsPause || input.IsHeavy || _partner.CanContinue() == false)
            {
                Close();
                return new FieldInput { IsObserving = true };
            }

            if (_choice < 0)
            {
                ReadChoice(input);
            }

            return new FieldInput { IsObserving = true };
        }

        public void Advance(float dt)
        {
            if (_lines.IsActive == false)
            {
                return;
            }

            if (_partner.CanContinue() == false)
            {
                Close();
                return;
            }

            _elapsed += dt;
            _delay += dt;
            _view.Fade(Mathf.SmoothStep(0, 1, _elapsed / .31f));
            _partner.Advance(dt, _choice >= 0);

            if (_choice < 0)
            {
                return;
            }

            _remaining -= dt;

            if (_remaining > 0)
            {
                return;
            }

            _partner.Answer(_choice);
            _choice = -1;

            if (_lines.IsActive == false)
            {
                Close();
                return;
            }

            _hover = -1;
            _delay = 0;
            _view.Show(_lines);
        }

        private void ReadChoice(FieldInput input)
        {
            int hover = _view.Hover(input.Pointer, (_delay - .17f) / .16f);

            if (hover != _hover)
            {
                _hover = hover;

                if (_hover >= 0 && _delay > .35f)
                {
                    _audio.Play("cloth2", .13f, 1.28f, Bus.Interface);
                }
            }

            int index = input.Selected - 1;

            if (input.IsPressed && _delay >= .23f)
            {
                index = hover;
            }

            if (index < 0 || index >= _lines.Count)
            {
                return;
            }

            _audio.Speech.Interrupt();
            string line = _lines.GetReply(index).Text;
            _view.Answer(line);
            _choice = index;
            _remaining = Mathf.Clamp(.32f + line.Length * .009f, .42f, .86f);
        }

        private void Close()
        {
            _partner.Leave();
            _view.Hide();
            _arms.WaitForRelease();
            _choice = -1;
            _isLeaving = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
