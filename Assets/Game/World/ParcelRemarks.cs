using Landing.Application;
using Landing.Audio;
using Landing.Combat;
using Landing.Survival;

namespace Landing.World
{
    public class ParcelRemarks
    {
        public string GetReturn(Handover gift)
        {
            if (gift.IsWeapon)
            {
                switch (gift.Weapon.Id)
                {
                    case WeaponId.Pistol:
                        return "Держи. Царапины уже были!";

                    case WeaponId.Carbine:
                        return "Подхвати. Тяжёлый, зараза.";

                    case WeaponId.Pump:
                        return "На. У меня уже плечо ноет.";

                    case WeaponId.Pipe:
                        return "Всё, концерт окончен.";

                    case WeaponId.Knife:
                        return "На, я его вытерла.";

                    default:
                        return "Держи. Поосторожней с ним.";
                }
            }

            if (gift.IsBundle)
            {
                return "А ну, обе руки давай!";
            }

            switch (gift.Item)
            {
                case Item.Water:
                    return "Глоток мне оставь, ладно?";

                case Item.RawWater:
                    return "Сначала через фильтр. Помнишь?";

                case Item.Broth:
                    return "За ручку бери. Горячо!";

                case Item.SweetDrink:
                    return "На. Там на дне всё самое вкусное.";

                case Item.Milk:
                    return "А ложку потом мне дашь?";

                case Item.Stew:
                    return "Разогреем, когда передохнём?";

                case Item.Lamp:
                    return "Держи. Побереги батарейку.";

                case Item.Bandage:
                    return "На, край я уже нашла.";

                case Item.Dressing:
                    return "Сам справишься?";

                case Item.Medkit:
                    return "Если что, позови меня.";

                case Item.Tablets:
                    return "Вот. Я их отдельно положила.";

                case Item.Tape:
                    return "Держи за серединку.";

                case Item.Cloth:
                    return "Держи. Тут чистая сторона.";

                case Item.Scrap:
                    return "Уф. Теперь твоя очередь таскать.";

                case Item.Filter:
                    return "Теперь бы воды найти.";

                case Item.Rattle:
                    return "Тихо. Только не тряси!";

                case Item.Bedroll:
                    return "Спать пойдёшь — я покараулю.";

                case Item.PistolRounds:
                    return "Вот. Прикроешь меня?";

                case Item.RifleRounds:
                    return "Бери. Я их пересчитала.";

                case Item.Shells:
                    return "Вот твои патроны. Гремят жутко.";

                default:
                    return "На, держи.";
            }
        }

        public VoiceTone GetTone(Handover gift)
        {
            if (gift.IsBundle)
            {
                return VoiceTone.Surprised;
            }

            if (gift.IsWeapon)
            {
                return VoiceTone.Plain;
            }

            switch (gift.Item)
            {
                case Item.Rattle:
                case Item.Shells:
                case Item.Tablets:
                case Item.Bedroll:
                    return VoiceTone.Quiet;

                case Item.RawWater:
                case Item.Scrap:
                case Item.Lamp:
                case Item.RifleRounds:
                case Item.Filter:
                    return VoiceTone.Plain;

                case Item.Milk:
                    return VoiceTone.Surprised;

                default:
                    return VoiceTone.Warm;
            }
        }

