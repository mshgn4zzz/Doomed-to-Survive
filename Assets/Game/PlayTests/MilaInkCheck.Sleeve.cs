using NUnit.Framework;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class MilaInkCheck
    {
        public void CheckSleeve(GameFrame frame, Transform eye, string side, string label)
        {
            const int Piece = 27;

            Transform rig = _surface.transform.parent.Find(Stage + side + " • ink");
            Transform top = rig.Find("From cuff");
            Transform low = rig.Find("Forearm");
            Transform pattern = _surface.transform.Find("Mila • layers");
            int layer = top.gameObject.layer;
            Camera lens = new GameObject("Mila • shirt edge").AddComponent<Camera>();
            lens.enabled = false;
            lens.backgroundColor = Color.magenta;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.aspect = 1;
            lens.nearClipPlane = .03f;
            float distance = Vector3.Distance(top.position, eye.position);
            lens.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(.241f / distance);
            lens.transform.position = eye.position;
            Vector3 start = (top.position - eye.position).normalized;
            Vector3 end = (low.position - eye.position).normalized;
            lens.transform.rotation = Quaternion.LookRotation(Vector3.Slerp(start, end, .59f));
            var pieces = pattern.GetComponentsInChildren<SpriteRenderer>();
            int[] layers = new int[pieces.Length];

            try
            {
                lens.cullingMask = 1 << Piece;
                top.gameObject.layer = Piece;
                low.gameObject.layer = Piece;
                Color32[] arm = frame.ReadScene(lens, 128);
                for (int i = 0; i < pieces.Length; i++)
                {
                    layers[i] = pieces[i].gameObject.layer;
                    pieces[i].gameObject.layer = Piece;
                }

                Color32[] dressed = frame.ReadScene(lens, 128);
                Vector2 cuff = lens.WorldToViewportPoint(top.position);
                Vector2 elbow = lens.WorldToViewportPoint(low.position);
                Vector2 axis = elbow - cuff;
                int visible = 0;
                int covered = 0;
                for (int i = 0; i < arm.Length; i++)
                {
                    Vector2 sample = new Vector2(i % 128 + .5f, i / 128 + .5f) / 128 - cuff;
                    float t = Vector2.Dot(sample, axis) / axis.sqrMagnitude;
                    if (t <= .29f || t >= .87f || arm[i].b > 170 && arm[i].r > 170 && arm[i].g < 95)
                    {
                        continue;
                    }

                    visible++;
                    if (arm[i].r > dressed[i].r + 26)
                    {
                        covered++;
                    }
                }

                Assert.Greater(visible, 93);
                Assert.Less(covered, visible * .032f, $"Shirt cuts into {side} arm during {label}");
            }
            finally
            {
                top.gameObject.layer = layer;
                low.gameObject.layer = layer;
                for (int i = 0; i < pieces.Length; i++)
                {
                    pieces[i].gameObject.layer = layers[i];
                }

                Object.Destroy(lens.gameObject);
            }
        }
    }
}
