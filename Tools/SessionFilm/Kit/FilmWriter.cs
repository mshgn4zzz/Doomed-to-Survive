using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Landing.PlayTests
{
    public class FilmWriter : IDisposable
    {
        private readonly Dictionary<Canvas, float> _overlays = new Dictionary<Canvas, float>();
        private readonly Texture2D _image;
        private readonly RenderTexture _target;
        private readonly StreamWriter _sheet;
        private readonly Process _encoder;
        private readonly Stream _feed;
        private readonly byte[] _pixels;
        private readonly Rect _frame;
        private int _previous = -1;
        private readonly int _stride;
        private readonly FilmMix _mix;

        public FilmWriter(string name, int rate, int width, int height, int stride = 1)
        {
            _stride = stride;
            string root = Environment.GetEnvironmentVariable("QA_OUT");
            string output = Path.Combine(root, name);
            _sheet = new StreamWriter(output + ".tsv");
            _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            _target.Create();
            _image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _frame = new Rect(0, 0, width, height);
            _pixels = new byte[width * height * 4];
            var arguments = $"-v error -nostdin -y -threads 2 -filter_threads 3 -f rawvideo -pix_fmt rgba " +
                $"-s {width}x{height} -framerate {rate} -i pipe:0 -an -vf " +
                "vflip,scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p " +
                "-colorspace bt709 -color_trc bt709 -color_primaries bt709 " +
                $"-c:v h264_nvenc -preset p5 -tune hq -rc constqp -qp 16 -g {rate * 2} -bf 3 \"{output}.mkv\"";
            var start = new ProcessStartInfo("/usr/bin/ffmpeg", arguments)
            {
                UseShellExecute = false,
                RedirectStandardInput = true
            };

            _encoder = Process.Start(start);
            _feed = _encoder.StandardInput.BaseStream;
            if (Environment.GetEnvironmentVariable("SOUND") == "1")
            {
                _mix = new FilmMix(output);
            }
        }

        public int Count { get; private set; }

        public void Capture(string label)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                throw new InvalidOperationException("The scene camera is missing at frame " + Count);
            }

            int stamp = Time.frameCount;
            if (_previous >= 0 && stamp != _previous + 1)
            {
                throw new InvalidOperationException($"Frame discontinuity at {Count}: {_previous} to {stamp}.");
            }

            _previous = stamp;
            _mix?.TakeFrame();
            _sheet.WriteLine($"{Count}\t{stamp}\t{Time.unscaledDeltaTime:F7}\t{Time.deltaTime:F7}\t{label}");
            if (Count % 30 == 0)
            {
                _sheet.Flush();
            }

            if (Count % _stride != 0)
            {
                Count++;
                return;
            }

            RenderTexture prior = RenderTexture.active;
            RenderTexture old = camera.targetTexture;
            try
            {
                foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
                {
                    if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.isRootCanvas)
                    {
                        _overlays.Add(canvas, canvas.planeDistance);
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = camera;
                        canvas.planeDistance = Mathf.Max(.065f, camera.nearClipPlane + .022f);
                    }
                }

                Canvas.ForceUpdateCanvases();
                foreach (Camera secondary in Camera.allCameras)
                {
                    if (secondary.depth < camera.depth && secondary.targetTexture != null && secondary != camera)
                    {
                        secondary.Render();
                    }
                }

                camera.targetTexture = _target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = _target;
                _image.ReadPixels(_frame, 0, 0, false);
                _image.GetRawTextureData<byte>().CopyTo(_pixels);
                _feed.Write(_pixels, 0, _pixels.Length);
                Count++;
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = prior;
                foreach (KeyValuePair<Canvas, float> entry in _overlays)
                {
                    entry.Key.planeDistance = entry.Value;
                    entry.Key.worldCamera = null;
                    entry.Key.renderMode = RenderMode.ScreenSpaceOverlay;
                }

                _overlays.Clear();
            }
        }

        public void Dispose()
        {
            _mix?.Dispose();
            _feed.Close();
            _sheet.Dispose();
            _target.Release();
            Object.Destroy(_target);
            Object.Destroy(_image);
            using (_encoder)
            {
                if (_encoder.WaitForExit(55000) == false || _encoder.ExitCode != 0)
                {
                    throw new InvalidDataException("Encoder did not finish normally.");
                }
            }
        }
    }
}
