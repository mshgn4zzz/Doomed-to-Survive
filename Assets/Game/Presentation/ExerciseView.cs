using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class ExerciseView
    {
        private readonly Text _record;

        public ExerciseView(Stationery pen, Transform page)
        {
            pen.Title(page, "Памятка", -281, 270, 414, 38);
            pen.Print.Label(page, "УЧАСТОК   09", -171, 272, 204, 39, 21, pen.Art.Mono, pen.Red);
            string[] keys =
            {
                "WASD", "SHIFT", "CTRL", "Q / E", "ПРОБЕЛ", "1—6 / K", "ЛКМ", "ПКМ", "V / СКМ", "R", "H / T",
                "F", "TAB", "C", "X / G", "B / Z", "M", "ALT"
            };
            string[] actions =
            {
                "Движение", "Бег. Расходует силы", "Присесть, удерживая", "Выглянуть из укрытия",
                "Прыжок", "Смена оружия / арсенал", "Огонь или быстрый удар",
                "Прицел или тяжёлый удар", "Оттолкнуть врага", "Перезарядить",
                "Первая помощь / фонарь", "Взять. Для подъёма удерживай", "Вещи, обмен, мастерская",
                "Поговорить с Милой", "За мной / к точке под прицелом", "Разрешить огонь / подсказки",
                "Развернуть карту", "Осмотреться без оружия и HUD"
            };

            for (int i = 0; i < keys.Length; i++)
            {
                float y = 213 - i * 30;
                pen.Print.Label(page, keys[i], -482, y, 122, 34, 20, pen.Art.Mono, pen.Red, TextAnchor.MiddleLeft);
                pen.Write(page, actions[i], -251, y, 379, 34, 19, pen.Ink);
            }

            pen.Title(page, "Испытания", 314, 270, 484, 35);
            string[] tests =
            {
                "Голод и недосып", "Ранить себя", "Нокаут Милы", "Грузчик", "Глотка",
                "Оба врага", "Зачистить и пополнить запасы", "К лифту", "Нокаут игрока",
                "Самострой   ·   3 волны и отход к лифту", "Отравление   ·   таблетки для обоих"
            };

            for (int i = 0; i < tests.Length; i++)
            {
                string brush = "Brush";

                if (i >= 3 && i < 6 || i == 9)
                {
                    brush = "Red";
                }
                else if (i == 6)
                {
                    brush = "Teal";
                }

                pen.Command(page, BookAction.Test, i + 2, "F" + (i + 2) + "     " + tests[i],
                    317, 207 - 44 * i, 507, 45, brush, 18);
            }

            _record = pen.Write(page, "", 319, -291, 483, 82, 17, pen.Teal);
        }

        public void Show(string stats)
        {
            _record.text = stats;
        }
    }
}
