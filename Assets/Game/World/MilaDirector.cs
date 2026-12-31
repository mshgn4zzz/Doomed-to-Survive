using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private const float RescueDuration = 2.5f;
        private const float SwitchTime = .594f;
        private const float CraftDelay = 2.71f;
        private const float PartingLook = .29f;
        private const float TurnTime = .45f;
        private readonly FieldRig _rig;
        private readonly Conversation _conversation;
        private readonly InteractionClock _interaction;
        private readonly Expedition _session;
        private readonly CompanionMind _mind;
        private readonly WalkSurface _floor;
        private readonly MilaPawn _mila;
        private readonly MilaOrders _orders;
        private readonly PlayerMotor _motor;
        private readonly Encounter _enemies;
        private readonly LootYard _stock;
        private readonly Soundstage _audio;
        private readonly ImpactPool _effects;
        private readonly FieldFeedback _feedback;
        private readonly FieldNames _names;
        private readonly SupplyActions _supplies;
        private readonly Vector3[] _wander =
        {
            new Vector3(-3.16f, 0, -6.31f),
            new Vector3(3.21f, 0, -7.94f),
            new Vector3(-7.71f, 0, -5.35f),
            new Vector3(3.79f, 0, -.54f),
            new Vector3(-2.01f, 0, 3.13f),
            new Vector3(6.91f, 0, -2.91f),
            new Vector3(1.43f, 0, -10.52f)
        };
        private Threat _enemy;
        private SupplyPoint _target;
        private Vector3 _pickup;
        private Vector3 _waypoint;
        private Vector3 _cover;
        private float _parting;
        private float _update;
        private float _linger = 5.3f;
        private float _action;
        private float _nextShot;
        private float _switchTime;
        private float _aim;
        private float _dash;
        private float _aid;
        private float _support;
        private float _sweep;
        private float _holdCover;
        private float _changeCover;
        private float _waitToLoot;
        private float _nextCraft;
        private float _nextCare;
        private float _stepTime;
        private Vector3 _firingLane;
        private int _stepSign = 1;
        private int _revision;
        private int _index;
        private int _shots;
        private int _burst;
        private bool _isReserved;

        public MilaDirector(Expedition session, CompanionMind mind, WalkSurface floor, MilaPawn mila,
            Conversation conversation, InteractionClock interaction, MilaOrders orders, PlayerMotor motor,
            Encounter enemies, LootYard stock,
            Soundstage audio, ImpactPool effects, FieldFeedback feedback, FieldNames names, SupplyActions supplies,
            FieldRig rig)
        {
            _rig = rig;
            _session = session;
            _conversation = conversation;
            _interaction = interaction;
            _mind = mind;
            _floor = floor;
            _mila = mila;
            _orders = orders;
            _motor = motor;
            _enemies = enemies;
            _stock = stock;
            _audio = audio;
            _effects = effects;
            _feedback = feedback;
            _names = names;
            _supplies = supplies;
            _waypoint = mila.Position;
        }

        public float ReviveTime => _aid;
        public bool IsChangingWeapon => _switchTime > 0;
        public float ChangeProgress => 1 - _switchTime / SwitchTime;
        public Threat Target => _enemy;

        public void Advance(float dt)
        {
            _mila.Advance(dt);
            if (_parting > 0)
            {
                _parting -= dt;
                if (_revision != _orders.Revision || _conversation.IsActive || _session.MilaUse.IsActive ||
                    _session.IsOccupiedTogether() || _session.Mila.Body.Stun > 0)
                {
                    _parting = 0;
                }
            }

            if (_switchTime > 0 && (_session.Mila.Body.IsDown || _session.Mila.Body.Stun > 0 ||
                _session.Player.Body.IsDown || _enemies.IsSafe() || _session.IsHoldingFire))
            {
                _switchTime = 0;
            }

            if (_session.MilaUse.IsActive || _session.IsOccupiedTogether() ||
                _session.PlayerUse.IsActive && _session.PlayerUse.IsHelping)
            {
                _session.PartnerArms.CancelReload();
            }

            if (TryStow(dt))
            {
                return;
            }

            if (_conversation.IsActive && _enemies.IsSafe() && _session.Mila.Body.IsDown == false &&
                _session.Player.Body.IsDown == false)
            {
                _session.PartnerArms.CancelReload();
                _mila.Actor.Stop();
                _update = 0;
                _action = 0;
                return;
            }

            if (_mila.Actor.Velocity.sqrMagnitude > 23.04f)
            {
                _session.Mila.Body.TrySprint(dt);
            }

            _update -= dt;
            _dash -= dt;
            _nextShot -= dt;
            _aim += dt;
            _linger -= dt;
            _sweep -= dt;
            _changeCover -= dt;
            _holdCover -= dt;
            _waitToLoot -= dt;
            _nextCraft -= dt;
            _nextCare -= dt;
            _stepTime -= dt;

            if (_enemy != null && (_enemy.Actor.IsRemoved || _enemy.Mind.IsDead))
            {
                _enemy = null;
                _holdCover = 0;
                _update = 0;
            }

            if (_orders.Revision != _revision)
            {
                _session.PartnerArms.CancelReload();
                if (_session.MilaUse.IsActive && _session.MilaUse.Phase > 0)
                {
                    _supplies.Interrupt(_session.MilaUse);
                }

                _session.Gift.Cancel();
                _session.Cooking.Cancel();
                if (_session.Craft.IsActive)
                {
                    _session.Craft.Cancel();
                    _nextCraft = CraftDelay;
                }

                _revision = _orders.Revision;
                _dodge = 0;
                _passing = null;
                ReleaseGrip();
                _action = 0;
                _linger = 0;
                _holdCover = 0;
                _update = 0;
            }

            if (_session.Craft.IsActive && AdvanceCraft(dt))
            {
                return;
            }

            if (_session.Cooking.IsActive)
            {
                _orders.StepIntoReach(_session.Cooking.Phase);
                _action = 0;
                _update = 0;
                if (_supplies.AdvanceMeal(dt))
                {
                    return;
                }
            }

            if (_session.Gift.IsActive)
            {
                _orders.StepIntoReach(_session.Gift.Phase);
                _action = 0;
                _update = 0;

                if (_supplies.AdvanceHandover(dt))
                {
                    return;
                }

                Handover gift = _session.Gift;
                if (gift.IsInventory && gift.IsAccepted && gift.Progress >= 1 && gift.IsForCamp == false)
                {
                    _parting = PartingLook + TurnTime;
                    _nextCare = Mathf.Max(_nextCare, _parting);
                    _nextCraft = Mathf.Max(_nextCraft, _parting);
                }
            }

            if (AdvancePush(dt))
            {
                return;
            }

            if (_session.Mila.Body.Stun > 0 && _session.Mila.Body.IsDown == false && _mila.IsJumping == false)
            {
                _session.PartnerArms.CancelReload();
                if (_session.MilaUse.IsActive)
                {
                    _supplies.Interrupt(_session.MilaUse);
                }

                _mila.Actor.Stop();
                _mila.Show("Alarm", _motor.Position);
                _update = 0;
                _action = 0;
                _aid = 0;
                _dodge = 0;
                return;
            }

            if (_update <= 0 || _session.Mila.Body.IsDown || _session.Player.Body.IsDown)
            {
                Choose();
                _update = .143f;
            }

            if (TryAvoidAttack(dt))
            {
                if (_session.PartnerArms.IsReloading)
                {
                    _session.PartnerArms.CancelReload();
                    _action = 0;
                    _update = 0;
                }

                if (_session.MilaUse.IsActive)
                {
                    _supplies.Interrupt(_session.MilaUse);
                }

                return;
            }

            if (TryPerformCare(dt))
            {
                return;
            }

            if (_parting > 0 && TryResumeRoute(dt))
            {
                return;
            }

            if (_action <= 0)
            {
                _session.PartnerArms.CancelReload();
            }

            _action += dt;

            if (_session.Activity != Plan.Engage)
            {
                _stepTime = 0;
            }

            if (_session.Activity != Plan.Revive)
            {
                _aid = 0;
            }

            if (_session.Activity != Plan.Down)
            {
                _support = 0;
            }

            switch (_session.Activity)
            {
                case Plan.Down:
                    _mila.Actor.Stop();

                    if (_interaction.IsHolding(_mila) && _interaction.Fraction >= .26f && _orders.IsTogether())
                    {
                        _support = Mathf.InverseLerp(.26f, 1, _interaction.Fraction);
                        _mila.Lift(false, _support, _audio.Speech.GetOpening());
                    }
                    else if (_support > .257f)
                    {
                        _support = Mathf.Max(.245f, _support - .889f * dt);
                        _mila.LoseBalance(_support, _audio.Speech.GetOpening());
                    }
                    else
                    {
                        _support = 0;
                        _mila.Show("Down", _motor.Position);
                    }

                    break;

                case Plan.Revive:
                    Rescue(dt);
                    break;

                case Plan.GiveAid:
                case Plan.Resupply:
                case Plan.ShareProvisions:
                    Help();
                    break;

                case Plan.SeekCover:
                case Plan.Engage:
                case Plan.Withdraw:
                case Plan.Reload:
                    Fight(dt);
                    break;

                case Plan.Regroup:
                    _mila.Actor.Stop();

                    if (_session.History.Pause > 2.02f)
                    {
                        if (_session.History.Latest == SharedMoment.SavedMila)
                        {
                            _mila.Show("GetBalance", _motor.Position);
                        }
                        else
                        {
                            _mila.Show("Idle", _motor.Position);
                        }

                        _mila.Actor.Ink.React(Mood.Worried, _audio.Speech.GetOpening(), _action);
                    }
                    else
                    {
                        _mila.Show("Smile", _motor.Position);
                    }

                    break;

                case Plan.Recover:
                    Recover();
                    break;

                case Plan.Guard:
                case Plan.MoveTo:
                    KeepPost();
                    break;

                case Plan.Follow:
                    Follow();
                    break;

                case Plan.Retrieve:
                    Retrieve();
                    break;

                case Plan.Collect:
                case Plan.FetchRounds:
                    Collect();
                    break;

                case Plan.Rest:
                    Rest();
                    break;

                default:
                    Explore();
                    break;
            }
        }

        public float GetRescueProgress()
        {
            return Mathf.Clamp01(_aid / RescueDuration);
        }

        public void StopRescue()
        {
            _aid = 0;
            _update = 0;
            if (_mila.Poses.Motion == MilaMotion.Rescue)
            {
                _mila.Poses.Reset();
            }
        }

        public void Reset()
        {
            _parting = 0;
            _support = 0;
            _switchTime = 0;
            _dodge = 0;
            _linger = 5.3f;
            _nextShot = 0;
            _session.PartnerArms.CancelReload();
            _shots = 0;
            _burst = 0;
            _orders.ClearRequest();
            _nextCraft = 0;
            _nextCare = 0;
            _action = 0;
            _dash = 0;
            _pressing = null;
            _passing = null;
            _pushTime = 0;
            _stepTime = 0;
            _waitToLoot = 0;
            _sweep = 0;
            ReleaseGrip();
            _mila.Reset();
            _update = 0;
            _changeCover = 0;
            _holdCover = 0;
            _aim = 0;
            _aid = 0;
            _enemy = null;
            _target = null;
            _waypoint = _mila.Position;
            _revision = _orders.Revision;
        }

        private void Choose()
        {
            Survivor mila = _session.Mila;
            Vitals body = mila.Body;
            Vitals player = _session.Player.Body;
            _enemy = SelectEnemy();

            bool isFighting = _enemy != null && body.IsDown == false && player.IsDown == false && _switchTime <= 0;
            if (_enemy == null)
            {
                _switchTime = 0;
            }

            if (isFighting && _session.IsHoldingFire == false && _session.PartnerArms.IsReloading == false)
            {
                float distance = Vector3.Distance(_mila.Position, _enemy.Position);

                if (_session.PartnerArms.TrySwitch(mila.Pack, distance))
                {
                    _switchTime = SwitchTime;
                    _nextShot = SwitchTime;
                    _burst = 0;
                    _action = 0;
                    _audio.At("beltHandle1", _mila.Position, .46f);
                }
            }

            bool isEmpty = _session.Ammunition == 0 && _session.IsHoldingFire == false;
            bool isReserveAvailable = mila.Pack.Count(_session.PartnerArms.Current.Ammo) > 0;
            bool isSeekingAmmo = isEmpty && isReserveAvailable == false && _enemy != null &&
                _session.Order != Order.Hold && _waitToLoot <= 0;

            if (isSeekingAmmo && _sweep <= 0)
            {
                _target = FindSupply(_enemy);
                _sweep = .46f;
            }
            else if (_enemy == null && _sweep <= 0 && _session.Order == Order.Explore && _linger <= 0)
            {
                _target = FindSupply();
                _sweep = .85f;
            }

            if (_target != null && _target.IsShowing == false)
            {
                _target = null;
            }

            float range = float.MaxValue;
            bool isUnderFire = false;
            bool isCover = _holdCover > 0;

            if (_enemy != null)
            {
                range = Vector3.Distance(_mila.Position, _enemy.Position);
                isUnderFire = _mila.HurtTime > 0 || _enemy.Mind.IsCalling() ||
                    _enemy.Mind.State == Tactic.Rush;

                if (_session.Order != Order.Hold && isUnderFire && _changeCover <= 0 && range > 3.9f)
                {
                    _changeCover = 4;
                    isCover = TryChooseCover(out _cover);

                    if (isCover)
                    {
                        _holdCover = 1.46f;
                    }
                }
            }

            bool isReadyToShare = _supplies.CanAccept();
            var situation = new Situation
            {
                IsDown = body.IsDown,
                IsPartnerDown = player.IsDown,
                IsThreatVisible = _enemy != null || _holdCover > 0 && _enemies.Alive > 0,
                IsHoldingFire = _session.IsHoldingFire,
                IsPartnerCrouched = _motor.IsDucked,
                IsUnderFire = isUnderFire || isCover,
                IsCoverAvailable = isCover,
                IsOutOfRounds = isEmpty,
                IsReloading = _session.PartnerArms.IsReloading,
                IsMagazineLow = _enemies.IsSafe() && _session.Ammunition * 4 <= _session.PartnerArms.Current.Capacity,
                IsReserveAvailable = isReserveAvailable,
                IsCacheSafe = isSeekingAmmo && _target != null &&
                    _session.PartnerArms.GetReserveSize(_target.Item) > 0 && IsCacheSafe(_target.Position, _enemy),
                IsSelfCareNeeded = _nextCare <= 0 && mila.TryChooseCare(out _) ||
                    _nextCraft <= 0 && _enemies.IsSafe() && _session.CanImprovise(),
                IsReuniting = _session.History.Pause > 0 && _orders.IsTogether(),
                IsPartnerHurt = player.Health < 51 || player.Bleeding > 0 || player.Poison > 0,
                IsPartnerLow = _session.IsShortOfAmmo(),
                IsAidAvailable = isReadyToShare && _session.TryChooseTreatment(out _),
                IsAmmoAvailable = isReadyToShare && _session.GetSpareRounds() > 0,
                IsProvisionAvailable = isReadyToShare && _session.TryChooseProvision(out _),
                IsPointAssigned = _orders.IsHeading,
                IsSupplyAssigned = _orders.IsAssigned,
                IsLootNear = _target != null && _linger <= 0 && _waitToLoot <= 0,
                IsBedNear = _enemies.IsSafe() && (mila.Pack.Count(Item.Bedroll) > 0 ||
                    Vector3.Distance(_mila.Position, _stock.RestPoint) < 14.72f),
                IsTired = body.Rest < 21,
                PartnerDistance = Vector3.Distance(_mila.Position, _motor.Position),
                EnemyDistance = range,
                Order = _session.Order
            };

            Plan plan = _mind.Choose(situation);

            if (plan != _session.Activity)
            {
                _session.PartnerArms.CancelReload();
                _action = 0;
                _isReserved = false;
                _session.SetActivity(plan);

                if (plan == Plan.Revive)
                {
                    _feedback.Say("Эй, смотри на меня. Я сейчас!", 3, VoiceTone.Call);
                }
                else if (plan == Plan.FetchRounds)
                {
                    _feedback.Say("Пусто! Прикрой, я за патронами.", 2.44f, VoiceTone.Alarm);
                }
                else if (plan == Plan.Down)
                {
                    _feedback.Say("Я не встану сама… Помоги!", 4, VoiceTone.Call);
                }
            }
        }

        private void Travel(Vector3 position, float speed, float halt)
        {
            float factor = _session.Mila.Body.GetMovementFactor();

            if (_session.Mila.Body.IsExhausted)
            {
                speed = Mathf.Min(speed, 4.12f);
            }

            _mila.Actor.Move(position, speed * factor, halt);
            bool isDucking = _motor.IsDucked && _session.Order == Order.Follow;
            if (isDucking == false && _enemy != null && _mila.Actor.IsMoving &&
                _session.Activity != Plan.Revive && _session.Activity != Plan.Follow)
            {
                Vector3 target = _mila.Position + _mila.Actor.Velocity.normalized * 6 + Vector3.up;
                _mila.Aim(target, false, .24f);
                return;
            }

            if (_mila.Actor.IsMoving == false && _mila.Poses.IsRaised == false && _enemy == null)
            {
                _mila.Show("Idle", position, isDucking);
                return;
            }

            _mila.Show("Ready", position, isDucking);
        }

        private bool IsNear(Vector3 at, float radius)
        {
            return (_mila.Position - at).sqrMagnitude <= radius * radius;
        }
    }
}
