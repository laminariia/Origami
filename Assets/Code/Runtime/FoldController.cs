using Origami.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Origami.Runtime
{
    public sealed class FoldController : MonoBehaviour
    {
        [SerializeField] Transform hinge;
        readonly Fold fold = new Fold();
        float startX;
        float startProgress;
        bool dragging;
        PaperSound sounds;

        public Transform Hinge => hinge;

        void Awake() => sounds = gameObject.AddComponent<PaperSound>();

        void PlayFold()
        {
            if (sounds) sounds.Play(fold.Progress == 0f ? Cue.Unfold : Cue.Fold);
        }

        public void Toggle()
        {
            if (dragging) return;
            fold.Drag(fold.Progress == 0f ? 1f : 0f);
            PlayFold();
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                startX = mouse.position.ReadValue().x;
                startProgress = fold.Progress;
                dragging = true;
            }

            if (dragging && mouse != null)
            {
                float distance = startX - mouse.position.ReadValue().x;
                fold.Drag(startProgress + distance / Mathf.Max(1f, Screen.width * 0.4f));
                if (!mouse.leftButton.isPressed)
                {
                    fold.Release();
                    if (fold.Progress != startProgress) PlayFold();
                    dragging = false;
                }
            }
            else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Toggle();
            }

            hinge.localRotation = Quaternion.Euler(0f, 0f, 179f * fold.Progress);
        }
    }
}
