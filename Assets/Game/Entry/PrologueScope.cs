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

        protected override void Configure(IContainerBuilder builder)
        {
            if (_camera == null || _entrance == null)
            {
                throw new MissingReferenceException("The prologue requires a camera and the balcony door.");
            }

            builder.RegisterInstance(new BalconyRig(_camera, _entrance));
            builder.Register<ArtLibrary>(Lifetime.Scoped);
            builder.Register<Soundstage>(Lifetime.Scoped);
            builder.Register<PrintView>(Lifetime.Scoped);
            builder.Register<OpeningView>(Lifetime.Scoped);
            builder.Register<BalconyStage>(Lifetime.Scoped);
            builder.RegisterEntryPoint<OpeningPresenter>().AsSelf();
        }
    }
}
