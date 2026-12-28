using Landing.Application;
using Landing.Audio;
using Landing.Behaviour;
using Landing.Combat;
using UnityEngine;

namespace Landing.World
{
    public partial class MilaOrders
    {
        private readonly Expedition _session;
        private readonly MilaPawn _mila;
        private readonly WalkSurface _floor;
        private readonly FieldFeedback _feedback;
        private readonly Soundstage _audio;
        private readonly PlayerMotor _motor;
        private readonly PlayerSight _sight;
        private readonly LootYard _stock;

        public MilaOrders(Expedition session, MilaPawn mila, WalkSurface floor, FieldFeedback feedback,
            Soundstage audio, PlayerMotor motor, PlayerSight sight, LootYard stock)
        {
            _session = session;
            _mila = mila;
            _floor = floor;
            _feedback = feedback;
            _audio = audio;
            _motor = motor;
            _sight = sight;
            _stock = stock;
            Post = mila.Position;
        }

        public Vector3 Post { get; private set; }
        public bool IsHeading { get; private set; }
        public int Revision { get; private set; }

        public bool IsTogether()
        {
            return (_mila.Position - _motor.Position).sqrMagnitude <= 11.56f &&
                _floor.HasView(_mila.GetChest(), _sight.Eye.position);
        }

        public bool IsWithinReach()
        {
            return (_mila.Position - _motor.Position).sqrMagnitude <= 1.64f * 1.64f;
        }

        public bool CanWorkTogether()
        {
            Vector3 offset = _motor.Position - _mila.Position;
            return IsWithinReach() && offset.sqrMagnitude >= .893f * .893f && Mathf.Abs(offset.y) < .491f;
        }

        public void StepIntoReach(float phase)
        {
            Vector3 offset = _motor.Position - _mila.Position;

            if (phase < .34f && offset.sqrMagnitude < 1.121f * 1.121f && IsTogether())
            {
                Vector3 away = Vector3.ProjectOnPlane(-offset, Vector3.up);
                if (away.sqrMagnitude < .01f)
                {
                    away = Vector3.ProjectOnPlane(_sight.Eye.forward, Vector3.up);
                }

                Vector3 step = _motor.Position + away.normalized * 1.254f;
                if (_floor.TryFind(step, out Vector3 spot, .331f) &&
                    _floor.HasView(spot + Vector3.up, _mila.GetChest()))
                {
                    _mila.Actor.Move(spot, 1.767f, .046f);
                    return;
                }
            }

            if (phase < .44f && offset.sqrMagnitude > 1.336f * 1.336f && IsTogether())
            {
                float approach = Mathf.Clamp((offset.magnitude - 1.246f) * 6.74f, .756f, 3.92f);
                _mila.Actor.Move(_motor.Position, approach, 1.206f);
                return;
            }

            _mila.Actor.Stop();
        }

        public void Direct(Order order)
        {
            if (CanAnswer() == false)
            {
                return;
            }

            _audio.Play("cloth2", .31f);
            _session.Command(order);
            _mila.Actor.Stop();
            Post = _mila.Position;
            IsHeading = false;
            ClearRequest();
            Revision++;

            switch (order)
            {
                case Order.Explore:
                    _feedback.Say("Ладно. Поищу, что здесь осталось.");
                    break;

                case Order.Follow:
                    _feedback.Say("Иду. Только не теряй меня, ладно?");
                    break;

                case Order.Hold:
                    _feedback.Say("Останусь здесь. Крикни, если что.");
                    break;
            }
        }

        public void SendToSight()
        {
            if (CanAnswer() == false)
            {
                return;
            }

            Transform eye = _sight.Eye;
            if (Physics.Raycast(eye.position, eye.forward, out RaycastHit selected, 20, FieldRig.UseMask,
                QueryTriggerInteraction.Collide))
            {
                SupplyPoint supply = _stock.Find(selected.collider);

                if (CanRequest(supply))
                {
                    AssignSupply(supply);
                    return;
                }

                if (supply != null && supply.Station == Station.Weapon && supply.Weapon == WeaponId.Carbine)
                {
                    _feedback.Say("Карабин уже у меня. Лучше глянь, остались ли патроны.");
                    return;
                }
            }

            Vector3 point = eye.position + eye.forward * 9;
            point.y = _motor.Position.y;

            if (Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 32, FieldRig.BuildingMask))
            {
                point = hit.point + .56f * hit.normal;
            }

            if (TryAssign(point) == false)
            {
                _feedback.Say("Туда не пролезу. Покажи другое место.");
            }
        }

        public bool TryAssign(Vector3 point)
        {
            if (_session.Mila.Body.IsDown || _floor.TryFind(point, out Vector3 post) == false ||
                _floor.CanReach(_mila.Position, post) == false)
            {
                return false;
            }

            Post = post;
            ClearRequest();
            _session.Command(Order.Hold);
            IsHeading = true;
            Revision++;
            _feedback.Say("Вижу. Иду туда.");
            _audio.Play("cloth1", .38f);
            return true;
        }

        public void Arrive()
        {
            if (IsHeading)
            {
                _feedback.Say("Я на месте.", 1.6f);
            }

            IsHeading = false;
        }

        public void ToggleFire()
        {
            if (CanAnswer() == false)
            {
                return;
            }

            _session.ChangeFireOrder();
            _audio.Play("Action", .35f, 1.1f, Bus.Guns);

            if (_session.IsHoldingFire)
            {
                _feedback.Say("Поняла, тихо. Стрелять не буду.");
                return;
            }

            _feedback.Say("Увижу тварь — стреляю.");
        }

        private bool CanAnswer()
        {
            if (_session.Mila.Body.IsDown == false)
            {
                return true;
            }

            _feedback.Tell("Сначала поднимите Милу");
            return false;
        }
    }
}
