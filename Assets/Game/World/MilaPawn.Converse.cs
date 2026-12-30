using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaPawn
    {
        public void Converse(Mood mood, float elapsed, float utterance, float mouth, bool isListening, bool isPlanning)
        {
            Actor.Stop();
            IsCrouching = false;
            _duck = 0;
            _restFacing = Vector3.ProjectOnPlane(_rig.Camera.transform.position - Position, Vector3.up).normalized;
            Actor.SetHeight(1.77f);
            Poses.Converse(_rig.Camera.transform.position, mood, elapsed, utterance, isListening, isPlanning);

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
            Actor.Ink.React(mood, mouth, utterance, isBlinking, isListening);
        }
    }
}
