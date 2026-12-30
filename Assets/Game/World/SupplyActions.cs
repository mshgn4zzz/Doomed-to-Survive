using Landing.Application;
using Landing.Audio;
using Landing.Survival;

namespace Landing.World
{
    public partial class SupplyActions
    {
        private const string Interrupted = "Действие прервано";
        private readonly Expedition _session;
        private readonly PlayerArms _arms;
        private readonly Encounter _enemies;
        private readonly MilaPawn _mila;
        private readonly MilaOrders _orders;
        private readonly FieldFeedback _feedback;
        private readonly FieldNames _names;
        private readonly Soundstage _audio;
        private readonly RattleRack _rattles;
        private readonly PlayerSight _sight;

        public SupplyActions(Expedition session, PlayerArms arms, Encounter enemies, MilaPawn mila,
            MilaOrders orders, FieldFeedback feedback, FieldNames names, Soundstage audio,
            RattleRack rattles, PlayerSight sight)
        {
            _session = session;
            _arms = arms;
            _enemies = enemies;
            _mila = mila;
            _orders = orders;
            _feedback = feedback;
            _names = names;
            _audio = audio;
            _rattles = rattles;
            _sight = sight;
        }

        public TransferResult Start(Item item, bool isMila, UseIntent intent = UseIntent.Self)
        {
            TransferResult result = _session.StartUse(item, isMila, _orders.IsTogether(), _enemies.IsSafe(), intent);
            return Prepare(result, isMila);
        }

        public TransferResult StandWatch()
        {
            TransferResult result = _session.StandWatch(_orders.IsTogether(), _enemies.IsSafe());
            if (result == TransferResult.Done)
            {
                if (_session.Gift.IsForCamp && _session.Gift.IsActive)
                {
                    return StartExchange(result);
                }

                AskToWake();
            }

            return Prepare(result, true);
        }

        private void AskToWake()
        {
            _feedback.Say("Разбуди, если что. Только сразу, ладно?", 2.77f, VoiceTone.Quiet);
        }

        public TransferResult Aid(bool isMila, bool isHelping)
        {
            TransferResult result = _session.StartHealing(isMila, isHelping, _orders.IsTogether());
            return Prepare(result, isMila);
        }

        public void ReadCommands(FieldInput input)
        {
            bool isShared = _session.IsOccupiedTogether();
            if (isShared || _session.PlayerUse.IsActive)
            {
                bool isLeaving = input.IsJump || input.Selected > 0 || input.Wheel != 0 ||
                    input.IsSprint && input.Move.sqrMagnitude > .01f;
                bool isAttack = input.IsPressed || input.IsHeavy || input.IsBash;

                if (isAttack || isLeaving || input.IsReload || isShared && input.IsAiming)
                {
                    if (isAttack)
                    {
                        _arms.WaitForRelease();
                    }

                    if (_session.Cooking.IsActive)
                    {
                        _session.Cooking.Cancel();
                    }
                    else if (_session.Gift.IsActive)
                    {
                        _session.Gift.Cancel();
                    }
                    else if (_session.IsBeingTreated())
                    {
                        Interrupt(_session.MilaUse);
                    }
                    else
                    {
                        Interrupt(_session.PlayerUse);
                    }
                }

                return;
            }

            if (input.IsLight)
            {
                Explain(Start(Item.Lamp, false));
            }
            else if (input.IsLure)
            {
                Explain(Start(Item.Rattle, false));
            }
            else if (input.IsAid)
            {
                Explain(Aid(false, false));
            }
        }

