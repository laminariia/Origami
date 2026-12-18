using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Tool = Origami.Runtime.FirstPlayable.PaperInk.Tool;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        bool mouseLeft, mouseOrbit, touchDevice, touchOnHud;
        enum TouchMode { Idle, Pending, Single, Pair, WaitForLift }
        TouchMode touchMode;
        Vector2 touchStart, touchSpan;
        int firstContact, secondContact;

        // A press and a release can arrive in the same input update. Polling
        // position only in Update would start such a drag at its destination.
        InputAction mouseButton;
        Vector2? pressPoint, releasePoint;

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            mouseButton = new InputAction("Workshop pointer", InputActionType.PassThrough, "<Mouse>/leftButton");
            mouseButton.performed += SampleButton;
            mouseButton.Enable();
        }

        void SampleButton(InputAction.CallbackContext ctx)
        {
            if (!(ctx.control.device is Mouse device)) return;
            if (ctx.ReadValueAsButton())
            {
                pressPoint = device.position.ReadValue();
                releasePoint = null;
            }
            else releasePoint = device.position.ReadValue();
        }

        void OnDisable()
        {
            mouseButton.performed -= SampleButton;
            mouseButton.Dispose();
            EnhancedTouchSupport.Disable();
            CancelGesture();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelGesture();
        }

        void Update()
        {
            if (!deskCamera || !sheet) return;
            UpdatePresentation();
            float dt = Time.unscaledDeltaTime;
            AdvanceFold(dt);
            keyboardTurn = false;

            // Process a new grab before advancing inertia so the paper under the pointer is
            // exactly the paper that was displayed last frame. Only one device owns a drag.
            if (!ReadTouch()) ReadMouse(Mouse.current, Keyboard.current);
            pressPoint = releasePoint = null;
            ReadKeyboard(Keyboard.current, Mathf.Min(dt, .05f));
            AdvanceView(dt);
        }

        void ReleaseDevices()
        {
            StopMotion();
            pressPoint = releasePoint = null;
            stickerDrag = false;
            mouseLeft = mouseOrbit = touchDevice = orbiting = drawing = paintingSample = false;
            touchMode = TouchMode.Idle;
            paletteDrag = -1;
            lastPanel = null;
            Hover(null);
        }

        public void CancelGesture()
        {
            ReleaseDevices();
            wrongWay = false;
            if (dragging && progress <= 0f) dragging = gesturePinned = false;
            else if (dragging || (snapping && completing)) BeginSnap(false);
        }

        void ReadKeyboard(Keyboard key, float dt)
        {
            if (key == null) return;
            if (key.f1Key.wasPressedThisFrame)
            {
                if (dragging || drawing || orbiting || stickerDrag) CancelGesture();
                menu=Menu.None;
                StopMotion();
                ToggleHelp();
                return;
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                if (helpOpen) ToggleHelp();
                else if (paletteOpen) CancelMarkerPalette();
                else if (confirmRestart) confirmRestart = false;
                else if(menu!=Menu.None)menu=Menu.None;
                else CancelGesture();
                return;
            }
            if (helpOpen) return;
            bool enter = key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame;
            if (!started)
            {
                if (enter)
                {
                    if(menu==Menu.Templates) Choose(WorkshopTemplates.Frog);
                    else {Visit();menu=Menu.Templates;}
                }
                return;
            }
            if (paletteOpen)
            {
                if (enter) ApplyMarkerPalette();
                return;
            }
            if (menu!=Menu.None || !CanAdjustView || mouseLeft || touchMode != TouchMode.Idle) return;
            if (key.backspaceKey.wasPressedThisFrame || (key.ctrlKey.isPressed && key.zKey.wasPressedThisFrame))
            {
                StopMotion();
                UndoStep();
                return;
            }
            if (key.rKey.wasPressedThisFrame || key.homeKey.wasPressedThisFrame) { ResetView(); return; }
            if (key.fKey.wasPressedThisFrame) { Flip(); return; }
            if (key.spaceKey.wasPressedThisFrame)
            {
                StopMotion();
                if (tool!=Tool.Fold) return;
                if (Finished) Jump();
                else AccessibleFold();
                return;
            }
            if (key.digit1Key.wasPressedThisFrame && tool!=Tool.Fold) ReturnTool();
            if (key.digit2Key.wasPressedThisFrame) PickTool(Tool.Pencil);
            if (key.digit3Key.wasPressedThisFrame) { StopMotion(); OpenMarkerPalette(); return; }
            if (key.digit4Key.wasPressedThisFrame) PickTool(Tool.Eraser);

            float speed = (key.shiftKey.isPressed ? 38f : 105f) * dt;
            var orbit = new Vector2(key.rightArrowKey.ReadValue() - key.leftArrowKey.ReadValue(),
                                    key.upArrowKey.ReadValue() - key.downArrowKey.ReadValue());
            float roll = key.qKey.ReadValue() - key.eKey.ReadValue();
            if (orbit != Vector2.zero || roll != 0f)
            {
                keyboardTurn = true;
                spin = Vector3.zero;
                Rotate(RotationDelta(orbit * speed, roll * speed));
            }
            bool zoomIn = key.equalsKey.isPressed || key.numpadPlusKey.isPressed;
            bool zoomOut = key.minusKey.isPressed || key.numpadMinusKey.isPressed;
            if (zoomIn != zoomOut) ZoomBy(Mathf.Exp((zoomIn ? 1f : -1f) * dt * 1.35f));
        }

        void ReadMouse(Mouse mouse, Keyboard key)
        {
            if (mouse == null)
            {
                if (mouseLeft || mouseOrbit) CancelGesture();
                return;
            }
            var p = mouse.position.ReadValue();
            cursor=ToGui(p);
            if (!OnScreen(p))
            {
                if (mouseLeft || mouseOrbit) CancelGesture();
                return;
            }
            bool left = mouse.leftButton.isPressed;
            bool press = pressPoint.HasValue || mouse.leftButton.wasPressedThisFrame;
            bool turn = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            bool turnPress = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            if (stickerDrag) turnPress=false;
            if (turnPress && dragging) { CancelGesture(); return; }
            if (turnPress && !left && !press && !mouseLeft)
            {
                HandleOrbitFrame(p, true, turn, false);
                mouseOrbit = orbiting;
            }
            else if (mouseOrbit)
            {
                OrbitFrame(p, false, turn, left, key != null && key.shiftKey.isPressed, 0f);
                mouseOrbit = orbiting;
            }
            if (press && !mouseOrbit)
            {
                var origin = pressPoint ?? p;
                mouseLeft = OnScreen(origin);
                if (mouseLeft) HandlePointerFrame(origin, true, true);
            }
            if (mouseLeft)
            {
                if (!left || !press || pressPoint != p)
                    HandlePointerFrame(left ? p : releasePoint ?? p, false, left);
                mouseLeft = left;
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f && !left && !InHud(ToGui(p)))
            {
                // Both normalised Input System actions and native 120-unit mouse wheels.
                float ticks = Mathf.Abs(wheel) > 12f ? wheel / 120f : wheel;
                ZoomBy(Mathf.Exp(Mathf.Clamp(ticks, -4f, 4f) * .115f));
            }
            if (PresentationBusy || IsViewMoving || left || mouseOrbit || snapping) Hover(null);
            else if (press || mouse.delta.ReadValue() != Vector2.zero) HoverAtScreen(p);
        }

        static bool OnScreen(Vector2 p) => p.x >= 0f && p.y >= 0f && p.x < Screen.width && p.y < Screen.height;

        public void HandlePointerFrame(Vector2 screen, bool pressed, bool down)
        {
            if (!deskCamera || !sheet || orbiting) return;
            if (!OnScreen(screen))
            {
                if (dragging || drawing || stickerDrag) CancelGesture();
                return;
            }
            var pos = ToGui(screen);
            cursor=pos;
            if(stickerDrag)
            {
                if(!down)DropSticker(screen);
                return;
            }
            if (helpOpen) { if (pressed) HandleHud(pos); return; }
            if (paletteOpen) { HandlePalette(pos, pressed, down); return; }
            if (pressed)
            {
                StopMotion();
                Hover(null);
                if (HandleHud(pos) || InHud(pos) || !CanAdjustView) return;
                // The handle has priority over background props but never over the HUD.
                if (!GrabFold(screen))
                {
                    if (Finished && tool == Tool.Fold && Hit(screen,out _,out _)){Jump();return;}
                    if (tool!=Tool.Fold && OnTray(screen) && !Hit(screen,out _,out _)){ReturnTool();return;}
                    if (TakeToolAtScreen(screen) || tool == Tool.Fold) return;
                    if(!Hit(screen,out _,out _))return;
                    drawing = true;
                    lastPanel = null;
                    paintingSample = false;
                }
            }

            // Always sample the release position. A fast flick can cross the target between
            // the final held frame and button-up, especially at a low rendering frame rate.
            if (dragging) DragFold(screen, !down);
            if (drawing)
            {
                if (InHud(pos)) { lastPanel = null; paintingSample = false; }
                else Paint(screen);
                if (!down) { drawing = paintingSample = false; lastPanel = null; }
            }
        }

        bool ReadTouch()
        {
            var contacts = Touch.activeTouches;
            if (contacts.Count == 0 && !touchDevice) return false;
            if (mouseLeft || mouseOrbit) return false;
            int count = 0;
            Touch a = default, b = default;
            var end = touchStart;
            for (int i = 0; i < contacts.Count; i++)
            {
                var t = contacts[i];
                if (t.phase == TouchPhase.Canceled)
                {
                    CancelGesture();
                    touchMode = TouchMode.WaitForLift;
                    touchDevice = true; // Consume the next empty frame to release the input lock.
                    return true;
                }
                if (t.phase == TouchPhase.Ended)
                {
                    if (t.touchId == firstContact) end = t.screenPosition;
                    continue;
                }
                if (count == 0) a = t;
                if (count == 1) b = t;
                count++;
            }

            if (count == 2 && a.touchId > b.touchId) (a, b) = (b, a);
            if (count == 1 && touchMode == TouchMode.Idle && a.phase != TouchPhase.Began)
                touchMode = TouchMode.WaitForLift;
            bool newSingle = count == 1 && (touchMode == TouchMode.Pending || touchMode == TouchMode.Single)
                && a.touchId != firstContact;
            bool newPair = count == 2 && touchMode == TouchMode.Pair
                && (a.touchId != firstContact || b.touchId != secondContact);
            if (newSingle || newPair)
            {
                CancelGesture();
                touchMode = TouchMode.WaitForLift;
            }
            if (count > 0) firstContact = a.touchId;
            if (count == 2) secondContact = b.touchId;
            HandleTouchFrame(count, count > 0 ? a.screenPosition : end, count == 2 ? b.screenPosition : default);
            touchDevice = count > 0;
            return true;
        }

        // Input adapter supplies contacts in stable ID order. With no contacts, first is
        // the final point from TouchPhase.Ended, just like mouse button-up.
        public void HandleTouchFrame(int count, Vector2 first, Vector2 second)
        {
            if (count == 0)
            {
                if (touchMode == TouchMode.Pending) HandlePointerFrame(touchStart, true, true);
                if (touchMode == TouchMode.Pending || touchMode == TouchMode.Single)
                    HandlePointerFrame(first, false, false);
                if (touchMode == TouchMode.Pair) HandleOrbitFrame(default, false, false, false);
                touchMode = TouchMode.Idle;
                return;
            }
            if (touchMode == TouchMode.WaitForLift) return;
            if (count > 2 || (count == 1 && touchMode == TouchMode.Pair))
            {
                if (touchMode == TouchMode.Pair) HandleOrbitFrame(default, false, false, false);
                else CancelGesture();
                touchMode = TouchMode.WaitForLift;
                return;
            }
            if (count == 2 && stickerDrag) { CancelGesture(); touchMode=TouchMode.WaitForLift;return; }
            if (count == 2) { TwoFingers(first, second); return; }

            if (touchMode == TouchMode.Idle)
            {
                // Defer a dab until the first finger moves or lifts.
                // This stops the leading finger of a pinch from leaving a dot in marker mode.
                touchStart = first;
                touchOnHud = InHud(ToGui(first));
                StopMotion();
                touchMode = TouchMode.Pending;
            }
            if (touchMode == TouchMode.Pending)
            {
                if (!touchOnHud && (first - touchStart).sqrMagnitude < 16f) return;
                HandlePointerFrame(touchStart, true, true);
                touchMode = TouchMode.Single;
            }
            HandlePointerFrame(first, false, true);
        }

        void TwoFingers(Vector2 first, Vector2 second)
        {
            var center = (first + second) * .5f;
            var span = second - first;
            if (touchMode != TouchMode.Pair)
            {
                if (touchMode == TouchMode.Single || touchMode == TouchMode.Pending)
                {
                    if (touchOnHud) { paletteDrag = -1; touchMode = TouchMode.WaitForLift; return; }
                    CancelGesture();
                }
                if (InHud(ToGui(first)) || InHud(ToGui(second)) || !CanAdjustView)
                {
                    touchMode = TouchMode.WaitForLift;
                    return;
                }
                HandleOrbitFrame(center, true, true, false);
                touchMode = orbiting ? TouchMode.Pair : TouchMode.WaitForLift;
            }
            else
            {
                float twist = 0f;
                if (span.sqrMagnitude > 24f * 24f && touchSpan.sqrMagnitude > 24f * 24f)
                {
                    ZoomBy(span.magnitude / touchSpan.magnitude);
                    twist = Vector2.SignedAngle(touchSpan, span);
                }
                OrbitFrame(center, false, true, false, false, twist);
            }
            touchSpan = span;
        }
    }
}
