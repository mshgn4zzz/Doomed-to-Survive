using Landing.Application;
using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public class MarketBag
    {
        private const int Capacity = 6;
        private readonly ParcelModel[] _slots = new ParcelModel[Capacity];
        private readonly Vector3[] _seats = new Vector3[Capacity];
        private readonly Quaternion[] _rest = new Quaternion[Capacity];
        private readonly PackedItem[] _row = new PackedItem[Capacity];
        private bool _isHot;
        private readonly Transform _handles;
        private readonly Transform _root;
        private readonly MeshRenderer _lining;
        private readonly MaterialPropertyBlock _folds = new MaterialPropertyBlock();
        private readonly Vector4[] _shades = new Vector4[Capacity];
        private int _revision = -1;
        private int _visible;

        public MarketBag(PropLibrary library, Transform mount, int layer, bool isHeld)
        {
            _root = library.Add("StringBag", mount, layer, isHeld);
            _lining = _root.GetComponent<MeshRenderer>();
            _handles = library.Add("BagLoops", _root, layer, isHeld);
            _handles.localPosition = Vector3.up * .076f;
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = new ParcelModel(library, _root, isHeld);
            }
        }

        public Transform Show(Handover gift, Transform anchor, Quaternion rotation, float sway, float catchUp)
        {
            _root.gameObject.SetActive(true);
            if (_revision != gift.Revision)
            {
                _revision = gift.Revision;
                Fill(gift);
            }

            _handles.localRotation = Quaternion.Euler(6.7f * sway, 0, -4 * sway);
            Quaternion level = Quaternion.identity;
            if (_isHot)
            {
                Vector3 up = Quaternion.Inverse(rotation) * anchor.InverseTransformDirection(Vector3.up);
                level = Quaternion.FromToRotation(Vector3.up, up);
            }

            Vector3 pivot = Vector3.up * .073f;
            float amplitude = Mathf.Lerp(.85f, .34f, Mathf.InverseLerp(2, Capacity, _visible));
            for (int i = 0; i < _visible; i++)
            {
                float move = sway * Mathf.Cos(i * 3.78f) * amplitude;
                Vector3 place = _seats[i];
                float tilt = 0;
                if (_isHot)
                {
                    place = pivot + level * (place - pivot);
                    _slots[i].Current.SetLocalPositionAndRotation(place, level * _rest[i]);
                    continue;
                }

                if (i == 1)
                {
                    place += new Vector3(.028f, .064f, .004f) * catchUp;
                    tilt = -20 * catchUp;
                }

                _slots[i].Current.SetLocalPositionAndRotation(place,
                    Quaternion.Euler(move * 7, move * 2, tilt + move * 4) * _rest[i]);
            }

            ShadeLining();
            return _root;
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        private void ShadeLining()
        {
            for (int i = 0; i < _visible; i++)
            {
                Transform part = _slots[i].Current;
                Vector3 foot = _row[i].GetBase(part);
                float radius = _row[i].Radius * part.localScale.x;
                _shades[i] = new Vector4(foot.x, foot.y, foot.z, radius);
            }

            _folds.SetFloat("_LoadCount", _visible);
            _folds.SetVectorArray("_LoadShades", _shades);
            _lining.SetPropertyBlock(_folds);
        }

        private void Fill(Handover gift)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i].Hide();
            }

            _visible = 0;
            _isHot = gift.GetAmount(Item.Broth) > 0 || gift.GetAmount(Item.SweetDrink) > 0;
            for (int round = 0; round < Capacity && _visible < Capacity; round++)
            {
                int count = _visible;
                for (int i = 0; i < gift.Kinds && _visible < Capacity; i++)
                {
                    Item item = gift.GetItem(i);
                    if (gift.GetPackages(item) > round)
                    {
                        _row[_visible] = new PackedItem(item);
                        _visible++;
                    }
                }

                if (count == _visible)
                {
                    break;
                }
            }

            Arrange();
            for (int i = 0; i < _visible; i++)
            {
                Seat(_row[i], i);
            }
        }

        private void Arrange()
        {
            if (_visible < 3)
            {
                return;
            }

            for (int i = _visible - 1; i >= 3; i--)
            {
                int tallest = i;
                for (int j = 0; j < i; j++)
                {
                    if (_row[j].Height > _row[tallest].Height)
                    {
                        tallest = j;
                    }
                }

                Swap(i, tallest);
            }

            for (int i = 0; i < 2; i++)
            {
                if (_row[i].Height < _row[2].Height)
                {
                    Swap(i, 2);
                }
            }
        }

        private void Swap(int first, int second)
        {
            PackedItem saved = _row[first];
            _row[first] = _row[second];
            _row[second] = saved;
        }

        private void Seat(PackedItem parcel, int index)
        {
            Vector2 seat = FindSeat(index);
            float width = .044f;
            float depth = .045f;
            if (_visible == 2)
            {
                width = .067f;
                depth = .057f;
            }
            else if (_visible == 4 && index >= 2)
            {
                depth = .038f;
            }
            else if (_visible >= 5)
            {
                width = .0395f;
                depth = .033f;
            }

            float scale = parcel.Fit(width, depth);
            float height = parcel.Height * scale;
            float floor = .054f + .221f * seat.y - .0045f * Mathf.Cos(1.7f * index);
            float centre = Mathf.Clamp(floor + height, .073f, .205f - height);
            Quaternion spin = parcel.Turn(seat, _visible);
            var position = new Vector3(seat.x, centre, seat.y);
            _slots[index].Show(parcel.Kind, position, spin, scale);
            _seats[index] = position;
            _rest[index] = spin;
        }

        private Vector2 FindSeat(int index)
        {
            float side = 1;
            if (index == 0 || index == 3)
            {
                side = -1;
            }

            if (_visible == 2)
            {
                return new Vector2(side * .076f, .001f);
            }

            if (_visible == 3)
            {
                if (index == 2)
                {
                    return new Vector2(0, -.037f);
                }

                return new Vector2(side * .097f, .009f);
            }

            if (_visible == 4)
            {
                if (index >= 2)
                {
                    return new Vector2(0, -.042f * side);
                }

                return new Vector2(side * .099f, 0);
            }

            if (index == 2)
            {
                return new Vector2(0, -.041f);
            }

            if (index == 5)
            {
                return new Vector2(0, .041f);
            }

            if (_visible == 5)
            {
                if (index >= 3)
                {
                    return new Vector2(side * .047f, .043f);
                }

                return new Vector2(side * .098f, -.019f);
            }

            float row = Mathf.Sign(index - 2);
            return new Vector2(side * .088f, row * .0385f);
        }
    }
}
