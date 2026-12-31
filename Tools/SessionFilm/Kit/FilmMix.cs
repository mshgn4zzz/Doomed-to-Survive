using System;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Landing.PlayTests
{
    public class FilmMix : IDisposable
    {
        private readonly StreamWriter _timing;
        private readonly FileStream _wave;
        private long _position;
        private bool _isOpen;
        private int _index;
        private byte[] _bytes = Array.Empty<byte>();
        private float[] _floats = Array.Empty<float>();

        public FilmMix(string path)
        {
            AudioConfiguration options = AudioSettings.GetConfiguration();
            if (options.speakerMode != AudioSpeakerMode.Stereo)
            {
                options.speakerMode = AudioSpeakerMode.Stereo;
                AudioSettings.Reset(options);
                options = AudioSettings.GetConfiguration();
            }

            _timing = new StreamWriter(path + ".clock");
            _wave = File.Open(path + ".stereo", FileMode.Create, FileAccess.Write, FileShare.Read);
            _isOpen = AudioRenderer.Start();
            _timing.WriteLine($"{AudioSettings.outputSampleRate}\t{options.speakerMode}\t{options.dspBufferSize}\t{_isOpen}");
            _timing.Flush();
            if (_isOpen == false || options.speakerMode != AudioSpeakerMode.Stereo)
            {
                Dispose();
                throw new InvalidOperationException("Failed to open offline stereo output.");
            }
        }

        public void TakeFrame()
        {
            int samples = AudioRenderer.GetSampleCountForCaptureFrame();
            int size = samples * 2;
            if (samples >= 0)
            {
                using (var block = new NativeArray<float>(size, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
                {
                    if (AudioRenderer.Render(block) == false)
                    {
                        throw new InvalidOperationException("Cannot read the game mixer.");
                    }

                    if (_floats.Length != size)
                    {
                        _floats = new float[size];
                        _bytes = new byte[size * sizeof(float)];
                    }

                    block.CopyTo(_floats);
                    Buffer.BlockCopy(_floats, 0, _bytes, 0, _bytes.Length);
                    _wave.Write(_bytes, 0, _bytes.Length);
                }
            }

            _timing.WriteLine($"{_index}\t{Time.frameCount}\t{Time.unscaledDeltaTime:F7}\t{Time.deltaTime:F7}\t" +
                $"{Time.captureDeltaTime:F7}\t{samples}\t{_position}\t{AudioSettings.dspTime:F8}\t{Time.timeScale}");
            _position += samples;
            if (_index % 30 == 0)
            {
                _timing.Flush();
            }

            _index++;
        }

        public void Dispose()
        {
            if (_isOpen)
            {
                AudioRenderer.Stop();
                _isOpen = false;
            }

            _wave.Dispose();
            _timing.Dispose();
        }
    }
}
