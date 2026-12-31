using Landing.Application;
using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using UnityEngine;

namespace Landing.Presentation
{
    public class FieldPresenter
    {
        private readonly FieldView _view;
        private readonly WeaponPanel _panel;
        private readonly Expedition _session;
        private readonly FieldNames _names;
        private readonly PlayerMotor _motor;
        private readonly PlayerArms _arms;
        private readonly PlayerSight _sight;
        private readonly MilaPawn _mila;
        private readonly MilaOrders _orders;
        private readonly MilaDirector _brain;
        private readonly FieldFeedback _feedback;
        private readonly Encounter _enemies;
        private readonly FieldInteraction _use;
        private readonly FieldOptions _options;
        private readonly RebuildTrial _trial;
        private readonly FieldRig _rig;
        private float _nextStatus;
        private float _hitTime;
        private int _playerHealth;
        private int _milaHealth;
        private int _rounds;
        private int _reserve;
        private WeaponId _item;
        private bool _isReloading;

        public FieldPresenter(FieldView view, Expedition session, FieldNames names, PlayerMotor motor,
            PlayerSight sight, MilaPawn mila, MilaOrders orders, MilaDirector brain, FieldFeedback feedback,
            Encounter enemies, FieldInteraction use, FieldOptions options, WeaponPanel panel, RebuildTrial trial,
            FieldRig rig, PlayerArms arms)
        {
            _view = view;
            _panel = panel;
            _session = session;
            _names = names;
            _motor = motor;
            _arms = arms;
            _sight = sight;
            _mila = mila;
            _orders = orders;
            _brain = brain;
            _feedback = feedback;
            _enemies = enemies;
            _use = use;
            _options = options;
            _trial = trial;
            _rig = rig;
        }

        public bool IsVisible { get; private set; } = true;

        public void SetVisible(bool isVisible)
        {
            if (IsVisible == isVisible)
            {
                return;
            }

            IsVisible = isVisible;
            _view.SetVisible(isVisible);
            _panel.SetVisible(isVisible);
            _nextStatus = 0;
        }

        public void Refresh(float dt, bool isObserving)
        {
            SetVisible(isObserving == false || _session.Player.Body.IsDown);

            if (IsVisible == false)
            {
                return;
            }

            Weapon current = _session.Arms.Current;
            float cost = WeaponCycle.ShoveCost;

            if (current.IsMelee)
            {
                cost = current.Cost;
            }

            _view.State.ShowEffort(_session.Player.Body, cost, dt);
            bool isBusy = _sight.Aim > .16f || _session.Arms.IsAttacking() || _session.PlayerUse.IsActive ||
                _session.IsOccupiedTogether();
            _options.AdvanceBriefing(dt, isBusy);
            bool isStanding = _session.Player.Body.IsDown == false;
            _view.Hints.Refresh(_options.IsShowingHints && isStanding, current.IsMelee,
                _options.IsBriefing && isStanding, dt);
            _nextStatus -= dt;

            int health = Mathf.CeilToInt(_session.Player.Body.Health);
            int partner = Mathf.CeilToInt(_session.Mila.Body.Health);
            int reserve = _session.Player.Pack.Count(current.Ammo);
            bool isReloading = _session.Arms.Action == WeaponMotion.Reload;
            if (_nextStatus <= 0 || current.Id != _item || _playerHealth != health || _milaHealth != partner ||
                _isReloading != isReloading || _rounds != current.Loaded || _reserve != reserve)
            {
                _playerHealth = health;
                _milaHealth = partner;
                _rounds = current.Loaded;
                _reserve = reserve;
                _item = current.Id;
                _isReloading = isReloading;
                _nextStatus = .089f;
                UpdateGauges();
            }

            UpdateCompass();
            UpdateReticle(dt);
            ShowMessages();
            ShowState();
        }

