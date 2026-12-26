using Evening;
using UnityEngine;

namespace Landing.World
{
    public class PaperActor
    {
        private readonly ArtLibrary _art;
        private readonly SpriteRenderer _paint;
        private readonly MaterialPropertyBlock _ink = new MaterialPropertyBlock();
        private readonly float _height;
        private string _current;
        private float _flash;

        public PaperActor(ArtLibrary art, Transform parent, float height, string frame)
        {
            _art = art;
            _height = height;
            var child = new GameObject("Ink");
            child.transform.SetParent(parent, false);
            _paint = child.AddComponent<SpriteRenderer>();
            Show(frame);
            child.AddComponent<SpriteShadowCaster>();
        }

        public Transform Pivot => _paint.transform;
        public SpriteRenderer Surface => _paint;
        public string Current => _current;

        public void Show(string frame, bool isFlipped = false, float factor = 1)
        {
            if (_current != frame)
            {
                _paint.sprite = _art.Get(frame);
                _current = frame;
            }

            _paint.flipX = isFlipped;
            Pivot.localScale = Vector3.one * (_height * factor);
        }

        public void Highlight(Color ink)
        {
            _paint.GetPropertyBlock(_ink);
            _ink.SetColor("_Highlight", ink);
            _paint.SetPropertyBlock(_ink);
        }

        public void Flash()
        {
            _flash = .135f;
        }

        public void Tick(float seconds)
        {
            if (_flash <= 0)
            {
                return;
            }

            _flash = Mathf.Max(0, _flash - seconds);
            _paint.color = Color.Lerp(Color.white, new Color(1.7f, .26f, .19f), _flash / .135f);
        }
    }
}
