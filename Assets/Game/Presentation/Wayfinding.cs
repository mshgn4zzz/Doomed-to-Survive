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
        private readonly Color _enamel = new Color(.817f, .8f, .693f);

        public Wayfinding(PrintView print, FieldNames names)
        {
            _print = print;
            _art = print.Art;
            _names = names;
            _root = new GameObject("Enamel signs").transform;
        }

        public void Hang()
        {
            Ribbon("I    •    Т И Р", new Vector3(-11.45f, 3.346f, -2.012f), 5.18f);
            Ribbon("II    •    С Х В А Т К А", new Vector3(0, 3.346f, -2.012f), 5.18f);
            Ribbon("III    •    П О Л О С А", new Vector3(11.45f, 3.346f, -2.012f), 5.18f);
            Ribbon("П Л О Щ А Д К А    №  9", new Vector3(0, 2.98f, -14.83f), 3.87f, 180);
            Ribbon("П О Д Ъ Е З Д    9", new Vector3(-11.45f, 2.623f, -15.206f), 1.977f, 180);
            Ribbon("О Р У Ж Е Й Н А Я", new Vector3(-4.726f, 2.31f, -9.24f), 3.28f, -90);
            Ribbon("С Н А Б Ж Е Н И Е", new Vector3(4.726f, 2.31f, -9.24f), 3.28f, 90);
            Ribbon("О Т Д Ы Х", new Vector3(2.79f, 1.94f, -14.83f), 1.9f, 180);
            Ribbon("М Е Д П У Н К Т", new Vector3(-2.919f, 1.94f, -14.83f), 2.26f, 180);
            Ribbon("Э Т А Ж    9", new Vector3(11.424f, 2.706f, -13.598f), 2.26f, 90);
            Stripe("Б А Л К О Н", new Vector3(7.46f, 2.488f, -15.148f), 1.338f, 180);
            Stripe("Б А Л К О Н", new Vector3(14.02f, 2.488f, -14.936f), 1.338f, 180);
            Stripe("Б А Л К О Н", new Vector3(2.731f, 1.359f, -14.762f), 1.382f, 180);
            Stripe("П О Д Ъ Е З Д    9", new Vector3(-2.731f, 1.359f, -14.762f), 1.382f, 180);
            Stripe("СВЕТ   /   F", new Vector3(13.383f, 1.768f, -12.166f), .827f);
            Stripe("ВЫЗОВ    /    F", new Vector3(2.4f, .65f, -4.794f), 1.19f);
            Stripe("←   ОРУЖИЕ", new Vector3(-4.26f, .49f, -5.976f), .917f, 180);
            Stripe("ПРИПАСЫ   →", new Vector3(4.26f, .49f, -5.976f), .917f, 180);
            Stripe("05  М", new Vector3(-14.45f, .621f, -3.762f), 1.56f);
            Stripe("10  М", new Vector3(-11.45f, .621f, -3.762f), 1.56f);
            Stripe("20  М", new Vector3(-8.45f, .621f, -3.762f), 1.56f);
            Stripe("ПРИСЯДЬ    /    CTRL", new Vector3(13.65f, 1.52f, 1.223f), 2.14f);
            Stripe("БЕГ    /    SHIFT", new Vector3(8.65f, .095f, .037f), .776f);
            Stripe("НАКЛОН    /    Q   E", new Vector3(14.39f, 1.771f, 7.09f), 2.37f);

            Item[] items = { Item.Stew, Item.Water, Item.Cloth, Item.Scrap, Item.Tape, Item.Bandage };

            for (int i = 0; i < 6; i++)
            {
                float z = -6.62f - 1.047f * i;
                string title = (i + 1) + "   " + _names.GetName((WeaponId)i).ToUpperInvariant();
                Stripe(title, new Vector3(-3.631f, .453f, z), .903f, -90);
                string stock = _names.GetName(items[i]).ToUpperInvariant();
                Stripe(stock, new Vector3(3.631f, .453f, z), .903f, 90);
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
            _print.Label(anchor, caption, 0, 0, w * .839f, h, Mathf.RoundToInt(h * .348f), _art.Title, _enamel);
        }

        private void Stripe(string caption, Vector3 at, float width, float angle = 0)
        {
            RectTransform anchor = Create(at, width, width * .228f, angle);
            float w = anchor.sizeDelta.x;
            float h = anchor.sizeDelta.y;
            _print.Label(anchor, caption, 0, 0, w * .87f, h, Mathf.RoundToInt(h * .348f), _art.Narrow, _enamel);
        }
    }
}
