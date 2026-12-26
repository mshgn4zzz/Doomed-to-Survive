using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Sprites;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Evening
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("Rendering/Sprite Shadow Caster")]
    public class SpriteShadowCaster : MonoBehaviour
    {
        private const int SideCount = 4;
        private const string MaterialPath = "EveningSpriteShadows";

        [SerializeField] private bool _isShaded = true;
        [SerializeField] [Range(.01f, 1f)] private float _cutoff = .48f;
        [SerializeField] [HideInInspector] private Material _originalMaterial;
        [SerializeField] [HideInInspector] private ShadowCastingMode _originalCasting;
        [SerializeField] [HideInInspector] private bool _isReceiving;
        [SerializeField] [HideInInspector] private bool _isBound;

        private SpriteRenderer _renderer;
        private MaterialPropertyBlock _properties;
        private MaterialPropertyBlock _originalProperties;
        private SecondarySpriteTexture[] _textures = Array.Empty<SecondarySpriteTexture>();
#if UNITY_EDITOR
        private bool _isDirty;
#endif

        public bool IsShaded => _isShaded;
        public float Cutoff => _cutoff;

        private void OnEnable()
        {
#if UNITY_EDITOR
            if (AssetDatabase.IsAssetImportWorkerProcess())
            {
                return;
            }

            if (Application.IsPlaying(gameObject) == false)
            {
                if (EditorApplication.isUpdating || EditorApplication.isCompiling || TryBind(out _) == false)
                {
                    EditorApplication.delayCall += OnEditorReady;
                }

                return;
            }
#endif

            if (TryBind(out string error) == false)
            {
                Debug.LogError(error, this);
            }
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= OnEditorReady;
            EditorApplication.projectChanged -= OnProjectChanged;
#endif

            if (_renderer == null || _isBound == false)
            {
                return;
            }

            _renderer.UnregisterSpriteChangeCallback(OnSpriteChanged);
            _renderer.sharedMaterial = _originalMaterial;
            _renderer.shadowCastingMode = _originalCasting;
            _renderer.receiveShadows = _isReceiving;
            _renderer.SetPropertyBlock(_originalProperties);
            _renderer.ResetLocalBounds();
            _renderer = null;
            _isBound = false;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            _isDirty = true;
        }

        private void LateUpdate()
        {
            if (_isDirty)
            {
                _isDirty = false;
                RefreshSprite();
            }
        }
#endif

        public void ToggleRelief()
        {
            _isShaded = _isShaded == false;
            RefreshSprite();
        }

        public void RefreshSprite()
        {
            if (_isBound == false || _renderer == null || _renderer.sprite == null)
            {
                return;
            }

            Sprite sprite = _renderer.sprite;
            _renderer.GetPropertyBlock(_properties);
            _properties.SetVector("_CasterOptions", GetOptions(sprite));
            _properties.SetVector("_SpriteRect", DataUtility.GetOuterUV(sprite));
            _renderer.SetPropertyBlock(_properties);
            ExpandBounds(sprite.bounds);
        }

        private bool TryBind(out string error)
        {
            error = null;

            if (_renderer != null && _isBound && _properties != null)
            {
                return true;
            }

            if (TryGetComponent(out SpriteRenderer target) == false)
            {
                error = $"Sprite Shadow Caster needs a SpriteRenderer on '{name}'.";
                return false;
            }

            Material material = Resources.Load<Material>(MaterialPath);

            if (material == null)
            {
                error = $"Sprite Shadow Caster on '{name}' cannot load Resources/{MaterialPath}.mat.";
                return false;
            }

            _renderer = target;

            if (_isBound == false)
            {
                _originalMaterial = _renderer.sharedMaterial;
                _originalCasting = _renderer.shadowCastingMode;
                _isReceiving = _renderer.receiveShadows;
                _isBound = true;
            }

            _originalProperties = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_originalProperties);
            _properties = new MaterialPropertyBlock();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = ShadowCastingMode.On;
            _renderer.receiveShadows = true;
            _renderer.RegisterSpriteChangeCallback(OnSpriteChanged);
            RefreshSprite();
            return true;
        }

#if UNITY_EDITOR
        private void OnEditorReady()
        {
            if (this == null || isActiveAndEnabled == false)
            {
                return;
            }

            if (EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += OnEditorReady;
                return;
            }

            if (TryBind(out string error) == false)
            {
                EditorApplication.projectChanged += OnProjectChanged;
                Debug.LogError(error, this);
            }
        }

        private void OnProjectChanged()
        {
            if (this == null || isActiveAndEnabled == false || TryBind(out _))
            {
                EditorApplication.projectChanged -= OnProjectChanged;
            }
        }
#endif

        private void OnSpriteChanged(SpriteRenderer source)
        {
            RefreshSprite();
        }

        private Vector4 GetOptions(Sprite sprite)
        {
            var options = new Vector4(0, 0, 0, _cutoff);

            if (_isShaded)
            {
                options.x = 1;
            }

            int count = sprite.GetSecondaryTextureCount();

            if (count == 0)
            {
                return options;
            }

            if (_textures.Length < count)
            {
                _textures = new SecondarySpriteTexture[count];
            }

            sprite.GetSecondaryTextures(_textures);
            int views = 0;
            int reliefs = 0;

            for (int i = 0; i < count; i++)
            {
                if (_textures[i].texture == null)
                {
                    continue;
                }

                switch (_textures[i].name)
                {
                    case "_Relief":
                        options.z = 1;
                        break;

                    case "_View45":
                    case "_View90":
                    case "_View135":
                    case "_View180":
                        views++;
                        break;

                    case "_Relief45":
                    case "_Relief90":
                    case "_Relief135":
                    case "_Relief180":
                        reliefs++;
                        break;
                }
            }

            if (views == SideCount)
            {
                options.y = 1;

                if (reliefs != SideCount)
                {
                    options.z = 0;
                }
            }

            return options;
        }

        private void ExpandBounds(Bounds bounds)
        {
            Vector3 scale = transform.lossyScale;
            float radius = Mathf.Max(Mathf.Abs(bounds.min.x), Mathf.Abs(bounds.max.x));
            float depth = radius * Mathf.Abs(scale.x) / Mathf.Max(.0001f, Mathf.Abs(scale.z));
            float height = Mathf.Max(Mathf.Abs(bounds.min.y), Mathf.Abs(bounds.max.y));
            _renderer.localBounds = new Bounds(Vector3.zero, 2f * new Vector3(radius, height, depth));
        }
    }
}