        private void UpdateGauges()
        {
            Vitals body = _session.Player.Body;
            Vitals partner = _session.Mila.Body;
            int distance = Mathf.RoundToInt(Vector3.Distance(_motor.Position, _mila.Position));
            int health = Mathf.CeilToInt(partner.Health);
            string info = $"МИЛА  {health}  ·  {distance}м";
            string activity = _names.GetName(_session.Activity);

            if (_session.MilaUse.IsActive)
            {
                activity = _names.GetName(_session.MilaUse.Item);

                if (_session.MilaUse.IsHelping)
                {
                    activity = "Помогает вам";
                }
                else if (_session.MilaUse.IsSleeping)
                {
                    activity = "Спит";
                }
                else if (_session.MilaUse.IsCamping)
                {
                    activity = "Стелет спальник";
                    if (_session.MilaUse.IsApplied)
                    {
                        activity = "Собирается";
                    }
                }
            }

            if (_session.Craft.IsActive)
            {
                activity = "Рвёт ткань на бинт";
                if (_session.Craft.Plan.Result == Item.Filter)
                {
                    activity = "Собирает фильтр";
                }
                else if (_session.Craft.Plan.Result == Item.Water)
                {
                    activity = "Фильтрует воду";
                }
            }

            if (_orders.IsReturning && _session.Activity == Plan.Retrieve)
            {
                activity = "Несёт припасы";
                if (_orders.IsWaiting)
                {
                    activity = "Ждёт вас";
                }
            }

            if (_session.Gift.IsActive)
            {
                activity = "Берёт припасы";
                if (_session.Gift.IsWeapon)
                {
                    activity = "Осматривает оружие";
                }
                else if (_session.Gift.IsBundle)
                {
                    activity = "Принимает вещи";
                }

                if (_session.Gift.IsFromMila)
                {
                    activity = "Делится с вами";
                }
            }

            if (_session.Cooking.IsActive)
            {
                activity = "Готовит с вами";
                if (_session.Cooking.Plan.Result == Item.Water)
                {
                    activity = "Фильтрует воду";
                }
            }

            _view.Compass.ShowPartner(info, activity, partner.Health < 35);
            _view.State.Show(body, GetSymptoms(body));
            Weapon weapon = _session.Arms.Current;
            string title = _names.GetName(weapon.Id).ToUpperInvariant();
            string mode = _names.GetMode(weapon.Id);
            string count = weapon.Loaded.ToString("00");
            string reserve = "/  " + _session.Player.Pack.Count(weapon.Ammo);
            string hint = _names.GetName(weapon.Ammo).ToUpperInvariant();
            bool isEmpty = weapon.Loaded == 0;

            if (weapon.IsMelee)
            {
                count = weapon.Damage.ToString();
                reserve = "урон";
                hint = "СИЛЫ   −" + weapon.Cost + "  /  −" + Mathf.RoundToInt(weapon.Cost * WeaponCycle.HeavyCostScale);
                isEmpty = body.Stamina < weapon.Cost;
            }
            else if (isEmpty)
            {
                hint = "R    ПЕРЕЗАРЯДИТЬ";
            }

            if (_session.Arms.Action == WeaponMotion.Reload)
            {
                hint = "ПЕРЕЗАРЯДКА";
            }

            if (_session.PlayerUse.IsActive)
            {
                Item item = _session.PlayerUse.Item;
                title = _names.GetName(item).ToUpperInvariant();
                mode = "В РУКАХ";
                count = _session.Player.Pack.Count(item).ToString("00");
                reserve = "шт.";
                hint = "ЛКМ    ПРЕРВАТЬ";
                isEmpty = false;
            }
            else if (_session.IsBeingTreated())
            {
                title = _names.GetName(_session.MilaUse.Item).ToUpperInvariant();
                mode = "ПОМОЩЬ МИЛЫ";
                count = Mathf.RoundToInt(_session.MilaUse.Phase * 100).ToString();
                reserve = "%";
                hint = "ЛКМ    ПРЕРВАТЬ";
                isEmpty = false;
            }
            else if (_session.Cooking.IsActive)
            {
                title = _names.GetName(_session.Cooking.Plan.Result).ToUpperInvariant();
                mode = "НА ДВОИХ";
                count = Mathf.RoundToInt(_session.Cooking.Phase * 100).ToString();
                reserve = "%";
                hint = "ЛКМ    ПРЕРВАТЬ";
                if (_session.Cooking.IsMade)
                {
                    hint = "КАЖДОМУ ПО ПОРЦИИ";
                }

                isEmpty = false;
            }
            else if (_session.Gift.IsActive)
            {
                Handover gift = _session.Gift;
                title = _names.GetName(gift.Item).ToUpperInvariant();
                mode = "МИЛЕ";
                count = gift.Amount.ToString("00");
                reserve = "шт.";
                hint = "ПЕРЕДАЧА";
                isEmpty = false;

                if (gift.IsWeapon)
                {
                    title = _names.GetName(gift.Weapon.Id).ToUpperInvariant();
                    reserve = "шт.";
                }
                else if (gift.IsBundle)
                {
                    title = "СТОПКА";
                    if (gift.Kinds > 1)
                    {
                        count = gift.Kinds.ToString("00");
                        reserve = "поз.";
                    }
                }

                if (gift.IsFromMila)
                {
                    mode = "ОТ МИЛЫ";
                }
            }
            else if (_use.Fraction > 0)
            {
                title = "ПОМОЩЬ";

                if (_use.Focus != null && _use.Focus.Station == Station.Clinic)
                {
                    title = "МЕДПУНКТ";
                }
                else if (_use.Focus != null && _use.Focus.Station == Station.Rest)
                {
                    title = "ОТДЫХ";
                }

                mode = "ДЕРЖАТЬ F";
                count = Mathf.RoundToInt(_use.Fraction * 100).ToString();
                reserve = "%";
                hint = "ОТПУСТИТЬ F    ПРЕРВАТЬ";
                isEmpty = false;
            }

            if (body.IsDown && _session.Arms.CanDefend() == false)
            {
                title = "БЕЗ ОРУЖИЯ";
                mode = "";
                count = "";
                reserve = "";
                hint = "НЕТ ПИСТОЛЕТА";
                isEmpty = true;
            }

            _view.Gear.Show(title, mode, count, reserve, hint, isEmpty);
            _view.Gear.SetTally(GetTally());
        }

