using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class CompassView
    {
        private const float OuterRadius = 54;
        private readonly RectTransform _north;
        private readonly RectTransform _pointer;
        private readonly RectTransform _partner;
        private readonly RectTransform _post;
        private readonly RectTransform _exit;
        private readonly RectTransform[] _enemies = new RectTransform[12];
        private readonly RectTransform[] _stops = new RectTransform[5];
        private readonly Vector3[] _locations =
        {
            new Vector3(-4.25f, 0, -9.24f),
            new Vector3(4.25f, 0, -9.24f),
            new Vector3(2.4f, 0, -4.46f),
            new Vector3(-2.91f, 0, -13.84f),
            new Vector3(2.76f, 0, -13.75f)
        };
        private readonly Text _vitals;
        private readonly Text _activity;
        private readonly Image _badge;

        public CompassView(PrintView print, Transform parent)
        {
            RectTransform anchor = print.Place(parent, "Bearings", 110, -125, 196, 209, 0, 1);
            print.Picture(anchor, "Dial", 0, 16, 179, 218);
            _north = print.Label(anchor, "С", 0, 58, 24, 21, 14, print.Art.Title, print.Ink("F4D494")).rectTransform;
            string[] icons = { "Craft", "Bag", "Watch", "Pulse", "Rest" };

            for (int i = 0; i < _stops.Length; i++)
            {
                Image item = print.Picture(anchor, icons[i], 0, 0, 15, 15);
                item.color = new Color(.91f, .85f, .61f, .78f);
                _stops[i] = item.rectTransform;
            }

            for (int i = 0; i < _enemies.Length; i++)
            {
                Text enemy = print.Label(anchor, "×", 0, 0, 19, 20, 24, print.Art.Title, print.Ink("FA7754"));
                _enemies[i] = enemy.rectTransform;
                _enemies[i].gameObject.SetActive(false);
            }

            _post = print.Label(anchor, "+", 0, 0, 21, 21, 19, print.Art.Title, print.Ink("F3CC67")).rectTransform;
            _exit = print.Label(anchor, "Л", 0, 0, 26, 29, 22, print.Art.Title, print.Ink("92FCAE")).rectTransform;
            _exit.gameObject.SetActive(false);
            _partner = print.Picture(anchor, "Paw", 0, 0, 19, 19).rectTransform;
            _partner.GetComponent<Image>().color = print.Ink("55EAC1");
            _pointer = print.Label(anchor, "▲", 0, 0, 20, 24, 17, print.Art.Mono, Color.white).rectTransform;
            print.Picture(anchor, "Brush", 200, 15, 286, 96);
            _badge = print.Picture(anchor, "Paw", 103, 23, 35, 34);
            _vitals = print.Label(anchor, "", 212, 30, 190, 36, 19, print.Art.Title, print.Ink("FFF0CD"),
                TextAnchor.MiddleLeft);
            _activity = print.Label(anchor, "", 209, -1, 232, 34, 18, print.Art.Text, print.Ink("C7DECF"),
                TextAnchor.MiddleLeft);
        }

        public void Point(Vector3 origin, float heading, Vector3 ally, bool isSent, Vector3 post)
        {
            Vector3 local = Quaternion.Euler(0, -heading, 0) * Vector3.forward;
            _north.anchoredPosition = new Vector2(local.x, local.z) * 62;
            _pointer.anchoredPosition = new Vector2(0, 1);
            _partner.anchoredPosition = Project(ally - origin, heading, true);

            if (_post.gameObject.activeSelf != isSent)
            {
                _post.gameObject.SetActive(isSent);
            }

            if (isSent)
            {
                _post.anchoredPosition = Project(post - origin, heading, true);
            }

            for (int i = 0; i < _stops.Length; i++)
            {
                _stops[i].anchoredPosition = Project(_locations[i] - origin, heading, false);
            }
        }

        public void ShowExit(bool isActive, Vector3 offset, float angle)
        {
            if (_exit.gameObject.activeSelf != isActive)
            {
                _exit.gameObject.SetActive(isActive);
            }

            if (isActive)
            {
                _exit.anchoredPosition = Project(offset, angle, true);
            }
        }

        public void PlaceThreat(int index, Vector3 offset, float angle)
        {
            if (index >= _enemies.Length)
            {
                return;
            }

            RectTransform marker = _enemies[index];
            marker.gameObject.SetActive(true);
            marker.anchoredPosition = Project(offset, angle, true);
        }

        public void HideThreats(int start)
        {
            for (int i = start; i < _enemies.Length; i++)
            {
                if (_enemies[i].gameObject.activeSelf)
                {
                    _enemies[i].gameObject.SetActive(false);
                }
            }
        }

        public void ShowPartner(string health, string action, bool isHurt)
        {
            _vitals.text = health;
            _activity.text = action;
            _badge.color = Color.white;

            if (isHurt)
            {
                _badge.color = new Color(1, .34f, .27f);
            }
        }

        private Vector2 Project(Vector3 displacement, float heading, bool isEdge)
        {
            Vector3 local = Quaternion.Euler(0, -heading, 0) * displacement;
            Vector2 location = new Vector2(local.x, local.z) * 4.1f;

            if (location.magnitude > OuterRadius && isEdge == false)
            {
                return new Vector2(-4500, -2500);
            }

            return Vector2.ClampMagnitude(location, OuterRadius);
        }
    }
}