        public void Advance(bool isMila, float dt)
        {
            ItemUse use = _session.PlayerUse;

            if (isMila)
            {
                use = _session.MilaUse;
            }

            if (use.IsActive == false)
            {
                return;
            }

            float last = use.Phase;
            bool isInReach = use.IsHelping == false && use.IsCamping == false || _orders.IsTogether();

            if (use.IsHelping && _orders.CanWorkTogether() == false)
            {
                dt *= .396f;
                isInReach &= use.Phase < .27f;
            }

            bool isSafe = use.Item != Item.Bedroll || _enemies.IsSafe();
            UseStep step = _session.AdvanceUse(isMila, dt, isInReach, isSafe);

            if (step == UseStep.Interrupted)
            {
                Interrupt(use);
                return;
            }

            if (isMila && use.Item == Item.Bedroll)
            {
                if (last < .117f && use.Phase >= .117f)
                {
                    Open(use.Item, true);
                }

                if (last < .276f && use.Phase >= .276f || last < .876f && use.Phase >= .876f)
                {
                    Play("cloth1", true, .59f);
                }
            }
            else if (last < .28f && use.Phase >= .28f)
            {
                Open(use.Item, isMila);
            }

            if (step == UseStep.Applied)
            {
                Finish(use, isMila);
            }
        }

        public void Interrupt(ItemUse use)
        {
            if (use.IsApplied == false && use.IsAutomatic == false)
            {
                _feedback.Tell(Interrupted, 1.24f);
            }

            use.Cancel();
        }

        private TransferResult Prepare(TransferResult result, bool isMila)
        {
            if (result != TransferResult.Done)
            {
                return result;
            }

            if (isMila == false || _session.IsBeingTreated())
            {
                _arms.CancelInput();
            }

            if (_feedback.Message == Interrupted)
            {
                _feedback.Tell("", 0);
            }

            if (_session.IsBeingTreated())
            {
                _feedback.Say("Дай я посмотрю. Руку на весу подержишь?", 2.2f, VoiceTone.Quiet);
            }
            else if (_session.PlayerUse.IsActive && _session.PlayerUse.IsHelping)
            {
                _feedback.Say("Только потихоньку, ладно?", 1.94f, VoiceTone.Quiet);
            }

            Play("cloth2", isMila, .32f);
            return result;
        }

        private void Explain(TransferResult result)
        {
            if (result != TransferResult.Done)
            {
                _feedback.Tell(_names.Explain(result));
            }
        }

        private void Open(Item item, bool isMila)
        {
            switch (item)
            {
                case Item.Broth:
                case Item.SweetDrink:
                case Item.Stew:
                case Item.Milk:
                    Play("impactMetal_light_001", isMila, .48f);
                    break;

                case Item.Medkit:
                case Item.Bedroll:
                    Play("beltHandle1", isMila, .49f);
                    break;

                case Item.Water:
                case Item.Tablets:
                    Play("impactGlass_light_000", isMila, .23f);
                    break;

                case Item.Rattle:
                case Item.Dressing:
                case Item.Bandage:
                    Play("cloth1", isMila, .42f);
                    break;
            }
        }

        private void Finish(ItemUse use, bool isMila)
        {
            if (use.Item == Item.Rattle)
            {
                _rattles.Toss(_sight.Eye);
                Play("cloth1", false, .65f);
                return;
            }

            if (use.Item == Item.Lamp)
            {
                Play("impactMetal_light_001", false, .43f);
                return;
            }

            Play("cloth2", isMila, .41f);

            if (use.IsHelping)
            {
                string speech = "Ай… Спасибо. Теперь вроде держится.";

                if (isMila)
                {
                    speech = "Готово. Только рукой пока не дёргай.";

                    if (use.Item == Item.Tablets)
                    {
                        speech = "Вот, запей. Я пока постою на стрёме.";
                    }
                }

                else if (use.Item == Item.Tablets)
                {
                    speech = "Спасибо. От этой дряни мутит до сих пор.";
                }

                _feedback.Say(speech);
                return;
            }

            if (isMila && use.Item == Item.Bedroll)
            {
                _feedback.Say("Уже утро? А, да… Тут же всегда так.", 2.46f, VoiceTone.Quiet);
            }
            else if (isMila)
            {
                _feedback.Tell("Мила   ·   " + _names.GetName(use.Item), 1.5f);
            }
            else if (use.Item == Item.Bedroll)
            {
                _feedback.ShowRest();
                _feedback.Tell("Удалось немного поспать");
            }
        }

        private void Play(string cue, bool isMila, float volume)
        {
            if (isMila)
            {
                _audio.At(cue, _mila.Position, volume);
                return;
            }

            _audio.Play(cue, volume);
        }
    }
}
