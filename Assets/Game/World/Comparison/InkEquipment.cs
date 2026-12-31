using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;

namespace Landing.World
{
    public partial class InkEquipment : IDisposable
    {
        private const float DrawingHeight = InkScissors.Height;
        private const float PageWidth = 384;
        private readonly Texture2D _page;
        private readonly List<Sprite> _art = new List<Sprite>();
        private readonly Dictionary<string, InkAttachment> _knees = new Dictionary<string, InkAttachment>();
        private Sprite _sleeve;
        private readonly Dictionary<string, InkAttachment> _lining = new Dictionary<string, InkAttachment>();
        private readonly Dictionary<string, InkAttachment> _tools = new Dictionary<string, InkAttachment>();
        private readonly Dictionary<string, InkAttachment> _arms = new Dictionary<string, InkAttachment>();
        private readonly Dictionary<string, InkAttachment> _items = new Dictionary<string, InkAttachment>();
        private readonly Dictionary<string, InkAttachment> _magazines = new Dictionary<string, InkAttachment>();

        public InkEquipment()
        {
            _page = Resources.Load<Texture2D>("Paper/MilaEquipment");
            if (_page == null)
            {
                throw new MissingReferenceException("Missing Mila equipment atlas.");
            }

            Sprite rifle = Create("Carbine", new Rect(0, 0, 232, 72), 226, 21);
            Sprite clip = Create("Carbine magazine", new Rect(240, 0, 40, 60), 16, 5);
            Sprite pistol = Create("Pistol", new Rect(0, 80, 68, 64), 62, 16);
            Sprite box = Create("Pistol magazine", new Rect(72, 80, 32, 56), 13, 4);
            Sprite arm = Create("Reload elbow", new Rect(152, 80, 64, 80), 0, 80);
            Sprite forearm = Create("Carbine support", new Rect(220, 80, 56, 70), 0, 0);

            _arms.Add("ReloadRifle", new InkAttachment(arm, 94, 237, 0, 1.25f));
            _arms.Add("WatchRifle", new InkAttachment(forearm, 114, 185, 0, 1.25f));
            _arms.Add("RifleSide", new InkAttachment(forearm, 88, 182, 0, 1.31f));
            _arms.Add("RifleNear", new InkAttachment(forearm, 112, 184, 0, 1.305f));
            _items.Add("WatchRifle", new InkAttachment(rifle, 195, 286, -41.7f, .839f));
            _items.Add("RifleNear", new InkAttachment(rifle, 203, 298, -42, .88f));
            _items.Add("RifleSide", new InkAttachment(rifle, 179, 301, -51, .774f));
            _items.Add("RifleFar", new InkAttachment(rifle, 149, 301, -74, .641f));
            _items.Add("AimRifle", new InkAttachment(rifle, 285, 124, 0, 1));
            _items.Add("KneelRifle", new InkAttachment(rifle, 424, 154, .7f, 1.28f));
            _magazines.Add("KneelRifle", new InkAttachment(clip, 280, 177, 2, 1));
            _items.Add("Kneel", new InkAttachment(pistol, 370, 152, .3f, 1.515f));
            _items.Add("ReloadRifle", new InkAttachment(rifle, 217, 121, 21, .928f));
            _magazines.Add("AimRifle", new InkAttachment(clip, 172, 140, 2, .92f));
            _magazines.Add("WatchRifle", new InkAttachment(clip, 121, 233, -46, .74f));
            _magazines.Add("RifleNear", new InkAttachment(clip, 124, 241, -44, .77f));
            _magazines.Add("RifleSide", new InkAttachment(clip, 126, 241, -54, .66f));
            _magazines.Add("RifleFar", new InkAttachment(clip, 138, 248, -72, .36f));
            _magazines.Add("ReloadRifle", new InkAttachment(clip, 136, 182, 32, .92f));
            _items.Add("Ready", new InkAttachment(pistol, 140, 193, -21, .724f));
            _items.Add("PistolNear", new InkAttachment(pistol, 154, 244, -38, .978f));
            _items.Add("PistolSide", new InkAttachment(pistol, 151, 246, -46, .839f));
            _items.Add("PistolFar", new InkAttachment(pistol, 144, 246, -58, .731f));
            _items.Add("Aim", new InkAttachment(pistol, 232, 109, 0, .955f));
            _items.Add("Reload", new InkAttachment(pistol, 196, 118, 29, 1.048f));
            _magazines.Add("Reload", new InkAttachment(box, 174, 186, -18, .916f));
            RegisterSupplies();
            RegisterLining();
        }

        public bool TryAttach(MaterialPropertyBlock properties, Sprite source, InkPiece piece, out Sprite item)
        {
            item = null;
            if (piece.Name == "Jersey")
            {
                Rect cut = piece.Drawing.rect;
                Rect sheet = source.rect;
                Vector2 min = (cut.min - sheet.min) / sheet.size;
                Vector2 ratio = sheet.size / cut.size;
                properties.SetVector("_MilaSocket", new Vector4(min.x, min.y, ratio.x, -ratio.y));
                properties.SetTexture("_Underlay", _page);
                item = piece.Drawing;
                return true;
            }

            if (piece.Name == "Far sleeve")
            {
                var joint = piece.Offset;
                float x = (joint.x + properties.GetVector("_MilaSource").y) * DrawingHeight;
                var sleeve = new InkAttachment(_sleeve, x, (1 - joint.y) * DrawingHeight, 0, 1);
                item = Fit(properties, sleeve, joint);
                return true;
            }

            Dictionary<string, InkAttachment> table;
            switch (piece.Name)
            {
                case "Item":
                    if (properties.GetVector("_Parcel").z > 0 && properties.GetVector("_MilaStance").w > 0)
                    {
                        return false;
                    }

                    table = _items;
                    break;

                case "Offhand":
                    table = _arms;
                    break;

                case "Lining":
                    table = _lining;
                    if (properties.GetVector("_MilaSource").x < 0 && _knees.ContainsKey(source.name))
                    {
                        table = _knees;
                    }

                    break;

                case "Utensil":
                    table = _tools;
                    break;

                case "Magazine":
                    table = _magazines;
                    break;

                default:
                    return false;
            }

            if (table.TryGetValue(source.name, out InkAttachment mount) == false)
            {
                return false;
            }

            item = Fit(properties, mount, piece.Offset);
            return true;
        }

