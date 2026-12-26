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
        private readonly ThreatBearing[] _targets = new ThreatBearing[Encounter.MaximumEnemies];
        private readonly ThreatBearing[] _stacks = new ThreatBearing[Encounter.MaximumEnemies];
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
        public bool IsDestinationActive { get; private set; }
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

            IsDestinationActive = isLeaving || isSent;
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
            if (Contacts == _targets.Length)
            {
                return;
            }

            float angle = GetBearing(offset);
            int index = Contacts;

            while (index > 0 && _targets[index - 1].Angle > angle)
            {
                _targets[index] = _targets[index - 1];
                index--;
            }

            _targets[index] = new ThreatBearing(angle, offset.y, offset.sqrMagnitude, isPreparing);
            Contacts++;
        }

        public void ShowBearings()
        {
            const float PawGap = 8.6f;
            const float RowHeight = 33;

            GroupThreats();
            float shift = 0;

            for (int i = 0; i < _groups; i++)
            {
                ThreatBearing point = _stacks[i];
                _enemies[i].Place(point.Angle, point.Rise, point.Count, point.IsPreparing);

                if (GetGap(_partnerAngle, point.Angle) < PawGap + GetPadding(point))
                {
                    shift = -RowHeight;
                }
            }

            _partner.Place(_partnerAngle, _partnerRise, shift: shift);

            if (_goal != null)
            {
                float offset = 0;

                if (shift < 0 && GetGap(_destination, _partnerAngle) < 9)
                {
                    offset = -RowHeight;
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

        private void GroupThreats()
        {
            _groups = 0;

            for (int i = 0; i < Contacts; i++)
            {
                ThreatBearing next = _targets[i];

                while (_groups > 0)
                {
                    ThreatBearing left = _stacks[_groups - 1];
                    float space = GroupWidth + GetPadding(left) + GetPadding(next);

                    if (GetGap(left.Angle, next.Angle) >= space)
                    {
                        break;
                    }

                    next = left.Merge(next);
                    _groups--;
                }

                _stacks[_groups] = next;
                _groups++;
            }
        }

        private float GetPadding(ThreatBearing point)
        {
            const float LabelWidth = 3.2f;

            if (point.Count > 1 || Mathf.Abs(point.Rise) > BearingMark.FloorThreshold)
            {
                return LabelWidth;
            }

            return 0;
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
