using System;

namespace Origami.Core
{
    public sealed class Fold
    {
        public float Progress { get; private set; }

        public void Drag(float fraction)
        {
            Progress = Math.Clamp(fraction, 0f, 1f);
        }

        public void Release()
        {
            Progress = Progress >= 0.5f ? 1f : 0f;
        }
    }
}
