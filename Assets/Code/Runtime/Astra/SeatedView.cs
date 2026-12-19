using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Origami.Runtime.Astra
{
    [RequireComponent(typeof(Camera))]
    public sealed class SeatedView : MonoBehaviour
    {
        [Range(0, 7)] public float yaw = 3.8f;
        [Range(0, 4)] public float pitch = 2.2f;
        [Range(0, .8f)] public float deadZone = .12f;
        [Min(.01f)] public float damping = .16f;
        Quaternion neutral;
        Vector2 angles;
        Camera view;

        void Awake()
        {
            view = GetComponent<Camera>();
            neutral = transform.localRotation;
        }

        float Axis(float n)
        {
            float t = Mathf.InverseLerp(deadZone, 1, Mathf.Abs(n));
            return Mathf.Sign(n) * t * t * (3 - 2 * t);
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                SceneManager.LoadScene("Assets/Scenes/FirstPlayable/FrogWorkshop.unity");
        }

        void LateUpdate()
        {
            if (Mouse.current == null) return;
            Vector3 p = view.ScreenToViewportPoint(Mouse.current.position.ReadValue());
            Aim(new Vector2(p.x, p.y), Time.unscaledDeltaTime);
        }

        public void Aim(Vector2 viewport, float dt)
        {
            Vector2 target = new(yaw * Axis(viewport.x * 2 - 1), -pitch * Axis(viewport.y * 2 - 1));
            angles = Vector2.Lerp(angles, target, 1 - Mathf.Exp(-dt / damping));
            transform.localRotation = Quaternion.AngleAxis(angles.x, Vector3.up)
                * neutral * Quaternion.AngleAxis(angles.y, Vector3.right);
        }
    }
}
