using System.Collections.Generic;
using Landing.Application;
using Landing.Survival;
using Landing.World;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class UseView
    {
        private readonly Dictionary<Item, Sprite[]> _frames = new Dictionary<Item, Sprite[]>();
        private readonly Sprite[] _assistance;
        private readonly Image _hands;
        private readonly RectTransform _root;
        private readonly RectTransform _weapon;
        private readonly PlayerSight _sight;
        private readonly PlayerMotor _motor;
        private float _lower;

        public UseView(PrintView print, RectTransform root, RectTransform weapon, PlayerSight sight, PlayerMotor motor)
        {
            _sight = sight;
            _motor = motor;
            _root = root;
            _weapon = weapon;
            _frames[Item.Water] = Read(print.Art, "Sip");
            _frames[Item.Bandage] = Read(print.Art, "Dress");
            _frames[Item.Stew] = Read(print.Art, "Ration");
            _frames[Item.Milk] = Read(print.Art, "MilkTin");
            _frames[Item.Tablets] = Read(print.Art, "Capsule");
            _frames[Item.Medkit] = Read(print.Art, "Case");
            _frames[Item.Bedroll] = Read(print.Art, "Roll");
            _frames[Item.Lamp] = Read(print.Art, "Flashlight");
            _assistance = Read(print.Art, "Outreach");
            _hands = print.Picture(_root, "Sip1", 0, 0, 1, 1, .5f, 0);
            _hands.name = "Hands";
            _hands.rectTransform.pivot = new Vector2(.5f, 0);
            _hands.color = new Color(.93f, .898f, .893f);
            _hands.enabled = false;
        }

        public string CurrentFrame { get; private set; }

        public void Show(ItemUse use, float phase, Item item, bool isLampOn, float dt)
        {
            bool isHelping = false;

            if (use.IsActive)
            {
                phase = use.Phase;
                item = use.Item;
                isHelping = use.IsHelping;
            }

            bool isActive = phase > 0;
            float hide = 0;

            if (isActive)
            {
                hide = Mathf.Min(Ease(phase, 0, .138f), 1 - Ease(phase, .9f, 1));
            }

            _lower = Mathf.MoveTowards(_lower, hide, dt * 13);
            _weapon.anchoredPosition = Vector2.down * (_root.rect.height * _lower * .78f);
            _hands.enabled = isActive;

            if (isActive == false)
            {
                CurrentFrame = "";
                return;
            }

            int index = SelectFrame(item, phase);
            Sprite[] cells = _frames[item];

            if (isHelping)
            {
                cells = _assistance;

                if (item == Item.Tablets || item == Item.Medkit && index < 2)
                {
                    cells = _frames[item];
                }
            }
            else if (item == Item.Lamp && use.IsApplied != isLampOn)
            {
                index = 3 - index;
            }

            _hands.sprite = cells[index];
            CurrentFrame = _hands.sprite.name;
            Pose(item, phase, isHelping);
        }

        private Sprite[] Read(ArtLibrary art, string sheet)
        {
            return new[] { art.Get(sheet + "1"), art.Get(sheet + "2"), art.Get(sheet + "3"), art.Get(sheet + "4") };
        }

        private int SelectFrame(Item item, float phase)
        {
            float finish = .723f;

            if (item == Item.Tablets || item == Item.Milk)
            {
                finish = .658f;
            }
            else if (item == Item.Bedroll)
            {
                finish = .62f;
            }

            if (phase >= finish)
            {
                return 3;
            }

            if (phase >= .49f)
            {
                return 2;
            }

            if (phase >= .274f)
            {
                return 1;
            }

            return 0;
        }

        private void Pose(Item item, float phase, bool isHelping)
        {
            float enter = Ease(phase, .068f, .24f);
            float leave = Ease(phase, .778f, .976f);
            float lift = Ease(phase, .38f, .616f) - Ease(phase, .67f, .835f);
            float tension = Mathf.Sin(phase * 16.4f);
            float sway = Mathf.Sin(phase * Mathf.PI * 2);
            float angle = 2.7f * sway + tension * 1.05f;
            float travel = .032f * sway;
            float size = .738f;
            float drop = .083f;

            switch (item)
            {
                case Item.Water:
                case Item.Milk:
                case Item.Stew:
                case Item.Tablets:
                    size += .19f * lift;
                    drop -= .018f * lift;
                    travel -= .039f * lift;
                    angle += 2.4f * lift;
                    break;

                case Item.Bandage:
                case Item.Medkit:
                    size += .034f * tension;
                    travel += .019f * tension;
                    angle -= 2.6f * tension;
                    break;

                case Item.Bedroll:
                    size += .235f * lift;
                    drop += .12f * phase;
                    break;

                case Item.Lamp:
                    size -= .084f;
                    travel += .117f * phase;
                    drop += .047f;
                    break;
            }

            if (isHelping)
            {
                drop += .029f;
                size -= .097f * lift;
            }

            float h = _root.rect.height;
            float width = Mathf.Min(h * size, _root.rect.width * .94f);
            Rect sprite = _hands.sprite.rect;
            float height = width * sprite.height / sprite.width;
            float x = h * travel - _sight.Sway.x * .054f;
            float y = h * (Mathf.Cos(_motor.Phase * 2) * _motor.Energy * .015f + .012f * tension - drop);
            y -= (1 - enter + leave) * height;
            var rect = _hands.rectTransform;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            rect.localRotation = Quaternion.Euler(0, 0, angle - _motor.Tilt * .53f);
        }

        private float Ease(float value, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));
        }
    }
}
