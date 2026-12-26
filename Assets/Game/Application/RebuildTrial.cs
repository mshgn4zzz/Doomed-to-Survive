using System;
using Landing.Behaviour;

namespace Landing.Application
{
    public class RebuildTrial
    {
        public const int FinalWave = 3;
        private const float FirstWarning = 4;
        private const float Intermission = 7;

        public TrialPhase Phase { get; private set; }
        public int Wave { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining { get; private set; }
        public float Record { get; private set; }
        public int Escapes { get; private set; }

        public bool IsActive()
        {
            return Phase == TrialPhase.Warning || Phase == TrialPhase.Assault || Phase == TrialPhase.Return;
        }

        public bool TryStart(bool isClear, bool isBothStanding)
        {
            if (IsActive() || isClear == false || isBothStanding == false)
            {
                return false;
            }

            Wave = 1;
            Remaining = FirstWarning;
            Elapsed = 0;
            Phase = TrialPhase.Warning;
            return true;
        }

        public void Reset()
        {
            Wave = 0;
            Remaining = 0;
            Elapsed = 0;
            Phase = TrialPhase.Idle;
        }

        public Breed GetAttacker(int index)
        {
            if (Phase != TrialPhase.Assault || index < 0 || index >= Wave)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (index == 1)
            {
                return Breed.Announcer;
            }

            return Breed.Porter;
        }

        public bool TryAdvance(float seconds, bool isClear, bool isPlayerAtLift, bool isMilaAtLift)
        {
            if (IsActive() == false || seconds <= 0)
            {
                return false;
            }

            Elapsed += seconds;

            switch (Phase)
            {
                case TrialPhase.Warning:
                    Remaining = Math.Max(0, Remaining - seconds);

                    if (Remaining > 0)
                    {
                        return false;
                    }

                    Phase = TrialPhase.Assault;
                    return true;

                case TrialPhase.Assault:
                    if (isClear == false)
                    {
                        return false;
                    }

                    if (Wave == FinalWave)
                    {
                        Phase = TrialPhase.Return;
                        return true;
                    }

                    Wave++;
                    Remaining = Intermission;
                    Phase = TrialPhase.Warning;
                    return true;

                case TrialPhase.Return:
                    if (isPlayerAtLift == false || isMilaAtLift == false || isClear == false)
                    {
                        return false;
                    }

                    if (Escapes == 0 || Elapsed < Record)
                    {
                        Record = Elapsed;
                    }

                    Escapes++;
                    Phase = TrialPhase.Escaped;
                    return true;

                default:
                    return false;
            }
        }
    }
}
