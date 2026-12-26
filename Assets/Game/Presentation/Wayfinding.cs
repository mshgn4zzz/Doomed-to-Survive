using Landing.Application;
using Landing.Combat;
using Landing.Survival;
using Landing.World;
using UnityEngine;

namespace Landing.Presentation
{
    public class Wayfinding
    {
        private readonly PrintView _print;
        private readonly ArtLibrary _art;
        private readonly FieldNames _names;
        private readonly Transform _root;
        private readonly Color _enamel = new Color(.997f, .911f, .735f);
        private readonly Color _ink = new Color(.117f, .161f, .161f);

        public Wayfinding(PrintView print, FieldNames names)
        {
            _print = print;
            _art = print.Art;
            _names = names;
            _root = new GameObject("Wayfinding • hand painted").transform;
        }

        public void Hang()
        {
            Ribbon("I    /    Т И Р", new Vector3(-11.45f, 3.346f, -2.012f), 5.18f);
            Ribbon("II    /    С Х В А Т К А", new Vector3(0, 3.346f, -2.012f), 5.18f);
            Ribbon("III    /    П О Л О С А", new Vector3(11.45f, 3.346f, -2.012f), 5.18f);
            Ribbon("П Л О Щ А Д К А    №  9", new Vector3(0, 2.98f, -14.85f), 3.87f, 180);
            Ribbon("О Р У Ж Е Й Н А Я", new Vector3(-4.726f, 2.31f, -9.24f), 3.28f, -90);
            Ribbon("С Н А Б Ж Е Н И Е", new Vector3(4.726f, 2.31f, -9.24f), 3.28f, 90);
            Ribbon("О Т Д Ы Х", new Vector3(2.79f, 1.94f, -14.86f), 1.9f, 180);
            Ribbon("М Е Д П У Н К Т", new Vector3(-2.919f, 1.94f, -14.86f), 2.26f, 180);
            Stripe("ВЫЗОВ    /    F", new Vector3(2.4f, .67f, -4.74f), 1.19f, "Tape");
            Stripe("←   ОРУЖИЕ", new Vector3(-4.26f, .49f, -5.976f), .917f, "Tape", 180);
            Stripe("ПРИПАСЫ   →", new Vector3(4.26f, .49f, -5.976f), .917f, "Tape", 180);
            Stripe("05  М", new Vector3(-14.45f, .62f, -3.742f), 1.56f, "Tape");
            Stripe("10  М", new Vector3(-11.45f, .62f, -3.742f), 1.56f, "Tape");
            Stripe("20  М", new Vector3(-8.45f, .62f, -3.742f), 1.56f, "Tape");
            Stripe("ПРИСЯДЬ    /    CTRL", new Vector3(13.65f, 1.52f, 1.263f), 2.14f, "Red");
            Stripe("БЕГ    /    SHIFT", new Vector3(8.65f, .093f, .057f), .98f, "Red");
            Stripe("НАКЛОН    /    Q   E", new Vector3(14.39f, 1.77f, 7.116f), 2.37f, "Red");
            Poster("Warning", new Vector3(-5.663f, 1.615f, 4.12f), 1.43f, -90);
            Poster("Runner", new Vector3(5.665f, 1.59f, 4.12f), 1.58f, 90);
            Poster("Runner", new Vector3(6.008f, 1.64f, 8.53f), 1.61f, -90);
            Poster("Worker", new Vector3(-6.017f, 1.645f, 7.2f), 1.62f, 90);
            Poster("Worker", new Vector3(-5.15f, 1.82f, -14.861f), 2.15f, 180);
            Poster("Warning", new Vector3(5.15f, 1.82f, -14.861f), 2.15f, 180);
            Poster("Warning", new Vector3(.579f, 1.26f, 10.461f), 1.24f, 90);
            Item[] items = { Item.Stew, Item.Water, Item.Cloth, Item.Scrap, Item.Tape, Item.Bandage };

            for (int i = 0; i < 6; i++)
            {
                float z = -6.62f - 1.047f * i;
                string title = (i + 1) + "   " + _names.GetName((WeaponId)i).ToUpperInvariant();
                Stripe(title, new Vector3(-3.663f, .451f, z), .91f, "Tape", -90);
                string stock = _names.GetName(items[i]).ToUpperInvariant();
                Stripe(stock, new Vector3(3.663f, .451f, z), .91f, "Tape", 90);
            }
        }

        private RectTransform Create(Vector3 at, float width, float height, float angle)
        {
            var anchor = new GameObject("Notice", typeof(RectTransform), typeof(Canvas));
            var surface = anchor.GetComponent<Canvas>();
            surface.renderMode = RenderMode.WorldSpace;
            surface.worldCamera = Camera.main;
            var rect = anchor.GetComponent<RectTransform>();
            rect.SetParent(_root, false);
            rect.position = at;
            rect.rotation = Quaternion.Euler(0, angle, 0);
            rect.sizeDelta = new Vector2(width * 200, height * 200);
            rect.localScale = Vector3.one * .005f;
            return rect;
        }

        private void Ribbon(string caption, Vector3 at, float width, float angle = 0)
        {
            float height = width * .179f;
            RectTransform anchor = Create(at, width, height, angle);
            float w = anchor.sizeDelta.x;
            float h = anchor.sizeDelta.y;
            _print.Picture(anchor, "Plate", 0, 0, w, h);
            _print.Label(anchor, caption, 0, 0, w * .839f, h, Mathf.RoundToInt(h * .348f), _art.Title, _enamel);
        }

        private void Stripe(string caption, Vector3 at, float width, string tape, float angle = 0)
        {
            RectTransform anchor = Create(at, width, width * .228f, angle);
            float w = anchor.sizeDelta.x;
            float h = anchor.sizeDelta.y;
            _print.Picture(anchor, tape, 0, 0, w, h);
            Color ink = _ink;

            if (tape == "Red")
            {
                ink = _enamel;
            }

            _print.Label(anchor, caption, 0, 0, w * .87f, h, Mathf.RoundToInt(h * .328f), _art.Narrow, ink);
        }

        private void Poster(string key, Vector3 at, float height, float angle)
        {
            RectTransform anchor = Create(at, height * .828f, height, angle);
            _print.Picture(anchor, key, 0, 0, anchor.sizeDelta.x, anchor.sizeDelta.y);
        }
    }
}
