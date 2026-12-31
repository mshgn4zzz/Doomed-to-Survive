using System;
using UnityEngine;

namespace Landing.World
{
    public class ShadowLegs
    {
        private const int Sides = 10;
        private const int Segments = 3;
        private const int Rings = 7;

        private readonly Vector3[] _thigh =
        {
            new Vector3(0, -.047f, 0), new Vector3(0, -.026f, .039f), new Vector3(0, 0, .053f),
            new Vector3(.3f, 0, .058f), new Vector3(1, 0, .034f), new Vector3(1, .023f, .026f),
            new Vector3(1, .034f, 0)
        };

        private readonly Vector3[] _calf =
        {
            new Vector3(0, -.034f, 0), new Vector3(0, -.021f, .026f), new Vector3(0, 0, .034f),
            new Vector3(.36f, 0, .038f), new Vector3(1, 0, .024f), new Vector3(1, .017f, .019f),
            new Vector3(1, .024f, 0)
        };

        private readonly Vector3[] _shoe =
        {
            new Vector3(0, -.042f, 0), new Vector3(0, -.035f, .029f), new Vector3(0, 0, .042f),
            new Vector3(.53f, 0, .038f), new Vector3(1, 0, .035f), new Vector3(1, .025f, .022f),
            new Vector3(1, .032f, 0)
        };

        public bool IsMobile(string pose)
        {
            switch (pose)
            {
                case "Front1":
                case "Front2":
                case "Front3":
                case "Front4":
                case "LowFront":
                case "ReloadFront":
                case "ReloadRifleFront":
                case "AimFront":
                case "AimRifleFront":
                case "Ready":
                case "WatchRifle":
                    return true;

                default:
                    return false;
            }
        }

        public void AddTo(Mesh mesh, Vector3[] original, int[] faces)
        {
            const int Parts = 2 * Segments;
            const int Points = Parts * Sides * Rings;
            const int Corners = Parts * Sides * (Rings - 1) * 6;
            var joints = new Vector2[original.Length + Points];
            var vertices = new Vector3[joints.Length];
            var indices = new int[faces.Length + Corners];
            Array.Copy(original, vertices, original.Length);
            Array.Copy(faces, indices, faces.Length);
            for (int part = 0; part < Parts; part++)
            {
                int start = original.Length + part * Sides * Rings;
                int index = faces.Length + part * Sides * (Rings - 1) * 6;
                int slot = part % Segments + 1;
                Vector3[] rings = GetRings(slot);
                if (part >= Segments)
                {
                    slot = -slot;
                }

                for (int ring = 0; ring < Rings; ring++)
                {
                    Vector3 size = rings[ring];
                    for (int side = 0; side < Sides; side++)
                    {
                        float angle = 2 * Mathf.PI * side / Sides;
                        int point = start + ring * Sides + side;
                        float x = Mathf.Cos(angle) * size.z;
                        float z = Mathf.Sin(angle) * size.z;
                        vertices[point] = new Vector3(x, size.y, z);
                        joints[point] = new Vector2(slot, size.x);
                        if (ring == Rings - 1)
                        {
                            continue;
                        }

                        int next = start + ring * Sides + (side + 1) % Sides;
                        indices[index++] = point;
                        indices[index++] = point + Sides;
                        indices[index++] = next;
                        indices[index++] = next;
                        indices[index++] = point + Sides;
                        indices[index++] = next + Sides;
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.uv = joints;
            mesh.triangles = indices;
        }

        private Vector3[] GetRings(int index)
        {
            if (index == 1)
            {
                return _thigh;
            }

            if (index == 2)
            {
                return _calf;
            }

            return _shoe;
        }
    }
}
