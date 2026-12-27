using Cysharp.Threading.Tasks;
using Landing.Presentation;
using Landing.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace Landing.Entry
{
    public class MilaComparisonScope : LifetimeScope
    {
        private const string MapName = "Playground";
        [SerializeField] private StudyAssets _assets;

        private void Start()
        {
            LoadMapAsync().Forget();
        }

        public void RegisterStudy(IContainerBuilder builder)
        {
            builder.Register<PrintView>(Lifetime.Scoped);
            builder.Register<PlayerMotor>(Lifetime.Scoped);
            builder.Register<PlayerSight>(Lifetime.Scoped);
            builder.Register<StudyPlayback>(Lifetime.Scoped);
            builder.Register<MilaIllustration>(Lifetime.Scoped);
            builder.Register<MilaSculpture>(Lifetime.Scoped);
            builder.Register<StudyFloor>(Lifetime.Scoped);
            builder.Register<StudyOrbit>(Lifetime.Scoped);
            builder.Register<StudyLamp>(Lifetime.Scoped);
            builder.Register<StudyLabels>(Lifetime.Scoped);
            builder.RegisterEntryPoint<MilaStudyPresenter>().AsSelf();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            if (_assets == null)
            {
                throw new MissingReferenceException("The Mila comparison is missing its asset bindings.");
            }

            _assets.Validate();
            builder.RegisterInstance(_assets);
        }

        private async UniTask LoadMapAsync()
        {
            using (EnqueueParent(this))
            {
                await SceneManager.LoadSceneAsync(MapName, LoadSceneMode.Additive)
                    .ToUniTask(cancellationToken: destroyCancellationToken);
            }

            Scene map = SceneManager.GetSceneByName(MapName);

            if (map.isLoaded)
            {
                SceneManager.SetActiveScene(map);
            }
        }
    }
}