        private string GetTally()
        {
            switch (_trial.Phase)
            {
                case TrialPhase.Warning:
                    int seconds = Mathf.CeilToInt(_trial.Remaining);
                    return $"ВОЛНА {_trial.Wave} / {RebuildTrial.FinalWave}    ЧЕРЕЗ {seconds} с";

                case TrialPhase.Assault:
                    return $"ВОЛНА {_trial.Wave} / {RebuildTrial.FinalWave}    ТВАРИ {_enemies.Alive}";

                case TrialPhase.Return:
                    int distance = Mathf.CeilToInt(Vector3.Distance(_rig.Exit, _motor.Position));
                    return $"ЛИФТ    {distance} м   /   {_trial.Elapsed:0} c";

                default:
                    return $"ТВАРИ {_enemies.Alive}   /   УБИТО {_session.Kills}";
            }
        }

        private void UpdateCompass()
        {
            CompassView compass = _view.Compass;
            Vector3 position = _motor.Position;
            compass.Point(_sight.Yaw, _mila.Position - position, _orders.IsHeading, _orders.Post - position,
                _trial.Phase == TrialPhase.Return, _rig.Exit - position);

            for (int i = 0; i < _enemies.Threats.Count; i++)
            {
                Threat threat = _enemies.Threats[i];

                if (threat.Mind.IsDead)
                {
                    continue;
                }

                Vector3 offset = threat.Position - position;

                if (_options.CanMarkThreat(threat.IsSeen, offset.sqrMagnitude))
                {
                    Tactic state = threat.Mind.State;
                    compass.PlaceThreat(offset, state == Tactic.Windup || state == Tactic.Rush);
                }
            }

            compass.ShowBearings();
        }

