using UnityEngine;
using UnityEngine.InputSystem;

namespace Origami.Runtime.Sunroom
{
    [RequireComponent(typeof(Camera))]
    public sealed class SeatedView : MonoBehaviour
    {
        [SerializeField, Range(0, 12)] float yaw = 4;
        [SerializeField, Range(0, 6)] float pitch = 2;
        [SerializeField, Range(0, .6f)] float deadZone = .16f;
        [SerializeField, Min(.01f)] float responseSeconds = .14f;

        Camera eyes;
        Vector2 sensor;
        float aspect;
        Vector3 home;
        Vector2 offset;

        public Vector2 LookOffset => offset;

        void Awake()
        {
            eyes = GetComponent<Camera>();
            home = transform.localEulerAngles;
            sensor = eyes.sensorSize;
            FitWindow();
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            // Pick against the frame under the pointer, before LateUpdate changes the view.
            Vector2 point = mouse.position.ReadValue();
            if (eyes.pixelRect.Contains(point) &&
                Physics.Raycast(eyes.ScreenPointToRay(point), out var hit, eyes.farClipPlane))
            {
                var tray = hit.collider.GetComponentInParent<TrayRoll>();
                if (tray) tray.Roll();
            }
        }

        float Deflection(float value)
        {
            float distance = Mathf.InverseLerp(deadZone, 1, Mathf.Abs(value));
            return Mathf.Sign(value) * Mathf.SmoothStep(0, 1, distance);
        }

        void FitWindow()
        {
            // Open above the window sill on narrow displays. Keep the lower ray at the cuffs.
            aspect = eyes.aspect;
            float minWidth = 2 * eyes.focalLength * Mathf.Tan(46 * Mathf.Deg2Rad);
            float height = Mathf.Max(sensor.y, minWidth / aspect);
            eyes.sensorSize = new Vector2(sensor.x, height);
            eyes.lensShift = Vector2.up * (.5f * (1 - sensor.y / height));
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(eyes.aspect, aspect)) FitWindow();
            var mouse = Mouse.current;
            if (mouse == null || !eyes.pixelRect.Contains(mouse.position.ReadValue())) return;
            Vector2 pointer = eyes.ScreenToViewportPoint(mouse.position.ReadValue());
            var target = new Vector2(yaw * Deflection(2 * pointer.x - 1),
                                     pitch * Deflection(2 * pointer.y - 1));
            offset = Vector2.Lerp(offset, target, 1 - Mathf.Exp(-Time.deltaTime / responseSeconds));
            if ((offset - target).sqrMagnitude < 1e-6f) offset = target;
            transform.localRotation = Quaternion.Euler(home.x - offset.y, home.y + offset.x, 0);
        }
    }
}
