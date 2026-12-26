using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Landing.FirstRun
{
    public class StartDefaultScene : IProcessSceneWithReport
    {
        private Scene _empty;

        int IOrderedCallback.callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null || BuildPipeline.isBuildingPlayer || SceneManager.sceneCount != 1)
            {
                return;
            }

            if (IsDefaultScene(scene) == false)
            {
                return;
            }

            _empty = scene;
            EditorApplication.delayCall += LoadFirstScene;
        }

        private bool IsDefaultScene(Scene scene)
        {
            if (string.IsNullOrEmpty(scene.path) == false || scene.rootCount > 3)
            {
                return false;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.transform.childCount > 0)
                {
                    return false;
                }

                if (root.name != "Main Camera" && root.name != "Directional Light" && root.name != "Global Volume")
                {
                    return false;
                }
            }

            return true;
        }

        private void LoadFirstScene()
        {
            if (EditorApplication.isPlaying == false || _empty != SceneManager.GetActiveScene())
            {
                return;
            }

            if (IsDefaultScene(_empty))
            {
                SceneManager.LoadSceneAsync("Assets/Scenes/Prologue.unity");
            }
        }
    }
}
