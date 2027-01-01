#if UNITY_EDITOR
using Landing.Presentation;
using Landing.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace Landing.Entry
{
    public class MilaPreview
    {
        private const string RequestKey = "Landing.Playground.PreviewMila";

        public AsyncOperation Open()
        {
            AsyncOperation loading = SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            SessionState.SetBool(RequestKey, true);
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            loading.completed += OnLoaded;
            return loading;
        }

        public bool TryRegister(IContainerBuilder builder)
        {
            if (SessionState.GetBool(RequestKey, false) == false)
            {
                return false;
            }

            SessionState.EraseBool(RequestKey);
            builder.Register<PrintView>(Lifetime.Scoped);
            builder.Register<PlayerMotor>(Lifetime.Scoped);
            builder.Register<PlayerSight>(Lifetime.Scoped);
            builder.Register<StudyPlayback>(Lifetime.Scoped);
            builder.Register<MilaIllustration>(Lifetime.Scoped);
            builder.Register<StudyFloor>(Lifetime.Scoped);
            builder.Register<StudyOrbit>(Lifetime.Scoped);
            builder.Register<StudyLamp>(Lifetime.Scoped);
            builder.Register<StudyLabels>(Lifetime.Scoped);
            builder.RegisterEntryPoint<MilaStudyPresenter>().AsSelf();
            return true;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                ClearRequest();
            }
        }

        private void OnLoaded(AsyncOperation loading)
        {
            loading.completed -= OnLoaded;
            ClearRequest();
        }

        private void ClearRequest()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            SessionState.EraseBool(RequestKey);
        }
    }
}
#endif
