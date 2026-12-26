using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class CompassView
    {
        private const float GroupWidth = 6.8f;
        private readonly string[] _points = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
        private readonly Text[] _directions = new Text[8];
        private readonly BearingMark[] _enemies = new BearingMark[Encounter.MaximumEnemies];
        private readonly int[] _sizes = new int[Encounter.MaximumEnemies];
        private readonly Vector3[] _offsets = new Vector3[Encounter.MaximumEnemies];
        private readonly bool[] _warnings = new bool[Encounter.MaximumEnemies];
        private readonly BearingStrip _scale;
        private readonly BearingMark _partner;
        private readonly BearingMark _post;
        private readonly BearingMark _exit;
        private readonly Text _vitals;
        private readonly Text _activity;
        private readonly Image _badge;
        private int _groups;
        private float _heading;
        private float _partnerAngle;
        private float _partnerRise;
        private float _destination;
        private float _elevation;
        private BearingMark _goal;
        private int _previous;

        public CompassView(PrintView print, Transform parent)
        {
            RectTransform anchor = print.Place(parent, "Bearings", 0, -52, 810, 98, .5f, 1);
            _scale = anchor.gameObject.AddComponent<BearingStrip>();
            _scale.raycastTarget = false;

            for (int i = 0; i < _directions.Length; i++)
            {
                int size = 17;
                Color colour = print.Ink("EFE4CB");

                if (i % 2 == 0)
                {
                    size = 21;
                }

                if (i == 0)
                {
                    colour = print.Ink("FFD185");
                }

                _directions[i] = print.Label(anchor, _points[i], 0, 29, 62, 28, size, print.Art.Title, colour);
                print.Shadow(_directions[i], 2.21f);
            }

            for (int i = 0; i < _enemies.Length; i++)
            {
                _enemies[i] = new BearingMark(print, anchor, "Contact", "Threat", print.Ink("FF9678"), -29);
            }

            _post = new BearingMark(print, anchor, "Order", "+", print.Ink("FFDB79"), -60);
            _exit = new BearingMark(print, anchor, "Lift", "Л", print.Ink("94FF9F"), -60);
            Color ally = print.Ink("63F3CE");
            _partner = new BearingMark(print, anchor, "Mila", "", ally, -29);
            RectTransform info = print.Place(parent, "Partner", 182, -59, 329, 95, 0, 1);
            print.Picture(info, "Brush", 0, 0, 336, 96);
            _badge = print.Picture(info, "Paw", -104, 0, 39, 38);
            _badge.color = ally;
            _vitals = print.Label(info, "", 42, 16, 222, 34, 20, print.Art.Title, print.Ink("FFF0CD"),
                TextAnchor.MiddleLeft);
            _activity = print.Label(info, "", 42, -13, 222, 32, 18, print.Art.Text, print.Ink("C7DECF"),
                TextAnchor.MiddleLeft);
        }

        public int Contacts { get; private set; }
        public int Groups => _groups;
        public float PartnerOffset => _partner.Offset;

        public void Point(float heading, Vector3 ally, bool isSent, Vector3 post, bool isLeaving, Vector3 exit)
        {
            _heading = heading;
            _scale.Turn(heading);
            _groups = 0;
            Contacts = 0;
            _partnerAngle = GetBearing(ally);
            _partnerRise = ally.y;

            for (int i = 0; i < _directions.Length; i++)
            {
                float angle = Mathf.DeltaAngle(heading, i * 45);
                Text label = _directions[i];
                bool isInside = Mathf.Abs(angle) < BearingStrip.Limit;

                if (label.gameObject.activeSelf != isInside)
                {
                    label.gameObject.SetActive(isInside);
                }

                if (isInside)
                {
                    label.rectTransform.anchoredPosition = new Vector2(angle * BearingStrip.Unit, 28);
                    Color ink = label.color;
                    ink.a = Mathf.Clamp01((BearingStrip.Limit - Mathf.Abs(angle)) / 9);
                    label.color = ink;
                }
            }

            _goal = null;

            if (isLeaving)
            {
                _goal = _exit;
                _destination = GetBearing(exit);
                _elevation = exit.y;
                _post.Hide();
            }
            else if (isSent)
            {
                _goal = _post;
                _destination = GetBearing(post);
                _elevation = post.y;
                _exit.Hide();
            }
            else
            {
                _post.Hide();
                _exit.Hide();
            }
        }

        public void PlaceThreat(Vector3 offset, bool isPreparing)
        {
            float angle = GetBearing(offset);

            for (int i = 0; i < _groups; i++)
            {
                if (GetGap(angle, _offsets[i].x) < GroupWidth)
                {
                    _sizes[i]++;
                    Contacts++;
                    _warnings[i] |= isPreparing;

                    if (offset.sqrMagnitude < _offsets[i].z)
                    {
                        _offsets[i] = new Vector3(angle, offset.y, offset.sqrMagnitude);
                    }

                    return;
                }
            }

            if (_groups == _enemies.Length)
            {
                return;
            }

            _offsets[_groups] = new Vector3(angle, offset.y, offset.sqrMagnitude);
            _sizes[_groups] = 1;
            _warnings[_groups] = isPreparing;
            _groups++;
            Contacts++;
        }

        public void ShowBearings()
        {
            float shift = 0;

            for (int i = 0; i < _groups; i++)
            {
                Vector3 point = _offsets[i];
                _enemies[i].Place(point.x, point.y, _sizes[i], _warnings[i]);

                if (GetGap(_partnerAngle, point.x) < 8.6f)
                {
                    shift = -33;
                }
            }

            _partner.Place(_partnerAngle, _partnerRise, shift: shift);

            if (_goal != null)
            {
                float offset = 0;

                if (shift < 0 && GetGap(_destination, _partnerAngle) < 9)
                {
                    offset = -33;
                }

                _goal.Place(_destination, _elevation, shift: offset);
            }

            for (int i = _groups; i < _previous; i++)
            {
                _enemies[i].Hide();
            }

            _previous = _groups;
        }

        public void ShowPartner(string health, string action, bool isHurt)
        {
            _vitals.text = health;
            _activity.text = action;
            _badge.color = new Color(.39f, .95f, .808f);

            if (isHurt)
            {
                _badge.color = new Color(1, .43f, .3f);
            }

            _partner.SetPaw(_badge.color);
        }

        private float GetGap(float first, float second)
        {
            const float Limit = BearingStrip.Limit;
            return Mathf.Abs(Mathf.Clamp(first, -Limit, Limit) - Mathf.Clamp(second, -Limit, Limit));
        }

        private float GetBearing(Vector3 offset)
        {
            float yaw = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(_heading, yaw);
        }
    }
}
