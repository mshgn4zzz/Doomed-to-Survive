using Landing.Application;
using Landing.Survival;

namespace Landing.World
{
    public class FieldSimulation
    {
        private readonly Expedition _session;
        private readonly PlayerSight _sight;
        private readonly PaperHands _hands;
        private readonly LootYard _stock;
        private readonly PlayerArms _arms;
        private readonly Encounter _enemies;
        private readonly MilaDirector _brain;
        private readonly MilaPawn _mila;
        private readonly ShootingGallery _gallery;
        private readonly ImpactPool _effects;
        private readonly SoundTimer _voice;
        private readonly MilaVoice _speech;
        private readonly LabActions _lab;
        private readonly FieldFeedback _feedback;
        private readonly FieldInteraction _use;
        private readonly TrialDirector _trial;
        private readonly SupplyActions _supplies;
        private readonly RattleRack _rattles;

        public FieldSimulation(Expedition session, PlayerSight sight, PaperHands hands, LootYard stock, PlayerArms arms,
            Encounter enemies, MilaDirector brain, ShootingGallery gallery, ImpactPool effects, SoundTimer voice,
            LabActions lab, FieldFeedback feedback, FieldInteraction use, TrialDirector trial, SupplyActions supplies,
            MilaVoice speech, RattleRack rattles, MilaPawn mila)
        {
            _session = session;
            _sight = sight;
            _hands = hands;
            _stock = stock;
            _arms = arms;
            _enemies = enemies;
            _brain = brain;
            _mila = mila;
            _gallery = gallery;
            _effects = effects;
            _voice = voice;
            _lab = lab;
            _feedback = feedback;
            _use = use;
            _trial = trial;
            _supplies = supplies;
            _speech = speech;
            _rattles = rattles;
        }

        public void Advance(FieldInput input, float dt)
        {
            _feedback.Advance(dt);
            _voice.Advance(dt);
            _session.Advance(dt);

            bool isResting = _feedback.Resting > .18f;
            bool isSurrendering = isResting == false && _session.Player.Body.IsDown && input.IsReturn;
            if (isResting == false)
            {
                _lab.Handle(input);
            }

            bool isReturning = TryReturnToLift(isSurrendering);
            bool isHoldingTrigger = input.IsHeld || input.IsHeavy;
            if (isReturning || isResting)
            {
                input = default;
            }

            if (_use.Pickup.IsActive && _use.Pickup.IsHeld == false && (input.IsPressed || input.IsBash ||
                input.IsReload || input.IsHeavy || input.Selected > 0 || input.Wheel != 0 || input.IsSprint))
            {
                _use.Clear();
            }

            if (_session.Player.Body.IsDown)
            {
                _use.Clear();
            }
            else
            {
                _supplies.ReadCommands(input);
            }

            bool isBusy = _session.PlayerUse.IsActive || _session.IsOccupiedTogether() || _use.Pickup.IsActive;

            if (isBusy)
            {
                input.IsAiming = false;
                input.IsSprint = false;
                input.Lean = 0;
                input.Move *= .48f;

                if (_session.PlayerUse.IsActive && _session.PlayerUse.Item == Item.Bedroll)
                {
                    input.Move = default;
                    input.IsCrouch = true;
                }
            }

            bool isHelping = isBusy == false && _use.IsMila && input.IsUseHeld && _session.Mila.Body.IsDown &&
                _session.Player.Body.IsDown == false && _session.Arms.IsAttacking() == false;

            if (isHelping)
            {
                _arms.CancelInput();
                _session.Arms.Cancel();
                input.Move = _use.ApproachMila(input.Move);
                input.IsCrouch = true;
                input.IsJump = false;
                input.IsAiming = false;
                input.IsSprint = false;
                input.Lean = 0;
            }

            _sight.Advance(input, dt);
            _sight.WatchHands(_mila.Position, input, dt);

            if (isHelping)
            {
                _use.GuideRescue(input, dt);
            }

            if (isBusy || isHelping)
            {
                _arms.Advance(default, dt);
            }
            else
            {
                _arms.Advance(input, dt);
            }

            if ((isReturning || isResting) && isHoldingTrigger)
            {
                _arms.WaitForRelease();
            }

            _gallery.Advance(dt);
            _stock.Advance(dt);
            _trial.Advance(dt);
            _rattles.Advance(dt);
            _enemies.Advance(dt);
            if (TryReturnToLift(false))
            {
                input = default;
            }
            else if (_session.Player.Body.IsDown)
            {
                _session.Arms.UpdatePosture();
            }

            _supplies.Advance(false, dt);
            int rescues = _session.Rescues;
            _sight.FollowRescue(_mila.Position, input, _brain.ReviveTime, dt);
            _brain.Advance(dt);
            if (_brain.ReviveTime > 0 && _sight.CanReachRescuer(_mila.Position) == false)
            {
                _mila.Assist.Rescue.Hide();
            }

            _use.Advance(input, dt);
            if (_session.Rescues > rescues)
            {
                _sight.FinishRescue(input);
            }

            _hands.Advance(dt, _use);
            _effects.Advance(dt);
            _speech.Advance(dt);
        }

        public void ReleaseInput()
        {
            _arms.CancelInput();
            _use.Clear();
        }

        private bool TryReturnToLift(bool isSurrendering)
        {
            if (_session.TryReturnToLift(isSurrendering) == false)
            {
                return false;
            }

            _brain.StopRescue();
            _arms.WaitForRelease();
            _use.Clear();
            _sight.ReturnToLift();
            _feedback.ClearSpeech();
            _feedback.ShowRest();
            if (_session.Mila.Body.IsDown)
            {
                _feedback.Tell("Мила осталась там, где упала. Вернись за ней.", 3.2f);
            }
            else
            {
                _feedback.Tell("Площадка № 9   ·   вещи сохранены");
            }

            return true;
        }
    }
}
