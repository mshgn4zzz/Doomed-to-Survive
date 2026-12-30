using Landing.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class PackView
    {
        private readonly Stationery _pen;
        private readonly MenuTap _own;
        private readonly MenuTap _partner;
        private readonly MenuTap _use;
        private readonly MenuTap _pass;
        private readonly MenuTap _add;
        private readonly MenuTap _subtract;
        private readonly Text _packed;
        private readonly MenuTap[] _slots;
        private readonly Text[] _sizes;
        private readonly Image[] _items;
        private readonly Text _selected;
        private readonly Text _detail;
        private readonly Text _near;
        private readonly CraftLine[] _recipes;
        private readonly MenuTap[] _tabs = new MenuTap[2];
        private readonly RectTransform[] _sections = new RectTransform[2];

        public PackView(Stationery pen, Transform page, Workshop workshop)
        {
            _pen = pen;
            int count = System.Enum.GetValues(typeof(Item)).Length;
            _slots = new MenuTap[count];
            _sizes = new Text[count];
            _items = new Image[count];
            _recipes = new CraftLine[workshop.Recipes.Count];
            _own = pen.Command(page, BookAction.Owner, 0, "Мои вещи", -425, 275, 231, 69, "Brush", 24);
            _partner = pen.Command(page, BookAction.Owner, 1, "Вещи Милы", -187, 275, 241, 69, "Brush", 24);
            State = new BookState(pen, page, -314, 203);

            for (int i = 0; i < _slots.Length; i++)
            {
                int row = i / 5;
                int column = i % 5;
                float x = -520 + column * 103;
                float y = 102 - row * 84;
                MenuTap button = pen.Command(page, BookAction.Select, i, "", x, y, 102, 82, "Tape", 0, .28f);
                _items[i] = pen.Icon(button.Anchor, "Item" + i, -6, 6, 62);
                _sizes[i] = pen.Print.Label(button.Anchor, "", 24, -23, 45, 28, 18, pen.Art.Title, pen.Ink,
                    TextAnchor.MiddleRight);
                _slots[i] = button;
            }

            _selected = pen.Title(page, "", -429, -215, 277, 22);
            _subtract = pen.Command(page, BookAction.Pack, 0, "−", -259, -214, 51, 43, "Brush", 24);
            _add = pen.Command(page, BookAction.Pack, 1, "+", -88, -214, 51, 43, "Teal", 22);
            _packed = pen.Print.Label(page, "", -174, -215, 123, 43, 17, pen.Art.Title, pen.Red);
            _detail = pen.Write(page, "", -315, -254, 500, 61, 19, pen.Ink);
            _use = pen.Command(page, BookAction.Use, 0, "Использовать", -448, -313, 246, 59, "Teal", 20);
            _pass = pen.Command(page, BookAction.Trade, 0, "Передать", -186, -313, 252, 59, "Brush", 20);

            pen.Title(page, "Мастерская", 307, 275, 478, 32);
            pen.Icon(page, "Craft", 406, 270, 52);
            string[] headings = { "В дорогу", "В бой" };

            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i] = pen.Command(page, BookAction.Section, i, headings[i], 191 + i * 251, 198, 245,
                    57, "Brush", 21);
                _sections[i] = pen.Print.Place(page, headings[i], 316, 0, 538, 558);
            }

            int[] rows = new int[_sections.Length];

            for (int i = 0; i < _recipes.Length; i++)
            {
                int section = GetSection(workshop.Recipes[i].Result);
                int row = rows[section]++;
                _recipes[i] = new CraftLine(pen, _sections[section], 0, 122 - row * 74, i);
            }

            ShowSection(0);
            _near = pen.Write(page, "", 312, -322, 480, 47, 17, pen.Red);
        }

        public BookState State { get; }
        public int SlotCount => _slots.Length;

        public void ShowSection(int index)
        {
            for (int i = 0; i < _sections.Length; i++)
            {
                _sections[i].gameObject.SetActive(i == index);
                string color = "Brush";

                if (i == index)
                {
                    color = "Teal";
                }

                _tabs[i].SetStyle(_pen.Art.Get(color));
            }
        }

        public void ShowOwner(bool isMila, bool isNear)
        {
            _own.SetStyle(_pen.Art.Get("Red"));
            _partner.SetStyle(_pen.Art.Get("Brush"));
            _pass.SetCaption("Отдать Миле");
            _use.SetCaption("Использовать");
            _near.text = "Мила рядом. Можно обменяться вещами";

            if (isMila)
            {
                _own.SetStyle(_pen.Art.Get("Brush"));
                _partner.SetStyle(_pen.Art.Get("Red"));
                _use.SetCaption("Для Милы");
                _pass.SetCaption("Взять себе");
            }

            if (isNear == false)
            {
                _near.text = "Для обмена подойди к Миле или позови её";
            }
        }

        public void ShowSlot(int index, int amount, int packed, bool isSelected)
        {
            MenuTap slot = _slots[index];
            _items[index].color = Color.white;
            _sizes[index].color = _pen.Ink;
            _sizes[index].text = amount.ToString();
            slot.SetStyle(_pen.Art.Get("Tape"));
            slot.SetIntensity(.52f);

            if (amount == 0)
            {
                _items[index].color = new Color(.48f, .42f, .38f, .32f);
                _sizes[index].text = "";
                slot.SetIntensity(.13f);
            }

            if (isSelected)
            {
                _sizes[index].color = _pen.White;
                slot.SetStyle(_pen.Art.Get("Teal"));
                slot.SetIntensity(1);
            }

            if (packed > 0)
            {
                _sizes[index].color = _pen.White;
                _sizes[index].text = "×" + packed;
                slot.SetStyle(_pen.Art.Get("Red"));
                slot.SetIntensity(.9f);

                if (isSelected)
                {
                    slot.SetStyle(_pen.Art.Get("Teal"));
                    slot.SetIntensity(1);
                }
            }
        }

        public void ShowPacket(int amount, int packed, int kinds, bool isMila)
        {
            _packed.text = "В стопку";
            _subtract.SetIntensity(.32f);
            _add.SetIntensity(.34f);
            if (packed < amount)
            {
                _add.SetIntensity(1);
            }

            if (packed > 0)
            {
                _packed.text = "В стопке " + packed;
                _subtract.SetIntensity(1);
            }

            if (kinds == 0)
            {
                return;
            }

            _use.SetCaption("Разобрать");
            _use.SetIntensity(1);
            string caption = "Отдать стопку";

            if (isMila)
            {
                caption = "Забрать стопку";
            }

            if (kinds == 1)
            {
                caption = "Передать";
            }

            _pass.SetCaption(caption);
            _near.text = "Позиций в стопке   " + kinds + "    ·    Количество указано на вещах";
        }

        public void ShowSelection(string label, string description, bool isUsable, bool isTradeable)
        {
            _selected.text = label;
            _detail.text = description;
            _use.SetIntensity(.51f);
            _pass.SetIntensity(.51f);

            if (isUsable)
            {
                _use.SetIntensity(1);
            }

            if (isTradeable)
            {
                _pass.SetIntensity(1);
            }
        }

        public void ShowRecipe(int index, int icon, string label, string cost, bool isAvailable)
        {
            _recipes[index].Show(icon, label, cost, isAvailable);
        }

        private int GetSection(Item item)
        {
            switch (item)
            {
                case Item.Medkit:
                case Item.Dressing:
                case Item.Rattle:
                case Item.PistolRounds:
                case Item.RifleRounds:
                case Item.Shells:
                    return 1;

                default:
                    return 0;
            }
        }
    }
}
