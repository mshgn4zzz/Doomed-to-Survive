using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.PlayTests
{
    public partial class GameFrame
    {
        public Color32[] ReadScene(Camera camera, int size = 384)
        {
            var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            RenderTexture oldTarget = camera.targetTexture;

            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                return pixels.GetPixels32();
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        public void Capture(string name, int width = 1600, int height = 900)
        {
            string directory = Environment.GetEnvironmentVariable("LANDING_FRAMES");

            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            Directory.CreateDirectory(directory);
            Camera camera = Camera.main;
            int samples = 1;
            if (camera.allowMSAA)
            {
                samples = Mathf.Max(1, QualitySettings.antiAliasing);
            }

            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default, samples);
            RenderTexture previous = RenderTexture.active;
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>();
            var overlays = new Dictionary<Canvas, float>();
            RenderTexture priorTarget = camera.targetTexture;

            foreach (Canvas canvas in canvases)
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.isRootCanvas)
                {
                    overlays.Add(canvas, canvas.planeDistance);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = Mathf.Max(.065f, camera.nearClipPlane + .022f);
                }
            }

            var output = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                Canvas.ForceUpdateCanvases();

                foreach (Camera secondary in Camera.allCameras)
                {
                    if (secondary.depth < camera.depth && secondary.targetTexture != null && secondary != camera)
                    {
                        secondary.Render();
                    }
                }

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
                camera.targetTexture = priorTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(output);

                foreach (var record in overlays)
                {
                    record.Key.planeDistance = record.Value;
                    record.Key.worldCamera = null;
                    record.Key.renderMode = RenderMode.ScreenSpaceOverlay;
                }
            }
        }
    }
}
