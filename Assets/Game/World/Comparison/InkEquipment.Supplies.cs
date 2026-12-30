using UnityEngine;

namespace Landing.World
{
    public partial class InkEquipment
    {
        private void RegisterSupplies()
        {
            Sprite bottle = Create("Bottle", new Rect(112, 80, 36, 60), 17, 4);
            Sprite tin = Create("Stew", new Rect(0, 160, 55, 55), 27.5f, 10);
            Sprite lid = Create("Lid", new Rect(60, 160, 52, 31), 26, 17.5f);
            Sprite spoon = Create("Spoon", new Rect(60, 196, 63, 26), 9, 14);
            Sprite pills = Create("Pills", new Rect(129, 164, 50, 43), 25, 21);
            Sprite pad = Create("Dressing", new Rect(132, 211, 40, 37), 20, 18);
            Sprite kit = Create("Medical kit", new Rect(191, 166, 68, 64), 33, 32);
            Sprite open = Create("Open medical kit", new Rect(272, 167, 84, 74), 39, 50);

            Sprite milk = Create("Condensed milk", new Rect(0, 257, 58, 60), 29, 17);
            Sprite tilted = Create("Tilted milk", new Rect(292, 336, 46, 46), 23, 12);
            Sprite roll = Create("Bedroll", new Rect(63, 259, 218, 112), 107, 55);
            Sprite gauze = Create("Rolled gauze", new Rect(290, 260, 74, 76), 34, 36);

            _items.Add("MilkOpen", new InkAttachment(milk, 82, 206, -1, .897f));
            _items.Add("MilkRaise", new InkAttachment(milk, 55, 132, -.7f, .925f));
            _items.Add("MilkTaste", new InkAttachment(tilted, 60, 102, -30, 1.081f));
            _items.Add("KneelRoll", new InkAttachment(roll, 208, 233, 16, .975f));
            _items.Add("Unroll", new InkAttachment(roll, 254, 426, 8, 1.174f));
            _items.Add("Give", new InkAttachment(gauze, 75, 188, -3, .678f));
            _items.Add("Scavenge", new InkAttachment(gauze, 332, 474, -3, .89f));
            _items.Add("Uncap", new InkAttachment(bottle, 69, 185, 7, 1.04f));
            _items.Add("Raise", new InkAttachment(bottle, 46, 132, -18, .99f));
            _items.Add("Drink", new InkAttachment(bottle, 124, 96, 73, 1.164f));
            _items.Add("Swallow", new InkAttachment(bottle, 115, 106, 73, .98f));
            _items.Add("StewOpen", new InkAttachment(tin, 81, 192, 0, .988f));
            _items.Add("StewScoop", new InkAttachment(tin, 84, 195, 0, .96f));
            _items.Add("StewEat", new InkAttachment(tin, 76, 192, 0, .982f));
            _tools.Add("StewOpen", new InkAttachment(lid, 78, 175, 30, 1.009f));
            _tools.Add("StewScoop", new InkAttachment(spoon, 60, 155, -59, .833f));
            _tools.Add("StewEat", new InkAttachment(spoon, 33, 117, -4, .991f));
            _items.Add("CheckPills", new InkAttachment(pills, 33, 161, 11, .934f));
            _items.Add("Dispense", new InkAttachment(pills, 62, 205, 18, .902f));
            _items.Add("Dose", new InkAttachment(pills, 65, 214, 0, .934f));
            _items.Add("AidKit1", new InkAttachment(kit, 103, 189, -3, .979f));
            _items.Add("AidKit2", new InkAttachment(open, 122, 202, 0, 1.025f));
            _items.Add("AidKit3", new InkAttachment(open, 122, 202, 0, 1.073f));
            _tools.Add("AidKit2", new InkAttachment(pad, 94, 182, 18, .935f));
            _tools.Add("AidKit3", new InkAttachment(pad, 60, 113, -21, 1.029f));
        }
    }
}
