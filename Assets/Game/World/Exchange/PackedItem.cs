using Landing.Survival;
using UnityEngine;

namespace Landing.World
{
    public readonly struct PackedItem
    {
        private readonly Vector3 _half;
        private readonly Quaternion _upright;
        private readonly bool _isCup;

        public PackedItem(Item kind)
        {
            Kind = kind;
            _isCup = kind == Item.Broth || kind == Item.SweetDrink;
            _upright = Quaternion.identity;

            switch (kind)
            {
                case Item.Water:
                    _half = new Vector3(.043f, .122f, .043f);
                    break;

                case Item.RawWater:
                    _half = new Vector3(.053f, .124f, .052f);
                    break;

                case Item.Filter:
                    _half = new Vector3(.069f, .095f, .051f);
                    break;

                case Item.Lamp:
                    _half = new Vector3(.047f, .116f, .047f);
                    _upright = Quaternion.Euler(-90, 0, 0);
                    break;

                case Item.Bedroll:
                    _half = new Vector3(.087f, .186f, .09f);
                    _upright = Quaternion.Euler(0, 0, 90);
                    break;

                case Item.Medkit:
                    _half = new Vector3(.086f, .063f, .031f);
                    _upright = Quaternion.Euler(-90, 0, 0);
                    break;

                case Item.Cloth:
                    _half = new Vector3(.064f, .092f, .041f);
                    _upright = Quaternion.Euler(0, 90, 90);
                    break;

                case Item.Tape:
                    _half = new Vector3(.047f, .05f, .02f);
                    _upright = Quaternion.Euler(-87, 0, 0);
                    break;

                case Item.Tablets:
                    _half = new Vector3(.038f, .052f, .009f);
                    _upright = Quaternion.Euler(-87, 0, 0);
                    break;

                case Item.Scrap:
                    _half = new Vector3(.046f, .053f, .031f);
                    _upright = Quaternion.Euler(0, 90, 90);
                    break;

                case Item.PistolRounds:
                case Item.Shells:
                case Item.RifleRounds:
                    _half = new Vector3(.061f, .038f, .03f);
                    _upright = Quaternion.Euler(-90, 0, 0);
                    break;

                case Item.SweetDrink:
                case Item.Broth:
                    _half = new Vector3(.056f, .052f, .056f);
                    break;

                case Item.Milk:
                case Item.Stew:
                    _half = new Vector3(.049f, .057f, .049f);
                    break;

                case Item.Rattle:
                    _half = new Vector3(.041f, .064f, .041f);
                    break;

                default:
                    _half = new Vector3(.038f, .037f, .036f);
                    break;
            }
        }

        public Item Kind { get; }
        public float Height => _half.y;
        public float Radius => Mathf.Sqrt(_half.x * _half.z);

        public Vector3 GetBase(Transform item)
        {
            Vector3 axis = item.localRotation * (Quaternion.Inverse(_upright) * Vector3.up);
            return item.localPosition - axis * (Height * item.localScale.x);
        }

        public float Fit(float width, float depth)
        {
            float fit = Mathf.Min(width / _half.x, depth / _half.z);
            if (_isCup && width < .06f)
            {
                if (width < .041f)
                {
                    return Mathf.Min(.53f, fit);
                }

                return Mathf.Min(.73f, fit);
            }

            return Mathf.Min(fit, 1.032f);
        }

        public Quaternion Turn(Vector2 seat, int count)
        {
            float side = seat.x / .102f;
            float yaw = 13 * side;
            if (_isCup)
            {
                if (count > 2)
                {
                    yaw = 0;
                    if (Mathf.Abs(seat.x) < .02f && count < 5)
                    {
                        yaw = Mathf.Sign(seat.y) * 18;
                    }
                }

                return Quaternion.Euler(0, yaw, 0);
            }

            float room = Mathf.InverseLerp(6, 2, count);
            float tip = Mathf.Lerp(-3, -11, room);
            float lean = Mathf.Lerp(1.7f, 16, room);
            if (Height > .106f)
            {
                lean *= .46f;
                tip *= .68f;
            }

            return Quaternion.Euler(tip, yaw * room, -lean * side) * _upright;
        }
    }
}
