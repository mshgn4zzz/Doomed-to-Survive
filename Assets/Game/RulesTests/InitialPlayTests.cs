using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Landing.RulesTests
{
    public class InitialPlayTests
    {
        [UnityTest]
        public IEnumerator OpenPrologueWhenPlayStartsInAnUntitledDefaultScene()
        {
            if (UnityEngine.Application.isBatchMode == false)
            {
                Assert.Ignore("The clean startup check requires a separate batch editor.");
            }

            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            yield return new EnterPlayMode();
            float until = Time.realtimeSinceStartup + 6;

            while (SceneManager.GetActiveScene().name != "Prologue" && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.AreEqual("Assets/Scenes/Prologue.unity", SceneManager.GetActiveScene().path);
            yield return new ExitPlayMode();
        }
    }
}