        public void Dispose()
        {
            foreach (Sprite sprite in _art)
            {
                UnityEngine.Object.Destroy(sprite);
            }

            _art.Clear();
        }

        private void RegisterKnees()
        {
            Texture2D sheet = Resources.Load<Texture2D>("Paper/MilaKnee");
            if (sheet == null)
            {
                throw new MissingReferenceException("Missing the patches behind Mila's kneeling arm.");
            }

            string[] names = { "LowFront", "LowNear", "LowSide", "LowFar", "LowBack", "LowFar", "LowSide", "LowNear" };
            for (int i = 0; i < names.Length; i++)
            {
                if (i == 5)
                {
                    continue;
                }

                float unit = sheet.width / 576f;
                Vector2 slot = new Vector2(i % 2 * 288, (3 - i / 2) * 128);
                var rect = new Rect(slot * unit, new Vector2(288, 128) * unit);
                Sprite strip = Sprite.Create(sheet, rect, Vector2.up, unit * DrawingHeight, 0,
                    SpriteMeshType.FullRect);
                strip.name = names[i] + " • knee";
                var grid = new InkGrid(32, 18);
                grid.Apply(strip);
                _art.Add(strip);
                var table = _lining;
                if (i > 4)
                {
                    table = _knees;
                }

                table.Add(names[i], new InkAttachment(strip, 0, 235, 0, 1));
            }
        }

        private void RegisterLining()
        {
            Texture2D sheet = Resources.Load<Texture2D>("Paper/MilaLining");
            if (sheet == null)
            {
                throw new MissingReferenceException("Missing the patches behind Mila's sleeves.");
            }

            RegisterSleeve(sheet);
            RegisterKnees();
            string[] names = { "Turn30", "Turn60", "Side", "Turn120", "Turn150" };
            for (int i = 0; i < names.Length; i++)
            {
                float unit = sheet.width / 480f;
                Vector2 slot = new Vector2(i % 3 * 160, (1 - i / 3) * 208);
                var rect = new Rect(slot * unit, new Vector2(160, 208) * unit);
                Sprite strip = Sprite.Create(sheet, rect, Vector2.up, unit * DrawingHeight, 0,
                    SpriteMeshType.FullRect);
                strip.name = names[i] + " • side";
                var grid = new InkGrid(20, 32);
                grid.Apply(strip);
                _art.Add(strip);
                _lining.Add(names[i], new InkAttachment(strip, 0, 116, 0, 1));
            }
        }

        private void RegisterSleeve(Texture2D sheet)
        {
            float unit = sheet.width / 480f;
            var rect = new Rect(323 * unit, 141 * unit, 52 * unit, 64 * unit);
            Sprite sleeve = Sprite.Create(sheet, rect, new Vector2(.5f, .703125f),
                unit * DrawingHeight, 0, SpriteMeshType.FullRect);
            sleeve.name = "Mila • far sleeve";
            var grid = new InkGrid(8, 10);
            grid.Apply(sleeve);
            _art.Add(sleeve);
            _sleeve = sleeve;
        }

        private Sprite Fit(MaterialPropertyBlock properties, InkAttachment mount, Vector2 joint)
        {
            Vector4 facing = properties.GetVector("_MilaSource");
            float angle = mount.Angle * Mathf.Deg2Rad;
            facing.z = Mathf.Sin(angle);
            facing.w = Mathf.Cos(angle);
            Sprite item = mount.Art;
            Vector2 size = item.rect.size;
            Vector2 scale = size * (mount.Scale / item.pixelsPerUnit);
            Vector2 point = mount.Anchor / DrawingHeight - new Vector2(facing.y, 0);
            Vector2 offset = joint - point;
            Vector2 grip = (offset * facing.w - Vector2.Perpendicular(offset) * facing.z) / scale;
            grip += item.pivot / size;
            properties.SetVector("_MilaSocket", new Vector4(grip.x, grip.y, scale.x / scale.y, scale.y));
            properties.SetVector("_MilaSource", facing);
            properties.SetVector("_SpriteRect", DataUtility.GetOuterUV(item));
            properties.SetTexture("_MainTex", item.texture);
            return item;
        }

        private Sprite Create(string name, Rect source, float x, float y)
        {
            float ratio = _page.width / PageWidth;
            Vector2 pivot = new Vector2(x / source.width, 1 - y / source.height);
            Vector2 origin = new Vector2(source.x * ratio, _page.height - source.yMax * ratio);
            var area = new Rect(origin, source.size * ratio);
            Sprite sprite = Sprite.Create(_page, area, pivot, ratio * DrawingHeight, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            int columns = Mathf.CeilToInt(source.width / 6);
            int rows = Mathf.CeilToInt(source.height / 6);
            var grid = new InkGrid(columns, rows);
            grid.Apply(sprite);
            _art.Add(sprite);
            return sprite;
        }
    }
}
