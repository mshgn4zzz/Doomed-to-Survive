using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class LabActions
    {
        private readonly FieldRig _rig;
        private readonly FieldFeedback _feedback;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly Expedition _session;
        private readonly MilaPawn _mila;
        private readonly MilaDirector _brain;
        private readonly MilaOrders _orders;
        private readonly Encounter _enemies;
        private readonly LootYard _stock;
        private readonly Soundstage _audio;
        private readonly TrialDirector _trial;

        public LabActions(FieldRig rig, FieldFeedback feedback, PlayerMotor motor, PlayerSight sight,
            Expedition session, MilaPawn mila, MilaDirector brain, MilaOrders orders, Encounter enemies, LootYard stock,
            Soundstage audio, TrialDirector trial)
        {
            _rig = rig;
            _feedback = feedback;
            _motor = motor;
            _sight = sight;
            _session = session;
            _mila = mila;
            _brain = brain;
            _orders = orders;
            _enemies = enemies;
            _stock = stock;
            _audio = audio;
            _trial = trial;
        }

        public void Execute(int key)
        {
            switch (key)
            {
                case 2:
                    _session.Player.Body.SpendNeeds(38, 42, 75);
                    _session.Mila.Body.SpendNeeds(35, 38, 63);
                    _feedback.Tell("Оба голодны и не выспались.   Tab   Вещмешок", 3);
                    break;

                case 3:
                    _session.Player.Body.EndProtection();
                    _session.Player.Body.Hurt(56, 0, 0, 4);
                    _feedback.ShowDamage();
                    _feedback.Tell("Ранение   ·   позовите Милу или перевяжитесь");
                    break;

                case 4:
                    _session.Mila.Body.EndProtection();
                    _mila.TryDamage(150, 0, 0, 0);
                    _feedback.Tell("Подойдите к Миле и удерживайте F", 3.86f);
                    break;

                case 5:
                    _enemies.Spawn(Breed.Butcher);
                    break;

                case 6:
                    _enemies.Spawn(Breed.Weaver);
                    break;

                case 7:
                    _enemies.Spawn(Breed.Butcher);
                    _enemies.Spawn(Breed.Weaver);
                    break;

                case 8:
                    _trial.Reset();
                    _enemies.Clear();
                    _brain.Reset();
                    _stock.RefillAll();
                    _session.Player.Body.Restore();
                    _session.Mila.Body.Restore();
                    _session.Supply(_session.Player, 2);
                    _session.Supply(_session.Mila, 1);
                    _session.Player.Pack.Add(Item.Cloth, 5);
                    _session.Player.Pack.Add(Item.Scrap, 4);
                    _session.Player.Pack.Add(Item.Tape, 2);
                    _session.Player.Pack.Add(Item.RawWater, 2);
                    _feedback.Tell("Полигон свободен. Припасы восстановлены");
                    _audio.Play("Ready", .44f);
                    break;

                case 9:
                    Respawn();
                    break;

                case 10:
                    _session.Player.Body.EndProtection();
                    _session.Player.Body.Hurt(150);
                    _feedback.ShowDamage();
                    _feedback.Tell("Мила попытается поднять вас");
                    break;

                case 11:
                    _trial.Toggle();
                    break;
            }
        }

        public void Respawn()
        {
            _trial.Reset();
            _enemies.Clear();
            _session.Player.Body.Restore();
            _session.Mila.Body.Restore();
            _session.Arms.Cancel();
            _motor.Warp(_rig.Spawn);
            _sight.ResetView();
            _mila.Actor.Warp(_rig.PartnerSpawn);
            _orders.Direct(Order.Explore);
            _brain.Reset();
            _feedback.ShowRest();
            _feedback.Say("Мы опять у лифта… Ты это помнишь?");
            _feedback.Tell("Площадка № 9   ·   вещи сохранены");
        }

        public void Handle(FieldInput input)
        {
            if (input.TestNumber >= 2)
            {
                Execute(input.TestNumber);
                return;
            }

            if (_session.Player.Body.IsDown)
            {
                if (input.IsReturn || _session.Player.Body.DownSeconds > 16)
                {
                    Respawn();
                }

                return;
            }

            if (input.IsRecall)
            {
                if (_session.Order == Order.Follow)
                {
                    _orders.Direct(Order.Hold);
                }
                else
                {
                    _orders.Direct(Order.Follow);
                }
            }

            if (input.IsPoint)
            {
                _orders.SendToSight();
            }

            if (input.IsFireOrder)
            {
                _orders.ToggleFire();
            }

            if (input.IsLight)
            {
                _session.ChangeLight();
                _audio.Play("impactMetal_light_001", .39f, 1.16f);
            }

            if (input.IsAid)
            {
                if (_session.Player.TryHeal(_session.Player.Body))
                {
                    _feedback.Tell("Перевязка завершена");
                    _audio.Play("cloth1", .67f);
                }
                else
                {
                    _feedback.Tell("Нечем перевязаться или нет ран");
                }
            }
        }
    }
}
