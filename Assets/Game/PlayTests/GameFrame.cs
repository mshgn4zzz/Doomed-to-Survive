using System;
using System.IO;
using UnityEngine;

namespace Landing.PlayTests
{
    public class GameFrame
    {
        public void Capture(string name, int width = 1600, int height = 900)
        {
            string directory = Environment.GetEnvironmentVariable("LANDING_FRAMES");

            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            Camera camera = Camera.main;
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>();
            var overlays = new System.Collections.Generic.List<Canvas>();

            foreach (Canvas canvas in canvases)
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.isRootCanvas)
                {
                    overlays.Add(canvas);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = .45f;
                }
            }

            var output = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                output.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                output.Apply();
                File.WriteAllBytes(Path.Combine(directory, name + ".jpg"), output.EncodeToJPG(94));
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(output);

                foreach (Canvas canvas in overlays)
                {
                    canvas.worldCamera = null;
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
            }
        }
    }
}
