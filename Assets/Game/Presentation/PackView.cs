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
        private readonly MenuTap[] _slots = new MenuTap[16];
        private readonly Text[] _sizes = new Text[16];
        private readonly Image[] _items = new Image[16];
        private readonly Text _selected;
        private readonly Text _detail;
        private readonly Text _near;
        private readonly CraftLine[] _recipes = new CraftLine[8];

        public PackView(Stationery pen, Transform page)
        {
            _pen = pen;
            _own = pen.Command(page, BookAction.Owner, 0, "Мои вещи", -425, 275, 231, 69, "Brush", 24);
            _partner = pen.Command(page, BookAction.Owner, 1, "Вещи Милы", -187, 275, 241, 69, "Brush", 24);
            State = new BookState(pen, page, -314, 203);

            for (int i = 0; i < _slots.Length; i++)
            {
                int row = i / 4;
                int column = i % 4;
                float x = -508 + column * 129;
                float y = 102 - row * 84;
                MenuTap button = pen.Command(page, BookAction.Select, i, "", x, y, 128, 83, "Tape", 0, .28f);
                _items[i] = pen.Icon(button.Anchor, "Item" + i, -10, 4, 69);
                _sizes[i] = pen.Print.Label(button.Anchor, "", 34, -22, 61, 31, 19, pen.Art.Title, pen.Ink);
                _slots[i] = button;
            }

            _selected = pen.Title(page, "", -315, -215, 500, 24);
            _detail = pen.Write(page, "", -315, -254, 500, 61, 19, pen.Ink);
            _use = pen.Command(page, BookAction.Use, 0, "Использовать", -448, -313, 246, 59, "Teal", 20);
            _pass = pen.Command(page, BookAction.Trade, 0, "Передать", -186, -313, 252, 59, "Brush", 20);

            pen.Title(page, "Мастерская", 307, 271, 478, 32);
            pen.Icon(page, "Craft", 406, 270, 52);
            pen.Write(page, "Нажми на доступный рецепт, чтобы собрать", 314, 224, 479, 38, 18, pen.Faint);

            for (int i = 0; i < _recipes.Length; i++)
            {
                _recipes[i] = new CraftLine(pen, page, 316, 163 - i * 60, i);
            }

            _near = pen.Write(page, "", 312, -322, 480, 47, 17, pen.Red);
        }

        public BookState State { get; }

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

        public void ShowSlot(int index, int amount, bool isSelected)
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
    }
}
