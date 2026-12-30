using System;
using Landing.Application;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using UnityEngine;
using VContainer.Unity;

namespace Landing.Entry
{
    public class MilaStudyPresenter : IStartable, ITickable, IDisposable
    {
        private readonly DeviceInput _input;
        private readonly PlayerSight _sight;
        private readonly PlayerMotor _motor;
        private readonly StudyOrbit _orbit;
        private readonly FieldOptions _options;
        private readonly Expedition _session;
        private readonly StudyPlayback _playback;
        private readonly StudyFloor _floor;
        private readonly StudyLamp _lamp;
        private readonly StudyLabels _labels;
        private bool _isPaused;

        public MilaStudyPresenter(DeviceInput input, PlayerSight sight, PlayerMotor motor, StudyOrbit orbit,
            FieldOptions options, Expedition session, StudyPlayback playback, StudyFloor floor, StudyLamp lamp,
            StudyLabels labels)
        {
            _input = input;
            _sight = sight;
            _motor = motor;
            _orbit = orbit;
            _options = options;
            _session = session;
            _playback = playback;
            _floor = floor;
            _lamp = lamp;
            _labels = labels;
        }

        public void Start()
        {
            _options.ChangeFov(-6);
            SetPause(false);
            RestoreView();
        }

        public void Tick()
        {
            FieldInput input = _input.Read(true);

            if (input.IsPause || _isPaused && input.IsPressed)
            {
                SetPause(_isPaused == false);
                return;
            }

            if (_isPaused)
            {
                return;
            }

            if (input.TestNumber == 9)
            {
                RestoreView();
                return;
            }

            float delta = Mathf.Min(.06f, Time.deltaTime);

            if (input.IsLight)
            {
                _session.StartUse(Item.Lamp, false, true, true);
            }

            _session.AdvanceUse(false, delta, true, true);
            _session.Player.Body.Advance(delta);
            float playbackDelta = delta;

            if (input.IsHeld || input.IsMap || input.IsRecall || input.IsPoint)
            {
                playbackDelta = 0;
            }

            _orbit.Advance(input, delta, playbackDelta);
            _playback.Advance(input, playbackDelta);
            _lamp.Advance(input, playbackDelta);
            _floor.Show(_playback, _sight.Eye.position);
            _labels.Refresh(input, _playback, delta);
        }

        public void Dispose()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void RestoreView()
        {
            _session.CancelUses();
            _session.Player.Body.Restore();

            if (_session.IsLampOn)
            {
                _session.StartUse(Item.Lamp, false, true, true);
                _session.AdvanceUse(false, 1f, true, true);
                _session.CancelUses();
            }

            _orbit.Reset();
            _motor.Warp(_floor.ViewingPoint);
            _sight.ResetView();
            _sight.Face(_floor.FocusPoint, 1f);
            _lamp.Reset();
            _floor.Reset();
            _playback.Reset();
            _floor.Show(_playback, _sight.Eye.position);
            _labels.Refresh(default, _playback, 0);
        }

        private void SetPause(bool isPaused)
        {
            _isPaused = isPaused;
            Cursor.visible = isPaused;

            if (isPaused)
            {
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
        }
    }
}
