using UnityEngine;

namespace Landing.Audio
{
    public class MilaSpeech
    {
        private const float AccentSpacing = .13f;
        private const int MaximumStresses = 9;
        private readonly Soundstage _stage;
        private string _line = "";
        private string _accent;
        private int _cursor;
        private int _stress;
        private float _next;
        private float _tail;
        private float _presence;
        private float _range;
        private float _refractory;
        private float _tone;
        private float _mouth;

        public MilaSpeech(Soundstage stage)
        {
            _stage = stage;
        }

        public VoiceTone Tone { get; private set; }
        public string LastCue { get; private set; }
        public int Count { get; private set; }
        public float Presence => _presence;
        public float Tail => _tail;
        public bool IsSpeaking => _mouth > 0;

        public float GetOpening()
        {
            if (_mouth <= 0)
            {
                return 0;
            }

            switch (LastCue)
            {
                case "MilaMm":
                    return 0;

                case "MilaWarm":
                case "MilaAh":
                case "MilaAlarm":
                case "MilaCall":
                    return .96f;

                case "MilaOh":
                case "MilaEh":
                    return .76f;

                default:
                    return .46f;
            }
        }

        public void Say(string line, VoiceTone tone)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            if (_refractory > 0 && tone <= Tone)
            {
                return;
            }

            if (tone >= VoiceTone.Call)
            {
                _stage.StopSpeech();
            }

            _line = line;
            Tone = tone;
            _accent = null;
            _cursor = 0;
            _stress = 0;
            _next = 0;
            _tone = 1;

            switch (tone)
            {
                case VoiceTone.Warm:
                    _accent = "MilaWarm";
                    _tone = 1.035f;
                    break;

                case VoiceTone.Quiet:
                    _accent = "MilaBreath";
                    _tone = .924f;
                    break;

                case VoiceTone.Surprised:
                    _accent = "MilaOh";
                    _tone = 1.122f;
                    break;

                case VoiceTone.Playful:
                    _accent = "MilaIh";
                    _line = "у";
                    _tone = .812f;
                    break;

                case VoiceTone.Call:
                    _accent = "MilaCall";
                    _refractory = .47f;
                    break;

                case VoiceTone.Alarm:
                    _accent = "MilaAlarm";
                    _refractory = .49f;
                    _tone = 1.117f;
                    break;

                case VoiceTone.Pain:
                    _accent = "MilaPain";
                    _refractory = .36f;
                    _line = "";
                    break;
            }
        }

        public void Interrupt()
        {
            _accent = null;
            _line = "";
            _cursor = 0;
            _tail = 0;
            _next = 0;
            _refractory = 0;
            _mouth = 0;
            _presence = 0;
            _stage.StopSpeech();
            _stage.BalanceSpeech(0, Vector3.zero);
        }

        public void Advance(float dt, Vector3 mouth, float range)
        {
            _range = Mathf.Max(0, range);
            _refractory = Mathf.Max(0, _refractory - dt);
            _tail = Mathf.Max(0, _tail - dt);
            _mouth = Mathf.Max(0, _mouth - dt);
            _next -= dt;

            if (_next <= 0)
            {
                if (_accent != null)
                {
                    PlayAccent(mouth);
                }
                else if (_cursor < _line.Length && _stress < MaximumStresses)
                {
                    PlayVowel(mouth);
                }
            }

            float target = 0;
            float response = 5;

            if (_tail > 0)
            {
                target = GetPresence();
                response = 28;
            }

            _presence = Mathf.Lerp(_presence, target, 1 - Mathf.Exp(-dt * response));
            _stage.BalanceSpeech(_presence, mouth);
        }

        private float GetPresence()
        {
            float weight = 1 - Mathf.InverseLerp(2, 22, _range);

            if (Tone >= VoiceTone.Call)
            {
                return Mathf.Max(.48f, weight);
            }

            return weight * .68f;
        }

        private void PlayAccent(Vector3 point)
        {
            float volume = .46f;

            if (Tone >= VoiceTone.Call)
            {
                volume = .86f;
            }

            if (Tone == VoiceTone.Surprised)
            {
                _next = Emit(_accent, point, .507f, 1.16f) + .032f;
            }
            else if (Tone == VoiceTone.Playful)
            {
                _next = Emit(_accent, point, .526f, 1.31f) * .79f;
            }
            else
            {
                _next = Emit(_accent, point, volume, 1) + .053f;
            }

            _accent = null;
        }

        private void PlayVowel(Vector3 point)
        {
            int start = _cursor;

            while (_cursor < _line.Length)
            {
                char letter = char.ToLowerInvariant(_line[_cursor++]);

                if (letter == '.' || letter == '…' || letter == '!' || letter == '?')
                {
                    _next = .185f;
                    return;
                }

                if (letter == ',' || letter == '—')
                {
                    _next = .104f;
                    return;
                }

                string cue = FindSyllable(letter);

                if (cue == null)
                {
                    continue;
                }

                int distance = _cursor - start;
                float pitch = _tone * (1.025f - _stress * .008f + (_cursor % 5 - 2) * .014f);

                if (_line.Length - _cursor < 6 && _line.EndsWith("?", System.StringComparison.Ordinal))
                {
                    pitch *= 1.123f;
                }

                float volume = .415f - _stress * .012f;

                if (Tone == VoiceTone.Quiet)
                {
                    volume *= .77f;
                }

                Emit(cue, point, volume, pitch);
                _stress++;
                _next = AccentSpacing + Mathf.Min(.095f, distance * .017f);

                while (_cursor - start < 5 && _cursor < _line.Length && char.IsLetter(_line[_cursor]))
                {
                    _cursor++;
                }

                return;
            }
        }

        private string FindSyllable(char letter)
        {
            switch (letter)
            {
                case 'а':
                case 'я':
                    return "MilaAh";

                case 'о':
                case 'ё':
                    return "MilaOh";

                case 'е':
                case 'э':
                    return "MilaEh";

                case 'у':
                case 'ю':
                    return "MilaUh";

                case 'и':
                case 'ы':
                    return "MilaIh";

                case 'м':
                case 'н':
                    return "MilaMm";

                default:
                    return null;
            }
        }

        private float Emit(string key, Vector3 point, float volume, float pitch)
        {
            LastCue = key;
            Count++;
            float length = _stage.Speak(key, point, volume, pitch, Tone >= VoiceTone.Call);
            _mouth = Mathf.Min(.24f, length);
            _tail = length + .095f;
            return length;
        }
    }
}