        public string GetFirstLook(Handover gift, Vitals body)
        {
            if (gift.IsBundle)
            {
                return GetBagLine(gift);
            }

            if (gift.IsWeapon)
            {
                return GetLine(gift.Weapon.Id);
            }

            if (body.Health < 44)
            {
                if (gift.Item == Item.Dressing || gift.Item == Item.Medkit || gift.Item == Item.Bandage)
                {
                    if (body.Bleeding > 0)
                    {
                        return "Спасибо. А то никак не остановится…";
                    }

                    return "Спасибо. А у тебя ещё осталось?";
                }

                if (gift.Item == Item.Tablets)
                {
                    return "Ох. Хоть бы подействовали.";
                }
            }

            if (body.Water < 28 && (gift.Item == Item.Water || gift.Item == Item.SweetDrink))
            {
                return "Как же я пить хотела…";
            }

            if (body.Food < 28 && (gift.Item == Item.Stew || gift.Item == Item.Broth))
            {
                return "Я уже запах еды забыла.";
            }

            if (body.Rest < 26 && gift.Item == Item.Bedroll)
            {
                return "Я бы прямо тут и уснула.";
            }

            switch (gift.Item)
            {
                case Item.Stew:
                    return "Тушёнка! Даже банка целая.";

                case Item.Water:
                    return "Смотри, даже без осадка.";

                case Item.RawWater:
                    return "Ой, там что-то плавает.";

                case Item.Bandage:
                    return "Сухой. Смотри, ещё сколько осталось!";

                case Item.Medkit:
                    return "Погоди. Всё на месте?.. Ага.";

                case Item.Cloth:
                    return "Мягкая какая. Почти домашняя.";

                case Item.Scrap:
                    return "Тяжёлая штука. Сгодится.";

                case Item.Tape:
                    return "О, на ней ещё полмотка!";

                case Item.Bedroll:
                    return "Ещё бы подушку…";

                case Item.PistolRounds:
                    return "Ага. Как раз под мой.";

                case Item.RifleRounds:
                    return "Дай-ка пересчитаю…";

                case Item.Shells:
                    return "Ох, гремят. Потише.";

                case Item.Filter:
                    return "Теперь хоть пить можно будет.";

                case Item.Milk:
                    return "Сгущёнка! Я поделюсь. Честно.";

                case Item.Tablets:
                    return "Так мелко написано…";

                case Item.Lamp:
                    return "Проверим, живой ли.";

                case Item.Broth:
                    return "Как пахнет-то…";

                case Item.SweetDrink:
                    return "М-м… Мне с пенкой?";

                case Item.Dressing:
                    return "Тут ещё и застёжка есть.";

                default:
                    return "Ну-ка… Тихо, тихо!";
            }
        }

        public float GetBeat(Item item)
        {
            switch (item)
            {
                case Item.Tape:
                case Item.Scrap:
                    return .632f;

                case Item.Lamp:
                    return .513f;

                case Item.Medkit:
                    return .208f;

                case Item.Rattle:
                    return .254f;

                case Item.Shells:
                    return .349f;

                case Item.Bandage:
                    return .311f;

                case Item.Broth:
                    return .59f;

                default:
                    return .511f;
            }
        }

        public string GetSound(Item item)
        {
            switch (item)
            {
                case Item.Scrap:
                case Item.Shells:
                case Item.Rattle:
                    return "impactMetal_light_001";

                case Item.Lamp:
                    return "Switch";

                case Item.Medkit:
                case Item.Tape:
                case Item.Stew:
                    return "Latch";

                case Item.RifleRounds:
                case Item.PistolRounds:
                    return "MagazineIn";

                case Item.Broth:
                case Item.SweetDrink:
                case Item.Milk:
                    return "MilaBreath";

                default:
                    return "cloth1";
            }
        }

        public string GetSound(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Pump:
                    return "Pump";

                case WeaponId.Pistol:
                case WeaponId.Carbine:
                    return "Action";

                case WeaponId.Pipe:
                    return "impactMetal_light_001";

                default:
                    return "cloth1";
            }
        }

        private string GetBagLine(Handover gift)
        {
            if (gift.GetAmount(Item.Broth) > 0 || gift.GetAmount(Item.SweetDrink) > 0)
            {
                return "Ой-ой, там же горячее! Дай я придержу.";
            }

            if (gift.GetAmount(Item.Bedroll) > 0)
            {
                return "Ого! Мы куда-то переезжаем?";
            }

            if (gift.GetAmount(Item.Scrap) > 0 && gift.GetAmount(Item.Tape) > 0)
            {
                return "Ух ты! Ты что, целую мастерскую притащил?";
            }

            if (gift.GetAmount(Item.RawWater) > 0 && gift.GetAmount(Item.Filter) > 0)
            {
                return "О! И фильтр нашёл? Сейчас напьёмся.";
            }

            if (gift.Kinds == 1 && gift.IsAmmunition)
            {
                return "Ого! Это ж на сколько магазинов хватит?";
            }

            return "Ой! Это что, всё мне?!";
        }

        private string GetLine(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Pistol:
                    return "Хм. А мне идёт?";

                case WeaponId.Carbine:
                    return "Ты глянь, как приклад блестит.";

                case WeaponId.Pump:
                    return "Слушай, как щёлкает.";

                case WeaponId.Knife:
                    return "Ого. Им бы хлеб резать…";

                case WeaponId.Hatchet:
                    return "Ручка тёплая. Давно носишь?";

                default:
                    return "Вот и мой дирижёрский жезл.";
            }
        }
    }
}
