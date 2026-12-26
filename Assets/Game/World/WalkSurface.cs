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
        private NavMeshDataInstance _handle;

        public WalkSurface()
        {
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(new Vector3(0, 1.75f, 2.5f), new Vector3(37, 7, 37));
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

        public bool CanReach(Vector3 origin, Vector3 target)
        {
            return NavMesh.CalculatePath(origin, target, NavMesh.AllAreas, _trace) &&
                _trace.status == NavMeshPathStatus.PathComplete;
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
