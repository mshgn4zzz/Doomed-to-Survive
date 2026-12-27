using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        public void Converse(Mood mood, float elapsed, float utterance, float mouth, bool isListening)
        {
            Actor.Stop();
            IsCrouching = false;
            _duck = 0;
            _restFacing = Vector3.ProjectOnPlane(_rig.Camera.transform.position - Position, Vector3.up).normalized;
            Actor.SetHeight(1.77f);
            string stance = "Idle";

            if (mood == Mood.Amused || mood == Mood.Relieved || mood == Mood.Offended)
            {
                stance = "Smile";
            }

            if (isListening)
            {
                mouth = 0;
            }

            float interval = 3.73f;
            float hold = .12f;

            if (mood == Mood.Exhausted)
            {
                interval = 2.71f;
                hold = .26f;
            }

            bool isBlinking = Mathf.Repeat(elapsed + 1.74f, interval) < hold;
            isBlinking |= mood == Mood.Relieved && utterance < .21f;
            Actor.Ink.ShowExpression(stance, mood, mouth, isBlinking, utterance, isListening);
        }
    }
}
