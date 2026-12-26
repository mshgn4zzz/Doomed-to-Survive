using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Landing.Audio
{
    public class Soundstage : IDisposable
    {
        private const int Voices = 30;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<Bus, AudioMixerGroup> _buses = new Dictionary<Bus, AudioMixerGroup>();
        private readonly AudioSource[] _pool = new AudioSource[Voices];
        private readonly AudioMixer _mixer;
        private readonly GameObject _root;
        private readonly AudioSource _piano;
        private readonly AudioSource _stairway;
        private int _cursor;

        public Soundstage()
        {
            _mixer = Resources.Load<AudioMixer>("Landing");

            if (_mixer == null)
            {
                throw new InvalidOperationException("Missing Landing mixer.");
            }

            Bus[] channels = { Bus.Foley, Bus.Guns, Bus.Music, Bus.Voice, Bus.Interface };

            foreach (Bus bus in channels)
            {
                AudioMixerGroup[] matches = _mixer.FindMatchingGroups(bus.ToString());

                if (matches.Length != 1)
                {
                    throw new InvalidOperationException($"Missing or duplicate mixer bus {bus}.");
                }

                _buses.Add(bus, matches[0]);
            }

            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sound"))
            {
                _clips.Add(clip.name, clip);
            }

            _root = new GameObject("SoundStage");

            for (int i = 0; i < Voices; i++)
            {
                _pool[i] = CreateVoice("Voice " + i);
            }

            _piano = CreateVoice("Edison · 1920");
            _piano.clip = _clips["Prelude"];
            _piano.outputAudioMixerGroup = _buses[Bus.Music];
            _piano.loop = true;
            _piano.priority = 32;

            _stairway = CreateVoice("Through the stairwell");
            _stairway.clip = _clips["Stair"];
            _stairway.outputAudioMixerGroup = _buses[Bus.Foley];
            _stairway.loop = true;
            _stairway.priority = 48;
        }

        public int ClipCount => _clips.Count;
        public AudioMixer Mixer => _mixer;

        public void StartMusic(float volume, float offset = 0)
        {
            _piano.volume = Mathf.Clamp01(volume);
            _piano.time = Mathf.Repeat(offset, _piano.clip.length);
            _piano.Play();
        }

        public void StartAmbience(float volume)
        {
            _stairway.volume = Mathf.Clamp01(volume);
            _stairway.Play();
        }

        public void SetAmbience(float volume)
        {
            _stairway.volume = Mathf.Clamp01(volume);
        }

        public void SetMusicVolume(float volume)
        {
            _piano.volume = Mathf.Clamp01(volume);
        }

        public void AttachLoop(Transform parent, string cue, float volume, float range)
        {
            AudioSource voice = CreateVoice(cue);
            voice.transform.SetParent(parent, false);
            voice.outputAudioMixerGroup = _buses[Bus.Foley];
            voice.spatialBlend = 1;
            voice.minDistance = .7f;
            voice.maxDistance = range;
            voice.volume = Mathf.Clamp01(volume);
            voice.clip = _clips[cue];
            voice.playOnAwake = true;
            voice.loop = true;
            voice.Play();
        }

        public void Play(string cue, float level = .65f, float pitch = 1, Bus bus = Bus.Foley)
        {
            Route(cue, level, pitch, bus, Vector3.zero, 0);
        }

        public void At(string cue, Vector3 point, float level = .75f, float pitch = 1, Bus bus = Bus.Foley)
        {
            Route(cue, level, pitch, bus, point, .92f);
        }

        public void Dispose()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
        }

        private AudioSource CreateVoice(string name)
        {
            var voice = new GameObject(name);
            voice.transform.SetParent(_root.transform, false);
            AudioSource source = voice.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.minDistance = 3;
            source.maxDistance = 36;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        private void Route(string cue, float volume, float pitch, Bus bus, Vector3 point, float blend)
        {
            if (_clips.TryGetValue(cue, out AudioClip sound) == false)
            {
                throw new ArgumentException($"Audio cue not found: {cue}.");
            }

            AudioSource slot = _pool[_cursor];
            _cursor = (_cursor + 1) % Voices;
            slot.transform.position = point;
            slot.outputAudioMixerGroup = _buses[bus];
            slot.pitch = Mathf.Clamp(pitch, .5f, 1.65f);
            slot.spatialBlend = blend;
            slot.volume = Mathf.Clamp01(volume);
            slot.clip = sound;
            slot.Play();
        }
    }
}
