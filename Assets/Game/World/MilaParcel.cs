using System;
using Landing.Application;
using UnityEngine;

namespace Landing.World
{
    public class MilaParcel : IHandAction, IDisposable
    {
        private readonly Transform _frame;
        private readonly Transform _stage;
        private readonly ExchangeDisplay _show;
        private GesturePage _page;
        private InkLimb _right;
        private InkLimb _left;
        private PaperActor _ink;

        public MilaParcel(PropLibrary props, Transform rig)
        {
            _frame = new GameObject("Mila • handover").transform;
            _frame.SetParent(rig, false);
            _stage = new GameObject("Mila • present").transform;
            _stage.SetParent(_frame, false);
            _show = new ExchangeDisplay(props, _stage, false);
            _stage.gameObject.SetActive(false);
            Hide();
        }

        public bool IsVisible => _frame.gameObject.activeInHierarchy;
        public bool IsExchanging { get; private set; }
        public ParcelAct Act { get; } = new ParcelAct();

        public Transform Prop => _show.Current;
        public Vector3 Centre { get; private set; }
        public Quaternion Rotation { get; private set; }

        public void Exchange(Handover gift, PaperActor ink, Transform observer)
        {
            PrepareStage(ink);
            Vector3 centre = ink.GetPaintPoint(149, 337, 0, true);
            Quaternion across = _frame.rotation * Quaternion.Euler(0, 180, 0);
            _stage.SetPositionAndRotation(centre, across);
            Vector3 eye = _stage.InverseTransformPoint(observer.position);
            Act.Sample(gift, eye);
            Centre = _stage.TransformPoint(Act.Centre);
            Rotation = across * Act.Spin;

            if (Act.IsPresent)
            {
                _show.Present(gift, Act);
            }
            else
            {
                _show.Hide();
            }

            float height = ink.Pivot.lossyScale.y;
            _right.Place(Act.Right, Pin(43, 139), Pin(42, 183), eye, height, Act.Spread, gift.Elapsed);
            _left.Place(Act.Left, Pin(119, 144), Pin(122, 184), eye, height, Act.Spread, gift.Elapsed);
        }

        public void Hide()
        {
            _frame.gameObject.SetActive(false);
            CloseStage();
        }

        public void Dispose()
        {
            _page?.Dispose();
            _page = null;
        }

        private void PrepareStage(PaperActor ink)
        {
            if (IsExchanging)
            {
                return;
            }

            _ink = ink;
            if (_page == null)
            {
                _page = new GesturePage();
                _right = new InkLimb(_page, _stage, ink.Surface, -1);
                _left = new InkLimb(_page, _stage, ink.Surface, 1);
            }

            _frame.gameObject.SetActive(true);
            _stage.gameObject.SetActive(true);
            IsExchanging = true;
            _ink.SetHandsFree(true);
        }

        private Vector3 Pin(float x, float y)
        {
            float ratio = _ink.Surface.sprite.rect.height / 500;
            Vector3 point = _ink.GetPaintPoint(x * ratio, y * ratio, .013f, true);
            return _stage.InverseTransformPoint(point);
        }

        private void CloseStage()
        {
            if (IsExchanging == false)
            {
                return;
            }

            _show.Hide();
            _stage.gameObject.SetActive(false);
            IsExchanging = false;
            _right.Release();
            _left.Release();
            _ink.SetHandsFree(false);
        }
    }
}
