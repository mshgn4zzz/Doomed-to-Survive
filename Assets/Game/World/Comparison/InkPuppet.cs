using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landing.World
{
    public class InkPuppet : IDisposable
    {
        private const int HeadLayer = 1;
        private const int BodyLayer = 2;
        private const int LiningLayer = 3;
        private const float SleeveClearance = .264f;
        private const float TailDepth = -.17f;

        private readonly InkPatterns _patterns = new InkPatterns();
        private readonly Dictionary<string, SpriteRenderer> _layers = new Dictionary<string, SpriteRenderer>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly PaperActor _ink;
        private readonly InkGlance _glance;
        private readonly InkStrideParts _feet;
        private readonly InkPairs _pairs;
        private readonly InkEquipment _equipment = new InkEquipment();
        private readonly InkMotion _motion = new InkMotion();
        private readonly Transform _root;
        private InkPiece[] _pieces;
        private Vector4 _label;
        private bool _isWalking;
        private bool _isCovering;
        private bool _isTrimmed;

        public InkPuppet(PaperActor ink, ArtLibrary art)
        {
            _ink = ink;
            _feet = new InkStrideParts(art);
            _glance = new InkGlance(art, _patterns);
            _pairs = new InkPairs(art, _patterns);
            _root = new GameObject("Mila • layers").transform;
            _root.SetParent(_ink.Pivot, false);
        }

        public void Show(InkFrame frame, Vector3 observer, bool isCovering = false, bool isTrimmed = false)
        {
            SpriteRenderer original = _ink.Surface;
            if (original.enabled == false)
            {
                Hide();
                return;
            }

            InkPiece[] drawing;
            if (frame.Gesture != null)
            {
                drawing = _patterns.GetSleeves(original.sprite, frame.Gesture as ShelfGrip);
            }
            else
            {
                drawing = _patterns.GetPieces(original.sprite, frame.IsSeparated);
            }

            if (drawing.Length == 0)
            {
                Hide();
                return;
            }

            original.forceRenderingOff = frame.IsRelief && isTrimmed == false;
            if (frame.IsRelief == false)
            {
                original.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }

            bool isWalking = _ink.Stride.y > 0 && _ink.Stance.w > 0;
            _isCovering = isCovering;
            if (_pieces != drawing || _isWalking != isWalking || _isTrimmed != isTrimmed)
            {
                foreach (SpriteRenderer renderer in _layers.Values)
                {
                    renderer.enabled = false;
                }

                _pieces = drawing;
                _isWalking = isWalking;
                _isTrimmed = isTrimmed;
            }

            float sign = 1;
            if (original.flipX)
            {
                sign = -1;
            }

            var source = new Vector4(sign, original.sprite.pivot.x / original.sprite.pixelsPerUnit, 0, 0);
            SetSource(original, source, frame.IsSeparated);
            if (_root.gameObject.activeSelf == false)
            {
                _root.gameObject.SetActive(true);
            }

            _motion.Sample(frame, _ink.Stride, original.flipX, original.sprite.name, drawing);
            if (_isWalking)
            {
                ShowFootwork(frame.IsSeparated);
            }

            InkPiece head = null;
            for (int i = 0; i < drawing.Length; i++)
            {
                InkPiece piece = drawing[i];
                if (isTrimmed && IsFrontArm(piece.Name) == false)
                {
                    continue;
                }

                if (frame.Gesture != null)
                {
                    bool isRaised = piece.Name == "Sleeve cut" && frame.Gesture.Reach > 0 ||
                        piece.Name == "Cuff cut" && frame.Gesture.Support > 0;
                    if (isRaised)
                    {
                        if (_layers.TryGetValue(piece.Name, out SpriteRenderer resting))
                        {
                            resting.enabled = false;
                        }

                        continue;
                    }
                }

                if (frame.IsWatching && piece.Name == "Head")
                {
                    head = piece;
                    continue;
                }

                Vector3 change = _motion.GetChange(piece);
                Sprite backing = _pairs.GetBacking(_properties, _ink, piece, frame);
                if (backing != null)
                {
                    Vector2 root = piece.Offset;
                    if (piece.Name == "Tail")
                    {
                        root = new Vector2(-.084f, .511f);
                    }

                    ShowLayer(piece.Name, backing, root, change, 1, true);
                    SetSource(original, source, frame.IsSeparated);
                    continue;
                }

                if (_equipment.TryAttach(_properties, original.sprite, piece, out Sprite item))
                {
                    bool isBehind = piece.Name == "Offhand" && _ink.Current == "RifleSide";
                    ShowLayer(piece.Name, item, piece.Offset, change, i + 1, isBehind);
                    SetSource(original, source, frame.IsSeparated);
                }
                else
                {
                    string name = piece.Name;
                    if (frame.IsMoving && frame.IsArmed == false)
                    {
                        if (name == "Leg")
                        {
                            name = "LeftLeg";
                        }
                        else if (name == "FarLeg")
                        {
                            name = "RightLeg";
                        }
                    }

                    bool isSleeve = frame.Gesture != null && frame.Gesture is ShelfGrip == false &&
                        (name == "Arm" || name == "FarArm");
                    ShowLayer(name, piece.Drawing, piece.Offset, change, i + 1, isSleeve: isSleeve);
                }
            }

            if (head != null)
            {
                _glance.Select(frame, _ink, observer);
                Sprite portrait = _glance.Attach(_properties, original.flipX, frame.IsRelief, head);
                _properties.SetVector("_MilaCollar", Vector4.zero);
                Vector3 change = _motion.GetChange(head);
                if (frame.IsRunning && frame.IsArmed == false)
                {
                    change.y -= .015f;
                }

                ShowLayer(head.Name, portrait, head.Offset, change, drawing.Length + 1);
            }
        }

        public void Hide()
        {
            if (_root.gameObject.activeSelf == false)
            {
                return;
            }

            _glance.Reset();
            _ink.Surface.forceRenderingOff = false;
            if (_ink.Surface.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
            {
                _ink.Surface.shadowCastingMode = ShadowCastingMode.On;
            }

            _root.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (_ink.Surface != null && _root != null)
            {
                Hide();
            }

            _feet.Dispose();
            _patterns.Dispose();
            _equipment.Dispose();
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root.gameObject);
            }
        }

        private bool IsFrontArm(string name)
        {
            if (_ink.Views.Column == 0)
            {
                return name == "Arm" || name == "FarArm";
            }

            return name == "Arm" && _ink.Views.Column < 4;
        }

        private void SetSource(SpriteRenderer original, Vector4 source, bool isSeparated)
        {
            original.GetPropertyBlock(_properties);
            _label = _properties.GetVector("_MilaCup");
            _properties.SetVector("_MilaSource", source);
            if (isSeparated && _isWalking == false)
            {
                _properties.SetVector("_Footing", Vector4.zero);
                _properties.SetVector("_StepCut", Vector4.zero);
            }
        }

        private void ShowFootwork(bool isSeparated)
        {
            float shift = 0;
            if (isSeparated)
            {
                shift = .156f;
                if (_ink.Views.Column >= 3)
                {
                    shift = -shift;
                }
            }

            ShowLayer("LeftLeg", _feet.Left, Vector2.zero, Vector3.right * shift, -1);
            ShowLayer("RightLeg", _feet.Right, Vector2.zero, Vector3.left * shift, -2);
            ShowLayer("Lining", _feet.Belt, Vector2.zero, Vector3.zero, -3);
        }

        private void ShowLayer(string name, Sprite drawing, Vector2 offset, Vector3 change, int order,
            bool isBehind = false, bool isSleeve = false)
        {
            if (_layers.TryGetValue(name, out SpriteRenderer layer) == false)
            {
                var joint = new GameObject(name);
                joint.transform.SetParent(_root, false);
                joint.layer = _ink.Surface.gameObject.layer;
                layer = joint.AddComponent<SpriteRenderer>();
                layer.sharedMaterial = _ink.Surface.sharedMaterial;
                layer.shadowCastingMode = ShadowCastingMode.Off;
                layer.receiveShadows = true;
                _layers.Add(name, layer);
            }

            layer.enabled = true;
            if (layer.sprite != drawing)
            {
                layer.sprite = drawing;
                layer.localBounds = new Bounds(Vector3.up * .5f, Vector3.one * 2.4f);
            }

            layer.flipX = _ink.Surface.flipX;
            layer.color = _ink.Surface.color;
            var jointData = new Vector4(offset.x, offset.y, Mathf.Sin(change.z), Mathf.Cos(change.z));
            if (order < 0)
            {
                jointData = _feet.GetGrid(drawing);
            }

            float depth = .0014f * order;
            if (name == "Magazine" && (_ink.Current == "AimRifle" || _ink.Current == "KneelRifle"))
            {
                depth = .0035f;
            }

            if (_ink.Current == "ReloadRifle" && name == "Sleeve")
            {
                depth = .035f;
            }

            if (isSleeve)
            {
                depth = .057f;
            }

            if (_isCovering && IsFrontArm(name))
            {
                depth = SleeveClearance;
            }

            if (name == "Jersey" || name == "Lining")
            {
                depth = -.008f;
            }

            if (isBehind)
            {
                depth = -.021f;
                if (name == "Tail")
                {
                    depth = TailDepth;
                }
            }

            if (name == "Shoulder" && _ink.Current != "Back" && _ink.Current != "Idle")
            {
                depth = .077f;
            }

            if (name == "Far sleeve")
            {
                depth = -.061f;
            }

            int role = order;
            if (order > 0)
            {
                role = BodyLayer;
                if (name == "Head")
                {
                    role = HeadLayer;
                }
                else if (name == "Lining" || name == "Far sleeve")
                {
                    role = LiningLayer;
                }
            }

            var motion = new Vector4(change.x, change.y, depth, role);
            Vector4 label = Vector4.zero;
            if (name == "Item")
            {
                label = _label;
            }

            _properties.SetVector("_MilaCup", label);
            _properties.SetVector("_MilaArm", _motion.GetBend(name));
            _properties.SetVector("_MilaJoint", jointData);
            _properties.SetVector("_MilaPiece", motion);
            layer.SetPropertyBlock(_properties);
        }
    }
}
