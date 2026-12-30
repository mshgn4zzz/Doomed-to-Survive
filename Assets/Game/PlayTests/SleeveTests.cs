using System.Collections;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class SleeveTests : LiveRun
    {
        [UnityTest]
        public IEnumerator KeepBothArmSegmentsRigidEvenWhenTheInteractionStartsOutOfReach()
        {
            yield return null;
            var props = Scope.Resolve<PropLibrary>();
            var frame = new GameObject("Reach test").transform;
            Transform eye = Sight.Eye;
            frame.SetParent(eye, false);
            frame.SetLocalPositionAndRotation(new Vector3(0, -.54f, 1.24f), Quaternion.Euler(0, 159, 0));
            try
            {
                CheckArm(props, frame, eye, true);
                CheckArm(props, frame, eye, false);
                Drawing.CheckBody();
            }
            finally
            {
                Object.Destroy(frame.gameObject);
            }
        }

        private void CheckArm(PropLibrary props, Transform frame, Transform eye, bool isLeft)
        {
            var sleeve = new PlayerSleeve(props, frame, eye, isLeft);
            Transform glove = props.Add("OpenPalm", frame, FieldRig.PartnerLayer);
            int sign = 1;
            if (isLeft)
            {
                sign = -1;
            }

            var offset = new Vector3(.047f * sign, -.035f, -.06f);
            Vector3 shoulder = eye.TransformPoint(sign * .167f, -.253f, -.008f);
            foreach (float height in new[] { -.64f, -.26f, .021f })
            {
                for (int step = 0; step < 48; step++)
                {
                    float distance = .205f + .046f * step;
                    Vector3 grip = eye.TransformPoint(.087f * sign, height, distance);
                    glove.SetPositionAndRotation(grip, eye.rotation * Quaternion.Euler(11, 14 * sign, -27));
                    sleeve.Reach(glove, offset, .86f);
                    Vector3 cuff = glove.TransformPoint(offset);
                    Assert.Less(Vector3.Distance(cuff, shoulder), .548f);
                    Assert.AreEqual(.329f, Vector3.Distance(sleeve.Elbow, shoulder), .0003f);
                    Assert.AreEqual(.291f, Vector3.Distance(sleeve.Elbow, cuff), .0003f);
                    Assert.Less(Vector3.Angle(glove.position - eye.position, grip - eye.position), .07f);
                }
            }

            Vector3 stock = eye.TransformPoint(sign * .178f, -.234f, -.044f);
            Vector3 socket = stock + eye.forward * .415f;
            sleeve.Hold(socket, .86f, eye.forward);
            Assert.AreEqual(.329f, Vector3.Distance(sleeve.Elbow, stock), .0003f);
            Assert.AreEqual(.291f, Vector3.Distance(sleeve.Elbow, socket), .0003f);
            sleeve.Show(false);
        }
    }
}
