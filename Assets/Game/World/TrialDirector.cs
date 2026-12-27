using Landing.Application;
using Landing.Audio;
using UnityEngine;

namespace Landing.World
{
    public class TrialDirector
    {
        private readonly RebuildTrial _trial;
        private readonly Expedition _session;
        private readonly FieldRig _rig;
        private readonly ShiftingHall _hall;
        private readonly Encounter _enemies;
        private readonly FieldFeedback _feedback;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly MilaPawn _mila;
        private readonly Soundstage _audio;

        public TrialDirector(RebuildTrial trial, Expedition session, FieldRig rig, ShiftingHall hall, Encounter enemies,
            FieldFeedback feedback, PlayerMotor motor, PlayerSight sight, MilaPawn mila, Soundstage audio)
        {
            _trial = trial;
            _session = session;
            _rig = rig;
            _hall = hall;
            _enemies = enemies;
            _feedback = feedback;
            _motor = motor;
            _sight = sight;
            _mila = mila;
            _audio = audio;
        }

        public void Toggle()
        {
            if (_trial.IsActive())
            {
                Reset();
                _enemies.Clear();
                _feedback.Tell("Самострой остановлен. Снова свободная тренировка");
                return;
            }

            bool isStanding = _session.Player.Body.IsDown == false && _session.Mila.Body.IsDown == false;

            if (_trial.TryStart(_enemies.IsQuiet(), isStanding) == false)
            {
                _feedback.Tell("Для старта зачистите полигон и поднимите напарника");
                return;
            }

            Announce();
        }

        public void Reset()
        {
            _trial.Reset();
            _hall.Clear();
        }

        public void Advance(float dt)
        {
            _hall.Advance(dt);

            if (_trial.IsActive() == false)
            {
                return;
            }

            bool isPlayerAtLift = IsNearLift(_motor.Position, 2.12f) && _session.Player.Body.IsDown == false;
            bool isMilaAtLift = IsNearLift(_mila.Position, 4.33f) && _session.Mila.Body.IsDown == false;

            if (_trial.TryAdvance(dt, _enemies.IsQuiet(), isPlayerAtLift, isMilaAtLift) == false)
            {
                return;
            }

            switch (_trial.Phase)
            {
                case TrialPhase.Warning:
                    Announce();
                    break;

                case TrialPhase.Assault:
                    for (int i = 0; i < _trial.Wave; i++)
                    {
                        _enemies.Spawn(_trial.GetAttacker(i));
                    }

                    _feedback.Tell("Самострой   /   Волна " + _trial.Wave + " из " + RebuildTrial.FinalWave);
                    break;

                case TrialPhase.Return:
                    _hall.LightExit();
                    _audio.At("Latch", _rig.Exit, .75f);
                    _feedback.Tell("К лифту вдвоём   ·   X   позвать Милу", 5);

                    if (_session.Mila.Body.IsDown == false)
                    {
                        _feedback.Say("Слышишь? Лифт приехал. Бежим!", 3.2f, VoiceTone.Call);
                    }

                    break;

                case TrialPhase.Escaped:
                    _hall.Clear();
                    _session.History.Remember(SharedMoment.Escape);
                    _audio.Play("Ready", .65f);
                    string time = $"{_trial.Elapsed:0.0} с   ·   Рекорд   {_trial.Record:0.0} с";
                    _feedback.Tell("Выбрались вдвоём   /   " + time, 6);
                    _feedback.Say("Скажи, что мы оба вышли на своём этаже.");
                    break;
            }
        }

        private void Announce()
        {
            _hall.Rearrange(_trial.Wave);
            _sight.Shake(.39f);
            _audio.Play("Roar", .72f, .72f, Bus.Voice);
            _feedback.Tell("Самострой   ·   стены сдвигаются   /   F11   отмена", 3.8f);

            if (_session.Mila.Body.IsDown)
            {
                return;
            }

            switch (_trial.Wave)
            {
                case 1:
                    _feedback.Say("Смотри под ноги. Здесь же только что был пол!", 3, VoiceTone.Alarm);
                    break;

                case 2:
                    _feedback.Say("Знакомая дверь… Блин, её опять унесло.");
                    break;

                default:
                    _feedback.Say("Перезарядись. Они снова лезут.", 3, VoiceTone.Alarm);
                    break;
            }
        }

        private bool IsNearLift(Vector3 point, float distance)
        {
            return (_rig.Exit - point).sqrMagnitude <= distance * distance;
        }
    }
}
