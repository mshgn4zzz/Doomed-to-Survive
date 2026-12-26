using UnityEngine;
using UnityEngine.UI;

namespace Landing.Presentation
{
    public class BookState
    {
        private readonly Text[] _readings = new Text[5];
        private readonly Color _warning;
        private readonly Color _ink;

        public BookState(Stationery pen, Transform page, float center, float top)
        {
            string[] icons = { "Pulse", "Stamina", "Food", "Water", "Rest" };
            string[] titles = { "Здоровье", "Силы", "Еда", "Вода", "Сон" };
            _warning = pen.Red;
            _ink = pen.Ink;

            for (int i = 0; i < _readings.Length; i++)
            {
                float x = center - 207 + i * 104;
                pen.Icon(page, icons[i], x - 24, top, 32);
                pen.Print.Label(page, titles[i], x, top - 30, 106, 28, 17, pen.Art.Narrow, pen.Faint);
                _readings[i] = pen.Print.Label(page, "", x + 17, top, 55, 39, 23, pen.Art.Title, pen.Ink);
            }
        }

        public void Show(float health, float stamina, float food, float water, float rest)
        {
            Set(0, health);
            Set(1, stamina);
            Set(2, food);
            Set(3, water);
            Set(4, rest);
        }

        private void Set(int index, float amount)
        {
            Text value = _readings[index];
            value.text = Mathf.CeilToInt(amount).ToString();
            value.color = _ink;

            if (amount < 34)
            {
                value.color = _warning;
            }
        }
    }
}
