using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Landing.World
{
    public class WalkSurface : IDisposable
    {
        private readonly NavMeshData _mesh;
        private readonly NavMeshPath _trace = new NavMeshPath();
        private readonly Vector3[] _corners = new Vector3[64];
        private NavMeshDataInstance _handle;

        public WalkSurface()
        {
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(new Vector3(0, 3.1f, -3), new Vector3(37, 9.2f, 49));
            Physics.SyncTransforms();
            NavMeshBuilder.CollectSources(bounds, FieldRig.BuildingMask, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = .32f;
            settings.agentHeight = 1.68f;
            settings.agentClimb = .29f;
            settings.agentSlope = 46;
            settings.minRegionArea = .29f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .073f;
            _mesh = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);

            if (_mesh == null)
            {
                throw new InvalidOperationException("Failed to create a walking surface.");
            }

            _handle = NavMesh.AddNavMeshData(_mesh);
        }

        public NavMeshAgent Create(Transform root, float radius, float speed)
        {
            if (TryFind(root.position, out Vector3 start) == false)
            {
                throw new InvalidOperationException("No valid spawn point on this roof.");
            }

            root.position = start;
            var agent = root.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = radius;
            agent.height = 1.68f;
            agent.acceleration = 21;
            agent.speed = speed;
            agent.angularSpeed = 530;
            agent.autoBraking = true;
            agent.updateRotation = false;
            agent.stoppingDistance = .24f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            return agent;
        }

        public bool TryFind(Vector3 point, out Vector3 result, float range = 2.2f)
        {
            result = point;

            if (NavMesh.SamplePosition(point, out NavMeshHit hit, range, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }

            return false;
        }

        public bool TryApproach(Vector3 actor, Vector3 guide, Vector3 item, out Vector3 spot)
        {
            const float Reach = .96f;
            const float HandLevel = 1.38f;
            Vector3 direction = Vector3.ProjectOnPlane(guide - item, Vector3.up).normalized;

            if (direction.sqrMagnitude < .01f)
            {
                direction = Vector3.forward;
            }

            float nearest = float.MaxValue;
            spot = default;
            for (int i = 0; i < 8; i++)
            {
                Vector3 side = Quaternion.Euler(0, i * 45, 0) * direction;
                Vector3 from = item + side * Reach + Vector3.up * .32f;
                if (Physics.Raycast(from, Vector3.down, out RaycastHit ground, 2.26f, FieldRig.BuildingMask,
                    QueryTriggerInteraction.Ignore) == false)
                {
                    continue;
                }

                float height = item.y - ground.point.y;
                float standOff = .394f;
                if (height > 1.16f)
                {
                    standOff = .514f;
                }

                if (height < .723f)
                {
                    standOff = .278f;
                }

                Vector3 end = item + side * standOff;
                end.y = ground.point.y;
                if (TryFind(end, out Vector3 at, .986f) == false || item.y - at.y > 1.93f || item.y < at.y - .14f)
                {
                    continue;
                }

                float distance = Vector3.ProjectOnPlane(at - item, Vector3.up).magnitude;
                if (distance + .024f >= nearest || distance > 1.362f ||
                    HasView(at + Vector3.up * HandLevel, item) == false || CanReach(actor, at) == false)
                {
                    continue;
                }

                nearest = distance;
                spot = at;
                if (distance <= standOff + .026f)
                {
                    return true;
                }
            }

            return nearest < float.MaxValue;
        }

        public bool CanReach(Vector3 origin, Vector3 target)
        {
            return NavMesh.CalculatePath(origin, target, NavMesh.AllAreas, _trace) &&
                _trace.status == NavMeshPathStatus.PathComplete;
        }

        public bool TryMeasure(Vector3 from, Vector3 to, out float distance)
        {
            distance = 0;

            if (CanReach(from, to) == false)
            {
                return false;
            }

            int count = _trace.GetCornersNonAlloc(_corners);

            if (count < 1 || count >= _corners.Length)
            {
                return false;
            }

            for (int i = 1; i < count; i++)
            {
                distance += Vector3.Distance(_corners[i - 1], _corners[i]);
            }

            return true;
        }

        public bool HasView(Vector3 from, Vector3 to)
        {
            return Physics.Linecast(from, to, FieldRig.BuildingMask, QueryTriggerInteraction.Ignore) == false;
        }

        public void Dispose()
        {
            if (_handle.valid)
            {
                _handle.Remove();
            }

            if (_mesh != null)
            {
                UnityEngine.Object.Destroy(_mesh);
            }
        }
    }
}
