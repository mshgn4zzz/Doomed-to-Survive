using Landing.Behaviour;
using Landing.Combat;
using Landing.Survival;

namespace Landing.Application
{
    public class FieldNames
    {
        private readonly string[] _items =
        {
            "Тушёнка", "Чистая вода", "Бинт", "Аптечка", "Ткань", "Металл", "Изолента", "Спальник",
            "Пистолетные", "Винтовочные", "Дробь", "Фильтр", "Сгущёнка", "Сырая вода", "Таблетки", "Фонарик",
            "Похлёбка", "Сладкое молоко", "Тугая повязка", "Шумовая банка"
        };

        private readonly string[] _descriptions =
        {
            "Сытный ужин. Еда +48",
            "Бутылка из столовой. Вода +46",
            "Останавливает кровь. Здоровье +32",
            "Снимает отравление и кровотечение. Здоровье +75",
            "На бинты, фильтр или спальник",
            "На фильтр, приманку или боеприпасы",
            "Скрепить повязку, спальник, приманку или патроны",
            "Сон вдали от врагов. Уходит 10 еды и 14 воды",
            "Патроны для пистолета. У Милы такой же калибр",
            "Патроны для карабина",
            "Для помпового ружья. Заряжается по одному",
            "Картридж для двух фляг сырой воды",
            "Еда +28, вода +8",
            "Из стояка. Очистите через фильтр",
            "Помогают при отравлении",
            "Карманный фонарь. Включается клавишей T",
            "Еда +28, вода +19. Из банки выходит две порции",
            "Еда +14, вода +24, выносливость +24",
            "Здоровье +18. Остановит кровь и сдержит ещё одно кровотечение за 75 с",
            "N   Бросить. Отвлечёт тварей, пока вы в укрытии"
        };

        private readonly string[] _weapons = { "Пистолет", "Карабин", "Помпа", "Нож", "Топор", "Труба" };
        private readonly string[] _modes = { "ОДИНАРНЫЙ", "АВТО", "ДРОБЬ", "БЫСТРЫЙ", "РУБЯЩИЙ", "УДАРНЫЙ" };
        private readonly string[] _activities =
        {
            "Осматривается", "Идёт за вами", "На месте", "Ищет припасы", "Переводит дух",
            "Спешит помочь", "Несёт патроны", "Поднимает вас", "Нужна помощь", "Ведёт бой",
            "Ищет укрытие", "Перезаряжается", "Отходит", "Идёт к метке", "Отдыхает", "Несёт припасы",
            "Ищет патроны", "Рядом с вами", "За вещами"
        };

        public string Describe(Item item)
        {
            return _descriptions[(int)item];
        }

        public string GetName(Item item)
        {
            return _items[(int)item];
        }

        public string GetName(WeaponId slot)
        {
            return _weapons[(int)slot];
        }

        public string GetMode(WeaponId slot)
        {
            return _modes[(int)slot];
        }

        public string GetName(Plan activity)
        {
            return _activities[(int)activity];
        }

        public string GetName(Breed enemy)
        {
            if (enemy == Breed.Porter)
            {
                return "Грузчик";
            }

            return "Глотка";
        }

        public string Explain(TransferResult result)
        {
            switch (result)
            {
                case TransferResult.TooFar:
                    return "Подойдите к Миле поближе";

                case TransferResult.LastWeapon:
                    return "Оставь себе хотя бы одно оружие";

                case TransferResult.Busy:
                    return "Сначала закончите текущее действие";

                case TransferResult.Down:
                    return "Сначала нужна помощь";

                case TransferResult.Missing:
                    return "Нет в вещмешке";

                case TransferResult.Unsafe:
                    return "Рядом твари. Спать опасно";

                case TransferResult.NotNeeded:
                    return "Сейчас не пригодится";

                default:
                    return "Готово";
            }
        }
    }
}