        private void UpdateReticle(float dt)
        {
            WeaponCycle arms = _session.Arms;
            float width = 8.6f + arms.Current.Spread * 1.6f + _motor.Energy * 7.6f;

            if (arms.Current.IsMelee == false)
            {
                width += _arms.Bloom * 2.26f;

                if (_motor.IsDucked)
                {
                    width *= .8f;
                }
            }

            float fade = 1 - _sight.Aim * .62f;
            float cycle = 0;

            if (arms.Action == WeaponMotion.Fire)
            {
                width += (1 - arms.GetPhase()) * 14;
            }

            if (arms.Action == WeaponMotion.Reload || arms.IsAttacking())
            {
                cycle = arms.GetPhase();
            }

            if (_motor.IsRunning)
            {
                fade = .19f;
            }

            if (_feedback.Hit > .166f)
            {
                _hitTime = .45f;
            }
            else
            {
                _hitTime = Mathf.Max(0, _hitTime - dt);
            }

            if (_session.PlayerUse.IsActive)
            {
                fade = 0;
                cycle = _session.PlayerUse.Phase;
            }
            else if (_session.IsBeingTreated())
            {
                fade = 0;
                cycle = _session.MilaUse.Phase;
            }
            else if (_session.Cooking.IsActive)
            {
                fade = 0;
                cycle = _session.Cooking.Phase;
            }
            else if (_session.Gift.IsActive)
            {
                fade = 0;
                cycle = _session.Gift.Progress;
            }
            else if (_use.Fraction > 0)
            {
                cycle = _use.Fraction;
            }

            if (_use.Pickup.IsActive || _use.IsMila && string.IsNullOrEmpty(_use.Prompt) == false)
            {
                fade = 0;
            }

            if (_session.Player.Body.IsDown && arms.CanDefend() == false)
            {
                fade = 0;
            }

            _view.Reticle.Show(width * fade, fade, _use.Fraction, _use.IsMila);
            _view.Reticle.Mark(_feedback.Damage, _hitTime / .45f, _feedback.IsWeak, _feedback.IsKill);
            _view.Gear.SetProgress(cycle);
        }

        private void ShowMessages()
        {
            string log = "";
            string speech = "";

            if (_trial.Phase == TrialPhase.Return)
            {
                log = "Дойдите до лифта вдвоём   ·   X   позвать Милу";

                if (_enemies.IsQuiet() == false)
                {
                    log = "У лифта небезопасно. Добейте тварей";
                }
            }

            if (_feedback.Notice > 0 && _session.Cooking.IsActive == false && _session.Gift.IsActive == false)
            {
                log = _feedback.Message;
            }

            if (_feedback.Speech > 0)
            {
                speech = _feedback.Line;
            }

            if (_session.Mila.Body.IsDown && _feedback.Notice <= 0 && _use.IsMila == false &&
                _session.Player.Body.IsDown == false)
            {
                log = "Мила ранена. Подойдите и удерживайте F";
            }

            if (_use.IsMila && _use.Fraction > 0)
            {
                log = "Поднимаете Милу   ·   держите F";
            }

            bool isLow = _use.IsMila && (_session.MilaUse.IsCamping || _session.Mila.Body.IsDown ||
                _mila.IsCrouching && _mila.Poses.Pickup.IsVisible);
            _view.Notify(log, speech, _use.Prompt, _use.CanRequestSupply(), isLow);
        }

        private void ShowState()
        {
            Vitals body = _session.Player.Body;
            string heading = "";
            string label = "";
            if (body.IsDown)
            {
                int remaining = Mathf.Max(0, Mathf.CeilToInt(Expedition.BleedOutSeconds - body.DownSeconds));
                heading = $"ИСТЕКАЕШЬ КРОВЬЮ   ·   {remaining} с";
                if (_brain.ReviveTime > 0)
                {
                    heading = $"МИЛА РЯДОМ   ·   {remaining} с";
                }

                label = "Жди помощи     ·     Enter   Сдаться";
                if (_session.Arms.CanDefend())
                {
                    label = "ЛКМ   Огонь    ·    R   Перезарядка    ·    Enter   Сдаться";
                    if (_session.Arms.Current.Loaded == 0 && _session.Player.Pack.Count(Item.PistolRounds) == 0)
                    {
                        label = "Патроны закончились     ·     Enter   Сдаться";
                    }
                }
            }

            _view.Expose(_feedback.Shock, _feedback.Resting, body.IsDown, heading, label, _brain.GetRescueProgress());
        }

        private string GetSymptoms(Vitals body)
        {
            string status = "";

            if (body.Stun > 0)
            {
                status += "ОГЛУШЕНИЕ   ";
            }

            if (body.Poison > 0)
            {
                status += "ЯД   ";
            }

            if (body.Bleeding > 0)
            {
                status += "КРОВОТЕЧЕНИЕ   ";
            }

            if (body.GuardSeconds > 0)
            {
                status += "ПОВЯЗКА " + Mathf.CeilToInt(body.GuardSeconds) + " с   ";
            }

            if (body.Rest < 18)
            {
                status += "НЕДОСЫП   ";
            }

            if (body.IsExhausted)
            {
                status += "ПЕРЕДЫШКА";
            }

            return status;
        }
    }
}
