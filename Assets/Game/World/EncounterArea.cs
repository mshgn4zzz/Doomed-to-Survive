using System;
using System.Collections.Generic;
using Landing.Behaviour;
using UnityEngine;

namespace Landing.World
{
    [Serializable]
    public class EncounterArea
    {
        private const float SafetyGap = 4.12f;
        private const float PartnerGap = 2.92f;
        private const float Clearance = 1.71f;
        private const float EyeLevel = 1.43f;
        private const float HeightPenalty = 2.18f;
        private const float VisibilityPenalty = 3.28f;
        [SerializeField] private string _title;
        [SerializeField] private Transform _volume;
        [SerializeField] private Transform[] _points;

        public string Title => _title;
        public IReadOnlyList<Transform> Points => _points;

        public bool Contains(Vector3 point)
        {
            if (_volume == null)
            {
                return false;
            }

            Vector3 offset = _volume.InverseTransformPoint(point);
            return Mathf.Abs(offset.x) <= .5f && Mathf.Abs(offset.y) <= .5f && Mathf.Abs(offset.z) <= .5f;
        }

        public bool TryChoose(Breed kind, Vector3 player, Vector3 partner, WalkSurface floor,
            IReadOnlyList<Threat> threats, out Vector3 result)
        {
            result = default;

            if (_points == null || floor.TryFind(player, out Vector3 feet) == false)
            {
                return false;
            }

            float best = float.MaxValue;
            bool isShooter = kind == Breed.Announcer;
            float reach = 6.18f;

            if (isShooter)
            {
                reach = 9.42f;
            }

            foreach (Transform point in _points)
            {
                if (point == null || floor.TryFind(point.position, out Vector3 spot, .4f) == false)
                {
                    continue;
                }

                float distance = Vector3.Distance(spot, player);

                if (distance < SafetyGap || Vector3.Distance(spot, partner) < PartnerGap || IsOccupied(spot, threats))
                {
                    continue;
                }

                float vertical = Mathf.Abs(spot.y - feet.y);
                float weight = Mathf.Abs(distance - reach) + vertical * HeightPenalty;
                Vector3 height = Vector3.up * EyeLevel;

                if (floor.HasView(spot + height, feet + height) != isShooter)
                {
                    weight += VisibilityPenalty;
                }

                if (weight >= best || floor.TryMeasure(spot, feet, out float travel) == false)
                {
                    continue;
                }

                weight += Mathf.Max(0, travel - distance) * .68f;

                if (weight < best)
                {
                    result = spot;
                    best = weight;
                }
            }

            return best < float.MaxValue;
        }

        private bool IsOccupied(Vector3 spot, IReadOnlyList<Threat> threats)
        {
            foreach (Threat enemy in threats)
            {
                if (enemy.Mind.IsDead == false && (enemy.Position - spot).sqrMagnitude < Clearance * Clearance)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
