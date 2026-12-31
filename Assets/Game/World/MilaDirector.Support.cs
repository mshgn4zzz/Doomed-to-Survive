using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaDirector
    {
        private bool TryPerformCare(float dt)
        {
            ItemUse use = _session.MilaUse;
            ItemUse player = _session.PlayerUse;

            if (player.IsActive && player.IsHelping && _session.Mila.Body.IsDown == false)
            {
                _orders.StepIntoReach(player.Phase);
                _mila.ShowUse(player, true, _audio.Speech.GetOpening());
                _update = 0;
                return true;
            }

            if (use.IsActive == false)
            {
                return false;
            }

            if (_session.Player.Body.IsDown || _session.Mila.Body.IsDown ||
                use.IsAutomatic && _session.Activity != Plan.Recover && _session.Activity != Plan.GiveAid &&
                _session.Activity != Plan.Rest && use.IsApplied == false)
            {
                _supplies.Interrupt(use);
                return false;
            }

            if (use.IsHelping)
            {
                _orders.StepIntoReach(use.Phase);
            }
            else
            {
                _mila.Actor.Stop();
            }

            _supplies.Advance(true, dt);
            _action = 0;
            _aid = 0;

            if (use.IsActive)
            {
                _mila.ShowUse(use, false, _audio.Speech.GetOpening());
                return true;
            }

            if (use.IsAutomatic && use.Phase < 1 && _session.Activity == Plan.Recover)
            {
                _nextCare = .47f;
                _update = 0;
                _mila.Show("Alarm", _motor.Position);
                return true;
            }

            if (use.IsApplied && use.Phase >= 1 && (use.IsReceived || _mila.Poses.Motion == MilaMotion.Treat ||
                _mila.Poses.Motion == MilaMotion.Meal))
            {
                _parting = PartingLook + TurnTime;
            }

            _update = 0;
            return false;
        }

        private void Recover()
        {
            _mila.Actor.Stop();

            if (_session.Mila.TryChooseCare(out Item item))
            {
                if (_supplies.Start(item, true, UseIntent.Recover) == TransferResult.Done)
                {
                    _mila.ShowUse(_session.MilaUse);
                }
            }
            else if (_nextCraft <= 0 && _session.TryImprovise(_enemies.IsSafe()))
            {
                _session.PartnerArms.CancelReload();
                _mila.Improvise(_session.Craft, 0);
                _audio.At("cloth1", _mila.Position, .35f);
                if (_session.Craft.Plan.Result == Item.Filter)
                {
                    _feedback.Say("Из крана не пей. Я сейчас фильтр соберу.", 2.49f, VoiceTone.Quiet);
                }
                else if (_session.Craft.Plan.Result == Item.Bandage)
                {
                    _feedback.Say("Я на бинты тряпку порву. Не жди меня.", 2.55f, VoiceTone.Quiet);
                }
            }

            _action = 0;
            _update = 0;
        }

        private bool AdvanceCraft(float dt)
        {
            FieldCraft craft = _session.Craft;
            float previous = craft.Phase;
            bool isSafe = _enemies.IsSafe() && _session.Player.Body.IsDown == false;
            UseStep result = craft.Advance(dt, isSafe);
            _action = 0;
            _update = 0;
            if (result == UseStep.Applied)
            {
                _audio.At("cloth2", _mila.Position, .49f);
            }

            if (result == UseStep.Interrupted)
            {
                _nextCraft = CraftDelay;
                _nextCare = .47f;
            }

            if (craft.IsActive == false)
            {
                return false;
            }

            if (previous < .351f && craft.Phase >= .351f)
            {
                string sound = "cloth1";
                if (craft.Plan.Result == Item.Water)
                {
                    sound = "impactGlass_light_000";
                }

                _audio.At(sound, _mila.Position, .36f);
            }

            _mila.Actor.Stop();
            _mila.Improvise(craft, _audio.Speech.GetOpening());
            return true;
        }

        private void Rest()
        {
            if (_session.Mila.Pack.Count(Item.Bedroll) > 0 && _enemies.IsSafe())
            {
                _mila.Actor.Stop();
                if (_supplies.Start(Item.Bedroll, true, UseIntent.Recover) == TransferResult.Done)
                {
                    _mila.ShowUse(_session.MilaUse);
                    _feedback.Say("Я на минуту глаза закрою. Если что, толкни меня.", 2.67f, VoiceTone.Quiet);
                }

                _action = 0;
                _update = 0;
                return;
            }

            if (IsNear(_stock.RestPoint, 1.08f) == false)
            {
                Travel(_stock.RestPoint, 2.87f, .52f);
                _action = 0;
                return;
            }

            _mila.Actor.Stop();
            _mila.Show("Sleep", _motor.Position);

            if (_action >= 5.5f)
            {
                _session.Mila.Body.Sleep();
                _feedback.Say("Мы ведь правда выберемся отсюда?");
                _update = 0;
            }
        }

        private void Rescue(float dt)
        {
            if (IsNear(_motor.Position, 1.342f) == false || _orders.IsTogether() == false)
            {
                _aid = 0;
                float distance = Vector3.Distance(_motor.Position, _mila.Position);
                float pace = Mathf.Clamp((distance - 1.185f) * 5.61f, .78f, 5.87f);
                Travel(_motor.Position, pace, 1.122f);
                return;
            }

            _mila.Actor.Stop();
            _aid += dt;
            _mila.Lift(true, GetRescueProgress(), _audio.Speech.GetOpening());

            if (_aid >= .642f && _aid - dt < .642f)
            {
                _audio.At("cloth2", _mila.GetChest(), .56f);
            }

            if (_aid >= RescueDuration && _session.TryRescue(_session.Player))
            {
                _mila.Show("Idle", _motor.Position);
                _feedback.Say("Вот так. Дыши… Не пугай меня больше.", 3.2f, VoiceTone.Quiet);
                _audio.Play("cloth1", .78f);
                _update = 0;
                _aid = 0;
            }
        }

        private void Help()
        {
            if (IsNear(_motor.Position, 1.74f) == false || _orders.IsTogether() == false)
            {
                Travel(_motor.Position, 4.86f, 1.09f);
                _action = 0;
                return;
            }

            _mila.Actor.Stop();
            if (_session.Activity == Plan.GiveAid)
            {
                if (_session.TryChooseTreatment(out Item remedy) &&
                    _supplies.Start(remedy, true, UseIntent.Tend) == TransferResult.Done)
                {
                    _mila.ShowUse(_session.MilaUse);
                }

                _action = 0;
                _update = 0;
                return;
            }

            _action = 0;
            _update = 0;
            if (_supplies.Request(_session.Activity == Plan.Resupply) == TransferResult.Done)
            {
                _mila.Share(_session.Gift);
            }
            else
            {
                _mila.Show("Ready", _motor.Position);
            }
        }

        private bool TryResumeRoute(float dt)
        {
            const float DegreesPerSecond = 452;
            Vector3 destination;

            switch (_session.Activity)
            {
                case Plan.Guard:
                case Plan.MoveTo:
                    destination = _orders.Post;
                    break;

                case Plan.Explore when _linger <= 0:
                    destination = _waypoint;
                    break;

                case Plan.Collect when _target != null:
                    destination = _target.Position;
                    break;

                default:
                    _parting = 0;
                    return false;
            }

            if (_enemy != null || _enemies.IsSafe() == false)
            {
                _parting = 0;
                return false;
            }

            Vector3 facing = Vector3.ProjectOnPlane(_motor.Position - _mila.Position, Vector3.up);
            if (IsNear(destination, .72f))
            {
                if (_session.Activity == Plan.Guard && _orders.IsTogether())
                {
                    _mila.FaceRoute(facing);
                    return true;
                }

                _parting = 0;
                return false;
            }

            if (_parting < TurnTime)
            {
                facing = _mila.Actor.Ink.Heading;
            }

            float turn = Mathf.Clamp(TurnTime - _parting, 0, dt) * DegreesPerSecond;
            Vector3 goal = Vector3.ProjectOnPlane(destination - _mila.Position, Vector3.up);
            float angle = Vector3.SignedAngle(facing, goal, Vector3.up);
            if (Mathf.Abs(angle) <= turn)
            {
                _parting = 0;
                return false;
            }

            _mila.FaceRoute(Quaternion.AngleAxis(Mathf.Clamp(angle, -turn, turn), Vector3.up) * facing);
            return true;
        }

        private void Follow()
        {
            float distance = Vector3.Distance(_motor.Position, _mila.Position);
            bool isClose = distance < 2.23f && _orders.IsTogether();

            if (isClose)
            {
                _mila.Actor.Stop();
                _mila.Show("Smile", _motor.Position, _motor.IsDucked);
                return;
            }

            float speed = Mathf.Clamp(2.64f + (distance - 2) * 1.08f, 2.54f, 7.3f);

            if (_motor.IsRunning || distance > 5)
            {
                speed = 7.28f;
            }

            if (_motor.IsDucked)
            {
                speed = 2.53f;
            }

            Travel(_motor.Position, speed, 1.63f);
        }

        private void KeepPost()
        {
            if (IsNear(_orders.Post, .72f) == false)
            {
                Travel(_orders.Post, 4.6f, .31f);
                return;
            }

            _orders.Arrive();
            _mila.Actor.Stop();
            _mila.Show("Ready", _motor.Position);
        }

        private void Explore()
        {
            if (_linger > 0)
            {
                _mila.Actor.Stop();
                _mila.Show("Idle", _motor.Position);
                return;
            }

            EncounterArea area = _rig.FindArea(_mila.Position);
            bool isOutside = area != null && area.Contains(_waypoint) == false;

            if (isOutside || IsNear(_waypoint, .7f) || _mila.Actor.IsStuck || _action > 9.51f)
            {
                _waypoint = NextStop(area);
                _linger = 1.69f;
                _action = 0;
                _mila.Actor.Stop();
                _mila.Show("Smile", _motor.Position);
                return;
            }

            Travel(_waypoint, 1.96f, .41f);
        }

        private Vector3 NextStop(EncounterArea area)
        {
            if (area != null)
            {
                for (int i = 0; i < area.Points.Count; i++)
                {
                    Transform stop = area.Points[_index++ % area.Points.Count];

                    if (stop != null && area.Contains(stop.position) && IsNear(stop.position, 1.57f) == false &&
                        Mathf.Abs(_mila.Position.y - stop.position.y) <= 1.61f &&
                        _floor.TryMeasure(_mila.Position, stop.position, out float length) && length <= 11.6f)
                    {
                        return stop.position;
                    }
                }

                return _mila.Position;
            }

            return _wander[_index++ % _wander.Length];
        }

        private void Collect()
        {
            if (_target == null || _target.IsShowing == false)
            {
                _update = 0;
                return;
            }

            if (_mila.Actor.IsStuck || _action > 11.4f)
            {
                _target = null;
                _update = 0;
                _waitToLoot = 5.12f;
                return;
            }

            float speed = 2.27f;
            if (_session.Activity == Plan.FetchRounds)
            {
                speed = 5.94f;
            }

            Vector3 at = _target.Position;
            if (TryGrasp(_target, _pickup, speed) && _target.TryTake(_session.Mila))
            {
                FinishGrasp(_target);
                string item = _names.GetName(_target.Item).ToLowerInvariant();
                _feedback.Tell("Мила взяла   ·   " + item + "   ×" + _target.Amount, 2.46f);
                _audio.At("cloth2", at, .46f, .97f);
                _target = null;
                _sweep = 1.71f;
                _waitToLoot = 4.23f;
                _linger = 1.96f;
                _update = 0;
            }
        }

        private bool IsCacheSafe(Vector3 point, Threat danger)
        {
            const float Radius = 4;
            Vector3 from = _mila.Position;
            Vector3 direction = point - from;
            float fraction = Vector3.Dot(danger.Position - from, direction) / Mathf.Max(.01f, direction.sqrMagnitude);
            Vector3 nearest = from + direction * Mathf.Clamp01(fraction);

            return (nearest - danger.Position).sqrMagnitude >= Radius * Radius;
        }

        private SupplyPoint FindSupply(Threat danger = null)
        {
            SupplyPoint goal = null;
            Vector3 here = _mila.Position;
            float best = 12.7f;

            if (danger != null)
            {
                best = 9.75f;
            }

            foreach (SupplyPoint stock in _stock.Points)
            {
                if (stock.IsShared == false || stock.IsShowing == false)
                {
                    continue;
                }

                float cost = 1;

                if (danger == null)
                {
                    cost = _session.GetSupplyWeight(stock.Item);
                }
                else if (_session.PartnerArms.GetReserveSize(stock.Item) == 0 ||
                    IsCacheSafe(stock.Position, danger) == false)
                {
                    continue;
                }
                else if (_session.PartnerArms.Current.Ammo == stock.Item)
                {
                    cost = .84f;
                }

                float direct = Vector3.Distance(stock.Position, here);

                if ((direct - 1.6f) * cost >= best ||
                    _floor.TryApproach(here, here, stock.Position, out Vector3 pickup) == false ||
                    _floor.TryMeasure(here, pickup, out float length) == false)
                {
                    continue;
                }

                float rank = (length + .96f) * cost;

                if (rank < best)
                {
                    goal = stock;
                    _pickup = pickup;
                    best = rank;
                }
            }

            return goal;
        }
    }
}
