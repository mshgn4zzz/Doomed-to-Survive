using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class PartnerView
    {
        private readonly Stationery _pen;
        private readonly MenuTap[] _orders = new MenuTap[3];
        private readonly MenuTap _fire;
        private readonly Image _portrait;
        private readonly Text _position;
        private readonly Text _current;
        private readonly Text _pocket;
        private readonly Text _mag;

        public PartnerView(Stationery pen, Transform page)
        {
            _pen = pen;
            pen.Title(page, "Мила", -281, 269, 414, 41);
            _position = pen.Print.Label(page, "", -202, 277, 261, 61, 20, pen.Art.Mono, pen.Red,
                TextAnchor.MiddleRight);
            pen.Print.Picture(page, "Teal", -443, 20, 271, 237).rectTransform.localRotation =
                Quaternion.Euler(0, 0, -13);
            _portrait = pen.Print.Picture(page, "Smile", -441, 12, 237, 422);
            _portrait.preserveAspect = true;
            pen.Write(page, "СЕЙЧАС", -171, 183, 199, 31, 16, pen.Faint);
            _current = pen.Title(page, "", -170, 140, 212, 24);
            _mag = pen.Write(page, "", -173, 65, 202, 80, 19, pen.Ink);
            pen.Command(page, BookAction.FirstAid, 1, "Помочь Миле", -171, -9, 243, 61, "Teal", 20);
            pen.Command(page, BookAction.FirstAid, 0, "Позвать на помощь", -171, -78, 243, 61, "Brush", 19);
            pen.Command(page, BookAction.Owner, 1, "Открыть сумку", -171, -146, 243, 61, "Brush", 19);
            State = new BookState(pen, page, -313, -253);

            pen.Title(page, "Держимся вместе", 312, 272, 488, 33);
            string[] titles = { "Ищи вещи", "За мной", "Стой здесь" };

            for (int i = 0; i < _orders.Length; i++)
            {
                _orders[i] = pen.Command(page, BookAction.Order, i, titles[i], 145 + i * 169, 191,
                    177, 64, "Brush", 18);
            }

            _fire = pen.Command(page, BookAction.Fire, 0, "Не стрелять", 312, 120, 472, 61, "Teal", 20);
            pen.Write(page, "G   Идти или взять вещь      X   За мной / стой", 310, 63, 485, 42, 18, pen.Ink);
            pen.Write(page, "У МИЛЫ С СОБОЙ", 310, -13, 468, 43, 16, pen.Faint);
            _pocket = pen.Write(page, "", 310, -91, 488, 111, 22, pen.Teal);
            pen.Print.Picture(page, "Tape", 310, -223, 527, 129);
            pen.Write(page, "Подойди и нажми F,\nчтобы поговорить с Милой.", 310, -221, 464, 87, 22, pen.Ink);
        }

        public BookState State { get; }

        public void Show(string frame, string position, string plan, string equipment, string supplies)
        {
            _portrait.sprite = _pen.Art.Get(frame);
            _position.text = position;
            _current.text = plan;
            _mag.text = equipment;
            _pocket.text = supplies;
        }

        public void ShowOrders(int selected, string fire)
        {
            for (int i = 0; i < _orders.Length; i++)
            {
                string key = "Brush";

                if (i == selected)
                {
                    key = "Red";
                }

                _orders[i].SetStyle(_pen.Art.Get(key));
            }

            _fire.SetCaption(fire);
        }
    }
}
