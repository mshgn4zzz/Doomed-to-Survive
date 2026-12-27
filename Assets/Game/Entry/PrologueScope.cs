using Landing.Audio;
using Landing.Presentation;
using Landing.World;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Landing.Entry
{
    public class PrologueScope : LifetimeScope
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _entrance;
        [SerializeField] private Transform _hinge;
        [SerializeField] private Transform _landing;
        [SerializeField] private Transform _corridor;
        [SerializeField] private Transform _monitor;

        protected override void Configure(IContainerBuilder builder)
        {
            if (_camera == null || _entrance == null || _hinge == null || _landing == null ||
                _corridor == null || _monitor == null)
            {
                throw new MissingReferenceException("Check the camera, monitor, landing and corridor bindings.");
            }

            var stage = new BalconyRig(_camera, _entrance, _hinge, _landing, _corridor, _monitor);
            builder.RegisterInstance(stage);
            builder.Register<ArtLibrary>(Lifetime.Scoped);
            builder.Register<Soundstage>(Lifetime.Scoped);
            builder.Register<PrintView>(Lifetime.Scoped);
            builder.Register<OpeningView>(Lifetime.Scoped);
            builder.Register(_ => new PropLibrary(Color.clear, "Paper/Opening"), Lifetime.Scoped);
            builder.Register<BalconyHands>(Lifetime.Scoped);
            builder.Register<BalconyStage>(Lifetime.Scoped);
            builder.RegisterEntryPoint<OpeningPresenter>().AsSelf();
        }
    }
}
