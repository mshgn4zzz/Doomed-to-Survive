using System;
using UnityEngine;

namespace Landing.World
{
    public class MilaLayers : IDisposable
    {
        private readonly PaperActor _ink;
        private readonly ArtLibrary _art;
        private InkPuppet _puppet;
        private bool _isVisiting;

        public MilaLayers(PaperActor ink, ArtLibrary art)
        {
            _ink = ink;
            _art = art;
        }

        public bool IsEnabled { get; private set; }

        public void SetEnabled(bool isEnabled)
        {
            if (IsEnabled == isEnabled)
            {
                return;
            }

            IsEnabled = isEnabled;
            if (isEnabled == false)
            {
                _puppet?.Hide();
            }
        }

        public void Draw(InkFrame frame, Vector3 observer, bool isCarrying = false)
        {
            bool isCrossing = isCarrying && frame.IsMoving && frame.IsArmed == false;
            if (IsEnabled == false && frame.Gesture == null && isCrossing == false)
            {
                if (_isVisiting)
                {
                    _puppet?.Hide();
                    _isVisiting = false;
                }

                return;
            }

            _isVisiting = frame.Gesture != null || isCrossing;

            if (_puppet == null)
            {
                _puppet = new InkPuppet(_ink, _art);
            }

            _puppet.Show(frame, observer, isCrossing, isCrossing && IsEnabled == false);
        }

        public void Dispose()
        {
            _puppet?.Dispose();
            _puppet = null;
            IsEnabled = false;
        }
    }
}
