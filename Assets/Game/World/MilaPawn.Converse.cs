using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        public void Converse(Mood mood, float elapsed, float utterance, bool isSpeaking, bool isListening)
        {
            Actor.Stop();
            IsCrouching = false;
            _duck = 0;
            _restFacing = Vector3.ProjectOnPlane(_rig.Camera.transform.position - Position, Vector3.up).normalized;
            Actor.SetHeight(1.77f);
            string frame = GetExpression(mood, elapsed, utterance, isSpeaking, isListening);
            Actor.Ink.Show(frame);
        }

        private string GetExpression(Mood mood, float elapsed, float utterance, bool isSpeaking, bool isListening)
        {
            if (Mathf.Repeat(elapsed + 1.74f, 3.73f) < .117f)
            {
                return "Blink";
            }

            if (isListening)
            {
                return "Idle";
            }

            if (mood == Mood.Worried && utterance < .5f)
            {
                return "Alarm";
            }

            if (mood == Mood.Exhausted && utterance < .27f)
            {
                return "Blink";
            }

            if (mood == Mood.Offended)
            {
                if (utterance < .35f)
                {
                    return "Alarm";
                }

                if (utterance > .57f && utterance < .78f)
                {
                    return "Blink";
                }
            }

            if (isSpeaking && Mathf.Repeat(utterance, .43f) < .255f)
            {
                return "Speak";
            }

            if (mood == Mood.Relieved || mood == Mood.Amused || mood == Mood.Grateful)
            {
                return "Smile";
            }

            return "Idle";
        }
    }
}
