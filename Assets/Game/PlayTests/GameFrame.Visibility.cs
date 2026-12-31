using UnityEngine;

namespace Landing.PlayTests
{
    public partial class GameFrame
    {
        public float MeasureVisibility(Camera view, Transform part, Transform extra = null, float angle = 25)
        {
            const int Piece = 27;

            Camera lens = new GameObject("Mila • wrist check").AddComponent<Camera>();
            lens.enabled = false;
            lens.backgroundColor = Color.magenta;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.aspect = 1;
            lens.fieldOfView = angle;
            lens.nearClipPlane = .03f;
            lens.transform.position = view.transform.position;
            lens.transform.LookAt(part.position);
            int layer = part.gameObject.layer;
            int second = 0;
            if (extra != null)
            {
                second = extra.gameObject.layer;
            }

            try
            {
                part.gameObject.layer = Piece;
                if (extra != null)
                {
                    extra.gameObject.layer = Piece;
                }

                lens.cullingMask = 1 << Piece;
                Color32[] mask = ReadScene(lens, 192);
                lens.cullingMask = view.cullingMask & ~(1 << Piece);
                Color32[] bare = ReadScene(lens, 192);
                lens.cullingMask |= 1 << Piece;
                Color32[] full = ReadScene(lens, 192);
                return GetCoverage(mask, bare, full);
            }
            finally
            {
                part.gameObject.layer = layer;
                if (extra != null)
                {
                    extra.gameObject.layer = second;
                }

                Object.Destroy(lens.gameObject);
            }
        }

        private float GetCoverage(Color32[] mask, Color32[] bare, Color32[] full)
        {
            int area = 0;
            int seen = 0;
            for (int i = 0; i < full.Length; i++)
            {
                if (mask[i].r > 221 && mask[i].b > 221 && mask[i].g < 61)
                {
                    continue;
                }

                area++;
                Color32 top = full[i];
                Color32 bottom = bare[i];
                if (Mathf.Abs(top.r - bottom.r) + Mathf.Abs(top.g - bottom.g) + Mathf.Abs(top.b - bottom.b) > 24)
                {
                    seen++;
                }
            }

            return seen / Mathf.Max(1f, area);
        }
    }
}
