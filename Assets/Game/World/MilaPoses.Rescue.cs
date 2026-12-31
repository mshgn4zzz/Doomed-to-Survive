using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPoses
    {
        public void Lift(PlayerAssist player, bool isLiftingPlayer, float phase, float mouth)
        {
            BeginPair(MilaMotion.Rescue, player.Rescue, player);
            var stance = new Vector4(0, 0, 0, 3);
            Mood mood = Mood.Worried;

            if (isLiftingPlayer)
            {
                PullToFeet(phase, stance);
            }
            else
            {
                TakeSupport(phase, stance);
                mood = Mood.Exhausted;
            }

            if (TryFindHand(out Vector3 palm) == false)
            {
                player.Rescue.Hide();
                return;
            }

            float reach = Ramp(phase, .03f, .29f);
            float pull = Ramp(phase, .37f, .896f);
            float release = Ramp(phase, .886f, 1);
            player.Rescue.Show(palm, reach, pull, release);
            _ink.React(mood, mouth, phase * 2.45f);
        }

        public void LoseBalance(float phase, float mouth)
        {
            Hide();
            TakeSupport(phase, new Vector4(0, 0, 0, 3));
            _ink.React(Mood.Exhausted, mouth, phase);
        }

        private void PullToFeet(float phase, Vector4 stance)
        {
            if (phase < .261f)
            {
                Draw("LeanIn", stance, .695f);
                return;
            }

            if (phase < .407f)
            {
                Draw("TakeHold", stance, .713f);
                return;
            }

            if (phase < .508f)
            {
                Draw("BraceFoot", stance, .729f);
                return;
            }

            if (phase < .617f)
            {
                Draw("ShiftWeight", stance, .794f);
                return;
            }

            if (phase < .738f)
            {
                Draw("LiftUp", stance, .861f);
                return;
            }

            if (phase < .898f)
            {
                Draw("PushAhead", stance, .917f);
                return;
            }

            Draw("ReleaseGrip", stance, .992f);
        }

        private void TakeSupport(float phase, Vector4 stance)
        {
            if (phase < .264f)
            {
                Draw("AskForHelp", stance, .635f);
                return;
            }

            if (phase < .386f)
            {
                Draw("HoldOn", stance, .674f);
                return;
            }

            if (phase < .513f)
            {
                Draw("CatchHold", stance, .739f);
                return;
            }

            if (phase < .62f)
            {
                Draw("RiseToKnee", stance, .798f);
                return;
            }

            if (phase < .74f)
            {
                Draw("RiseUp", stance, .868f);
                return;
            }

            if (phase < .894f)
            {
                Draw("StepThrough", stance, .93f);
                return;
            }

            Draw("GetBalance", stance, 1.005f);
        }

        private bool TryFindHand(out Vector3 palm)
        {
            switch (_ink.Current)
            {
                case "LeanIn":
                    palm = _ink.GetPaintPoint(61, 352, .083f);
                    return true;

                case "TakeHold":
                    palm = _ink.GetPaintPoint(79, 351, .089f);
                    return true;

                case "BraceFoot":
                    palm = _ink.GetPaintPoint(80, 395, .092f);
                    return true;

                case "ShiftWeight":
                    palm = _ink.GetPaintPoint(79, 405, .089f);
                    return true;

                case "LiftUp":
                    palm = _ink.GetPaintPoint(87, 377, .082f);
                    return true;

                case "PushAhead":
                    palm = _ink.GetPaintPoint(77, 414, .081f);
                    return true;

                case "ReleaseGrip":
                    palm = _ink.GetPaintPoint(66, 409, .073f);
                    return true;

                case "AskForHelp":
                    palm = _ink.GetPaintPoint(67, 309, .084f);
                    return true;

                case "HoldOn":
                    palm = _ink.GetPaintPoint(81, 336, .083f);
                    return true;

                case "CatchHold":
                    palm = _ink.GetPaintPoint(76, 331, .085f);
                    return true;

                case "RiseToKnee":
                    palm = _ink.GetPaintPoint(57, 369, .087f);
                    return true;

                case "RiseUp":
                    palm = _ink.GetPaintPoint(76, 367, .085f);
                    return true;

                case "StepThrough":
                    palm = _ink.GetPaintPoint(66, 395, .083f);
                    return true;

                case "GetBalance":
                    palm = _ink.GetPaintPoint(59, 423, .079f);
                    return true;

                default:
                    palm = default;
                    return false;
            }
        }
    }
}
