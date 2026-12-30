using Landing.Combat;
using UnityEngine;

namespace Landing.Presentation
{
    public partial class BookPresenter
    {
        private readonly Vector2[] _pattern = new Vector2[30];
        private readonly string[] _advice =
        {
            "Точен с места. Делай паузу после выстрела, чтобы мушка вернулась на цель.",
            "Веди ствол вниз и компенсируй отклонение вбок. Светлые точки — начало очереди.",
            "Чем ближе цель, тем плотнее осыпь. Можно прервать зарядку выстрелом.",
            "Коли в голову. Сильный выпад достаёт дальше, но задевает только одну цель.",
            "Рубящий замах цепляет несколько целей. Следи за запасом сил перед вторым ударом.",
            "Удар трубой сбивает замах Грузчика. Успей отойти, пока он оглушён."
        };
        private WeaponId _inspected;

        private void PassInspected()
        {
            bool isReturning = _session.PartnerArms.IsCarrying(_inspected);
            FinishTrade(_supplies.PassWeapon(_inspected, isReturning));
        }

        private void EquipInspected()
        {
            if (_session.PartnerArms.IsCarrying(_inspected))
            {
                _book.Write("Оружие у Милы. Подойди к ней и забери его");
                return;
            }

            if (_session.Arms.Current.Id != _inspected && _session.Arms.TryEquip(_inspected) == false)
            {
                _book.Write("Заверши удар или выстрел перед сменой оружия");
                return;
            }

            if (_session.PlayerUse.IsActive)
            {
                _supplies.Interrupt(_session.PlayerUse);
            }

            _audio.Play("beltHandle1", .51f, 1, Landing.Audio.Bus.Guns);
            Open(BookPage.Closed);
        }

        private void ShowWeapons()
        {
            ArmoryView view = _book.Armory;
            Loadout kit = _session.Arms.Kit;
            Texture models = _plates.GetSheet();

            for (int i = 0; i < kit.Size; i++)
            {
                WeaponId id = (WeaponId)i;
                string name = _names.GetName(id);
                view.ShowSlot(i, models, name, id == _inspected, _session.PartnerArms.IsCarrying(id));
            }

            Weapon weapon = kit.Get(_inspected);
            string stats;

            if (weapon.IsMelee)
            {
                stats = GetMeleeReadout(weapon);
                float energy = _session.Player.Body.GetEnergyFactor();
                string speed = (weapon.Interval / energy).ToString("0.00");
                string heavy = (weapon.GetHeavyInterval() / energy).ToString("0.00");
                view.Plot(_pattern, 0, speed + " с\n▼\n" + heavy + " с");
            }
            else
            {
                stats = GetFirearmReadout(weapon);
                int count = PlotRecoil(weapon);
                view.Plot(_pattern, count, "");
            }

            bool isHeld = weapon == _session.Arms.Current;
            bool isOnLoan = _session.PartnerArms.IsCarrying(_inspected);
            string note = _advice[(int)_inspected];
            if (isOnLoan)
            {
                note = "Мила несёт его для тебя. Чтобы забрать, подойди поближе.";
                if (_inspected == WeaponId.Pistol || _inspected == WeaponId.Carbine)
                {
                    note = "Мила может стрелять из него. Патроны в запасе указаны из её вещмешка.";
                }
            }

            view.ShowProfile(_names.GetName(_inspected), _names.GetMode(_inspected), stats, note, isHeld,
                isOnLoan, _orders.IsTogether());
        }

        private string GetMeleeReadout(Weapon weapon)
        {
            int damage = Mathf.RoundToInt(weapon.GetHeavyDamage());
            int cost = Mathf.RoundToInt(weapon.Cost * WeaponCycle.HeavyCostScale);
            string text = "Быстрый  /  сильный\n";
            text += $"Урон    {weapon.Damage}   /   {damage}\n";
            text += $"Силы    {weapon.Cost:0}   /   {cost}\n";
            text += $"Дальность   {weapon.Reach:0.00} / {weapon.GetHeavyReach():0.00} м";
            return text;
        }

        private string GetFirearmReadout(Weapon weapon)
        {
            int ammo = _session.Player.Pack.Count(weapon.Ammo);
            if (_session.PartnerArms.IsCarrying(weapon.Id))
            {
                ammo = _session.Mila.Pack.Count(weapon.Ammo);
            }

            float reload = weapon.GetReloadDuration() * _session.Player.Body.GetReloadScale();
            string strength = weapon.Damage.ToString();
            string unit = "Перезарядка";

            if (weapon.Pellets > 1)
            {
                strength += " × " + weapon.Pellets;
                unit = "На один патрон";
            }

            string text = $"Урон     {strength}\n";
            text += $"Заряжено     {weapon.Loaded} / {weapon.Capacity}\n";
            text += $"В запасе     {ammo}\n";
            text += $"Интервал     {weapon.Interval:0.000} с\n";
            text += $"{unit}     {reload:0.00} с";
            return text;
        }

        private int PlotRecoil(Weapon weapon)
        {
            int count = Mathf.Min(weapon.Capacity, _pattern.Length);
            Vector2 kick = Vector2.zero;
            float width = .1f;

            for (int i = 0; i < count; i++)
            {
                Kick lift = weapon.GetKick(i);
                kick += new Vector2(lift.Side, lift.Rise);
                _pattern[i] = kick;
                width = Mathf.Max(width, Mathf.Abs(kick.x));
            }

            for (int i = 0; i < count; i++)
            {
                Vector2 value = _pattern[i];
                value.x *= Mathf.Min(56 / width, 48);
                value.y = -61 + 133 * value.y / kick.y;
                _pattern[i] = value;
            }

            return count;
        }
    }
}
