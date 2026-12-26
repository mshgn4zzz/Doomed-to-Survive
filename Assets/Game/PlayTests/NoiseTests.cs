using Landing.World;
using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public class NoiseTests
    {
        [Test]
        public void HearTheShotEvenWhenTheNextFootstepIsOutOfRange()
        {
            var field = new FieldFeedback();
            var shot = new Vector3(1, 0, 5);
            var listener = new Vector3(18, 0, 8);
            field.Hear(shot, 34);
            field.Advance(.1f);
            field.Hear(Vector3.zero, 5);
            Assert.IsTrue(field.TryListen(listener, out NoiseTrace heard));
            Assert.AreEqual(shot, heard.Point);
            field.Advance(.36f);
            Assert.IsFalse(field.TryListen(listener, out heard));
        }

        [Test]
        public void CompareTwoSourcesFromEachCreaturesPosition()
        {
            var field = new FieldFeedback();
            var far = new Vector3(20, 0, 4);
            var near = new Vector3(2, 0, 2);
            field.Hear(far, 28);
            field.Hear(near, 17);
            Assert.IsTrue(field.TryListen(Vector3.zero, out NoiseTrace first));
            Assert.AreEqual(near, first.Point);
            Assert.IsTrue(field.TryListen(Vector3.right * 16, out NoiseTrace second));
            Assert.AreEqual(far, second.Point);
            Assert.IsFalse(field.TryListen(Vector3.left * 37, out first));
        }
    }
}
