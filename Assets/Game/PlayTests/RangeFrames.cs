using System.Collections;
using Landing.Entry;
using Landing.Application;
using Landing.Combat;
using Landing.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace Landing.PlayTests
{
    public class RangeFrames
    {
        [UnityTest]
        public IEnumerator PresentEachWeapon()
        {
            yield return SceneManager.LoadSceneAsync("Playground");
            yield return null;
            yield return null;
            var scope = Object.FindAnyObjectByType<RangeScope>();
            Assert.IsNotNull(scope);
            var session = scope.Container.Resolve<Expedition>();
            var paper = scope.Container.Resolve<PaperHands>();
            var stage = scope.Container.Resolve<WalkSurface>();
            Assert.IsTrue(stage.TryFind(Vector3.zero, out Vector3 start));
            Assert.IsTrue(stage.CanReach(start, Vector3.back * 8));
            var render = new GameFrame();

            for (int i = 0; i < session.Arms.Kit.Size; i++)
            {
                if (i > 0)
                {
                    Assert.IsTrue(session.Arms.TryEquip((WeaponId)i));
                }

                float timeout = Time.realtimeSinceStartup + 5;

                while (session.Arms.Action != WeaponMotion.Ready && Time.realtimeSinceStartup < timeout)
                {
                    yield return null;
                }

                yield return null;
                Assert.AreEqual(WeaponMotion.Ready, session.Arms.Action);
                paper.Camera.Render();
                render.Capture("range-" + i);
            }

            LogAssert.NoUnexpectedReceived();
        }
    }
}
