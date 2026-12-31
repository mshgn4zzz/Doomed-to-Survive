using UnityEngine;
using UnityEngine.AI;

namespace Landing.World
{
    public class Walker
    {
        private readonly WalkSurface _floor;
        private readonly NavMeshAgent _agent;
        private readonly Transform _root;
        private readonly bool _isPartner;
        private Vector3 _goal;
        private Vector3 _impulse;
        private float _replan;
        private float _pushTime;
        private float _pace;
        private float _progress;
        private Vector3 _previous;

        public Walker(string name, int layer, Vector3 start, float height, float radius, WalkSurface surface,
            ArtLibrary art, string frame)
        {
            _floor = surface;
            _root = new GameObject(name).transform;
            _root.position = start;
            _root.gameObject.layer = layer;
            _agent = surface.Create(_root, radius, 3.8f);
            _agent.avoidancePriority = 51;

            _isPartner = layer == FieldRig.PartnerLayer;

            if (_isPartner)
            {
                _agent.avoidancePriority = 21;
            }

            Body = _root.gameObject.AddComponent<CapsuleCollider>();
            Body.isTrigger = true;
            Body.radius = radius;
            SetHeight(height);
            Ink = new PaperActor(art, _root, height, frame, _isPartner);
            _previous = _root.position;
        }

        public CapsuleCollider Body { get; }
        public PaperActor Ink { get; }
        public Vector3 Position => _root.position;
        public Vector3 Velocity => _agent.velocity;
        public float Phase => _pace;
        public bool IsMoving { get; private set; }
        public bool IsMoveRequested { get; private set; }
        public bool IsStuck { get; private set; }
        public bool IsRemoved { get; private set; }
        public Vector3 Destination => _goal;

        public void SetHeight(float height)
        {
            if (Mathf.Abs(Body.height - height) < .001f && Body.center.y > 0)
            {
                return;
            }

            Body.height = height;
            Body.center = Vector3.up * (height / 2);
        }

        public void Move(Vector3 position, float speed, float halt)
        {
            if (_agent.isOnNavMesh == false || _pushTime > 0)
            {
                return;
            }

            _agent.speed = speed;
            _agent.stoppingDistance = halt;

            if (_replan > 0 && (_goal - position).sqrMagnitude < .24f)
            {
                return;
            }

            if (_floor.TryFind(position, out Vector3 goal))
            {
                _goal = position;
                _agent.isStopped = false;
                IsMoveRequested = _agent.SetDestination(goal);
                _replan = .31f;
            }
        }

        public void Stop()
        {
            IsMoveRequested = false;
            IsMoving = false;

            if (_agent.isOnNavMesh && _agent.isStopped == false)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
                _replan = 0;
                _progress = 0;
            }
        }

        public void Push(Vector3 direction, float intensity)
        {
            Stop();
            _pushTime = .18f;
            direction.y = 0;
            _impulse += direction.normalized * intensity;
        }

        public float GetClearance(Vector3 direction, float maximum)
        {
            if (_agent.isOnNavMesh == false)
            {
                return 0;
            }

            float distance = maximum;
            Vector3 end = Position + direction * maximum;

            if (_agent.Raycast(end, out NavMeshHit edge))
            {
                distance = Mathf.Min(distance, Vector3.Distance(Position, edge.position));
            }

            Vector3 low = Position + Vector3.up * .57f;
            Vector3 high = Position + Vector3.up * 1.53f;

            if (Physics.CapsuleCast(low, high, Body.radius, direction, out RaycastHit hit, maximum,
                FieldRig.BuildingMask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Min(hit.distance, distance);
            }

            return Mathf.Max(0, distance - .012f);
        }

        public void Charge(Vector3 displacement)
        {
            if (_agent.isOnNavMesh)
            {
                Stop();
                _agent.Move(displacement);
            }
        }

        public void Warp(Vector3 position)
        {
            if (_floor.TryFind(position, out Vector3 start))
            {
                _agent.Warp(start);
                _previous = start;
                _impulse = Vector3.zero;
                Stop();
            }
        }

        public void Advance(float dt)
        {
            _pushTime -= dt;
            _replan -= dt;
            Ink.Tick(dt);

            if (_impulse.sqrMagnitude > .018f && _agent.isOnNavMesh)
            {
                _agent.Move(_impulse * dt);
                _impulse *= Mathf.Exp(-5.3f * dt);
            }

            float distance = (Position - _previous).magnitude;
            _previous = Position;
            _pace += distance;
            IsMoving = _agent.velocity.sqrMagnitude > .114f && _agent.isStopped == false;

            if (IsMoving == false && _agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance + .48f)
            {
                _progress += dt;
            }
            else
            {
                _progress = 0;
            }

            IsStuck = _progress >= 1.52f;
            Ink.SetFootOffset(Vector3.zero);

            if (IsMoving && _isPartner == false)
            {
                Ink.Pivot.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(_pace * 3.74f)) * .032f);
            }
        }

        public void Remove()
        {
            IsRemoved = true;
            _root.gameObject.SetActive(false);
            Object.Destroy(_root.gameObject);
        }
    }
}
