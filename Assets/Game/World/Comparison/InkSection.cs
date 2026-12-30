using UnityEngine;

namespace Landing.World
{
    public class InkSection
    {
        public InkSection(string name, Vector2 joint, Vector2[] outline)
        {
            Name = name;
            Joint = joint;
            Outline = outline;
        }

        public string Name { get; }
        public Vector2 Joint { get; }
        public Vector2[] Outline { get; }

        public Vector2 GetCentre(float width)
        {
            if (Outline.Length == 0)
            {
                return new Vector2(width * .5f, 250);
            }

            return Joint;
        }

        public int GetCrossings(float height, float halfBand, int flag, Vector4[] edges, int count)
        {
            Vector2 previous = Outline[Outline.Length - 1];
            foreach (Vector2 point in Outline)
            {
                if (previous.y <= height != (point.y <= height))
                {
                    float slope = (point.x - previous.x) / (point.y - previous.y);
                    float centre = previous.x + (height - previous.y) * slope;
                    float left = centre - slope * halfBand;
                    float right = centre + slope * halfBand;
                    var edge = new Vector4(centre, left, right, flag);
                    int index = count++;
                    while (index > 0 && edges[index - 1].x > centre)
                    {
                        edges[index] = edges[index - 1];
                        index--;
                    }

                    edges[index] = edge;
                }

                previous = point;
            }

            return count;
        }
    }
}
