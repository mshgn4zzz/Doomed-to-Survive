using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class PauseView
    {
        private readonly Text[] _numbers = new Text[5];
        private readonly MenuTap _hints;

        public PauseView(Stationery pen, Transform page)
        {
            pen.Title(page, "Передышка", -307, 271, 472, 35);
            Image poster = pen.Print.Picture(page, "Runner", -464, 46, 234, 350);
            poster.preserveAspect = true;
            poster.rectTransform.localRotation = Quaternion.Euler(0, 0, 5);
            pen.Title(page, "Площадка\n№ 9", -185, 140, 207, 32);
            pen.Write(page, "Слева — тир. Справа — полоса препятствий.\n\nТварей выпускает пульт у ворот.",
                -189, -14, 202, 210, 19, pen.Ink);
            pen.Command(page, BookAction.Close, 0, "Вернуться", -315, -176, 489, 70, "Teal", 24);
            pen.Command(page, BookAction.Replay, 0, "Повторить вступление", -314, -253, 486, 66, "Brush", 21);
            pen.Write(page, "Повтор начинает тренировку заново", -303, -313, 450, 41, 17, pen.Red);

            pen.Title(page, "Настройки", 312, 272, 486);
            string[] fields = { "Чувствительность", "Угол обзора", "Тряска камеры", "Общая громкость", "Фортепиано" };

            for (int i = 0; i < fields.Length; i++)
            {
                float y = 176 - 73 * i;
                pen.Write(page, fields[i], 211, y, 275, 62, 22, pen.Ink);
                pen.Command(page, BookAction.Decrease, i, "−", 363, y, 53, 51, "Cap", 26);
                _numbers[i] = pen.Print.Label(page, "", 444, y, 99, 58, 22, pen.Art.Mono, pen.Red);
                pen.Command(page, BookAction.Increase, i, "+", 523, y, 53, 51, "Cap", 26);
            }

            _hints = pen.Command(page, BookAction.Hints, 0, "Подсказки", 313, -220, 486, 67, "Teal", 21);
            pen.Command(page, BookAction.Finish, 0, "Завершить игру", 313, -293, 482, 64, "Red", 20);
        }

        public void Show(string sensitivity, string fov, string shake, string volume, string music, string hints)
        {
            _numbers[0].text = sensitivity;
            _numbers[1].text = fov;
            _numbers[2].text = shake;
            _numbers[3].text = volume;
            _numbers[4].text = music;
            _hints.SetCaption(hints);
        }
    }
}
