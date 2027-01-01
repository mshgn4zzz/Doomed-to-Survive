using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Presentation;
using Landing.Survival;
using Landing.World;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Landing.Entry
{
    public class RangeScope : LifetimeScope
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private StairLight[] _switches;
        [SerializeField] private EncounterArea[] _areas;
        [SerializeField] private Color _outlineColor = new Color(1, .79f, .25f);
        [SerializeField] private FieldOptions _fieldOptions = new FieldOptions();

#if UNITY_EDITOR
        [ContextMenu("Просмотр Милы")]
        public void OpenMilaPreview()
        {
            if (IsPreviewAvailable() == false)
            {
                return;
            }

            var preview = new MilaPreview();
            preview.Open();
        }
#endif

        protected override void Configure(IContainerBuilder builder)
        {
            if (_camera == null)
            {
                throw new MissingReferenceException("The playground requires a camera.");
            }

            if (_fieldOptions == null)
            {
                throw new MissingReferenceException("The playground requires field options.");
            }

            builder.RegisterInstance(new FieldRig(_camera, _outlineColor, _switches, _areas));
            RegisterRules(builder);
            RegisterInfrastructure(builder);

#if UNITY_EDITOR
            var preview = new MilaPreview();
            if (preview.TryRegister(builder))
            {
                return;
            }
#endif

            RegisterActors(builder);
            RegisterPlayground(builder);
            RegisterInterface(builder);
            builder.RegisterEntryPoint<RangePresenter>().AsSelf();
        }

#if UNITY_EDITOR
        [ContextMenu("Просмотр Милы", true)]
        private bool IsPreviewAvailable()
        {
            return UnityEngine.Application.IsPlaying(gameObject) && Container != null &&
                Container.TryResolve<RangePresenter>(out _);
        }
#endif

        private void RegisterRules(IContainerBuilder builder)
        {
            builder.Register<Workshop>(Lifetime.Scoped);
            builder.Register<Loadout>(Lifetime.Scoped);
            builder.Register<Expedition>(Lifetime.Scoped);
            builder.Register<InteractionClock>(Lifetime.Scoped);
            builder.Register<CompanionMind>(Lifetime.Scoped);
            builder.Register<Conversation>(Lifetime.Scoped);
            builder.Register<ChartBook>(Lifetime.Scoped);
            builder.Register<RebuildTrial>(Lifetime.Scoped);
            builder.Register<FieldNames>(Lifetime.Scoped);
        }

        private void RegisterInfrastructure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_fieldOptions);
            builder.Register<FieldFeedback>(Lifetime.Scoped);
            builder.Register<DeviceInput>(Lifetime.Scoped);
            builder.Register<ArtLibrary>(Lifetime.Scoped);
            builder.Register<StructureLibrary>(Lifetime.Scoped);
            builder.Register(_ => new PropLibrary(_outlineColor, "Paper/Props", "Paper/Handling",
                "Paper/Partner", "Paper/Parcel"), Lifetime.Scoped);
            builder.Register<WeaponPlates>(Lifetime.Scoped);
            builder.Register<Surveyor>(Lifetime.Scoped);
            builder.Register<WalkSurface>(Lifetime.Scoped);
            builder.Register<Soundstage>(Lifetime.Scoped);
            builder.Register<SoundTimer>(Lifetime.Scoped);
            builder.Register<ImpactPool>(Lifetime.Scoped);
        }

        private void RegisterActors(IContainerBuilder builder)
        {
            builder.Register<PlayerMotor>(Lifetime.Scoped);
            builder.Register<PlayerSight>(Lifetime.Scoped);
            builder.Register<PlayerArms>(Lifetime.Scoped);
            builder.Register<PaperHands>(Lifetime.Scoped);
            builder.Register<PlayerAssist>(Lifetime.Scoped);
            builder.Register<MilaPawn>(Lifetime.Scoped);
            builder.Register<MilaOrders>(Lifetime.Scoped);
            builder.Register<MilaVoice>(Lifetime.Scoped);
            builder.Register<MilaDirector>(Lifetime.Scoped);
            builder.Register<PartnerDialogue>(Lifetime.Scoped);
            builder.Register<Encounter>(Lifetime.Scoped);
        }

        private void RegisterPlayground(IContainerBuilder builder)
        {
            builder.Register<LootYard>(Lifetime.Scoped);
            builder.Register<ShootingGallery>(Lifetime.Scoped);
            builder.Register<PanelGeometry>(Lifetime.Scoped);
            builder.Register<ShiftingHall>(Lifetime.Scoped);
            builder.Register<TrialDirector>(Lifetime.Scoped);
            builder.Register<RattleRack>(Lifetime.Scoped);
            builder.Register<SupplyActions>(Lifetime.Scoped);
            builder.Register<LabActions>(Lifetime.Scoped);
            builder.Register<FieldInteraction>(Lifetime.Scoped);
            builder.Register<FieldSimulation>(Lifetime.Scoped);
        }

        private void RegisterInterface(IContainerBuilder builder)
        {
            builder.Register<PrintView>(Lifetime.Scoped);
            builder.Register<WeaponPanel>(Lifetime.Scoped);
            builder.Register<ChartGrip>(Lifetime.Scoped);
            builder.Register<ChartView>(Lifetime.Scoped);
            builder.Register<ChartPresenter>(Lifetime.Scoped);
            builder.Register<Wayfinding>(Lifetime.Scoped);
            builder.Register<FieldView>(Lifetime.Scoped);
            builder.Register<FieldPresenter>(Lifetime.Scoped);
            builder.Register<DialogueView>(Lifetime.Scoped);
            builder.Register<DialoguePresenter>(Lifetime.Scoped);
            builder.Register<Stationery>(Lifetime.Scoped);
            builder.Register<FieldBook>(Lifetime.Scoped);
            builder.Register<BookPresenter>(Lifetime.Scoped);
        }
    }
}
