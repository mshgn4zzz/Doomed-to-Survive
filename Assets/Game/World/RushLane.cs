using System;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    public class RushLane : IDisposable
    {
        private const float BodyHeight = 1.19f;
        private readonly Walker _actor;
        private readonly AttackInk _ink;
        private readonly Vector3 _from;
        private bool _isPastPlayer;
        private bool _isPastPartner;
        private float _travel;
        private float _previous;

        public RushLane(ArtLibrary art, Walker actor, Vector3 target)
        {
            _actor = actor;
            _from = actor.Position;
            Direction = Vector3.ProjectOnPlane(target - _from, Vector3.up).normalized;

            if (Direction.sqrMagnitude < .01f)
            {
                Direction = Vector3.forward;
            }

            Length = actor.GetClearance(Direction, Predator.RamReach);
            IsBlocked = Length < Predator.RamReach - .05f;
            Vector3 side = Vector3.Cross(Vector3.up, Direction) * Predator.RamRadius;
            Vector3 end = Direction * Length;
            _ink = new AttackInk(art.Signal, "Charge path", _from + Vector3.up * .023f);
            _ink.SetLane(side, end);
            _ink.Show(0, false);
        }

        public Vector3 Direction { get; }
        public float Length { get; }
        public bool IsBlocked { get; }
        public bool IsComplete { get; private set; }

        public void Warn(float remaining)
        {
            _ink.Show(1 - remaining / Predator.RamPreparation, false);
        }

        public bool IsInPath(Vector3 feet)
        {
            Vector3 offset = feet - _from;
            float along = Vector3.Dot(Direction, offset);
            float side = Vector3.Cross(Direction, offset).y;
            return Mathf.Abs(offset.y) < BodyHeight && along >= _travel && along <= Length + .48f &&
                Mathf.Abs(side) < Predator.RamRadius;
        }

        public void Advance(float dt)
        {
            _previous = _travel;
            _travel = Mathf.Min(Length, _travel + Predator.RamSpeed * dt);
            _actor.Charge(Direction * (_travel - _previous));
            _ink.Show(1 + _travel / Predator.RamReach, false);
            IsComplete = _travel >= Length;
        }

        public bool TryPass(bool isPartner, Vector3 feet)
        {
            if (isPartner && _isPastPartner || isPartner == false && _isPastPlayer)
            {
                return false;
            }

            if (Mathf.Abs(feet.y - _actor.Position.y) >= BodyHeight)
            {
                return false;
            }

            Vector3 offset = Vector3.ProjectOnPlane(feet - _from, Vector3.up);
            float along = Mathf.Clamp(Vector3.Dot(Direction, offset), _previous, _travel);
            Vector3 nearest = _from + Direction * along;

            if ((offset - Direction * along).sqrMagnitude > Predator.RamRadius * Predator.RamRadius)
            {
                return false;
            }

            if (Physics.Linecast(nearest + Vector3.up, feet + Vector3.up, FieldRig.BuildingMask,
                QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (isPartner)
            {
                _isPastPartner = true;
            }
            else
            {
                _isPastPlayer = true;
            }

            return true;
        }

        public void Dispose()
        {
            _ink.Dispose();
        }
    }
}
