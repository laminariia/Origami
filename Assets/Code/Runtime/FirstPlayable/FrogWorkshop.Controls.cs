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
        // A recorded walkthrough owns its virtual mouse even if another window takes focus.
        internal Mouse ReplayMouse { get; set; }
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
            if (!(ctx.control.device is Mouse device) || ReplayMouse!=null && device!=ReplayMouse) return;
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
            if (!focused && ReplayMouse==null) CancelGesture();
        }

        void Update()
        {
            if (!deskCamera || !sheet || leaving) return;
            if(!ClaimOpen&&!journal&&!naming)UpdatePresentation();
            float dt = Time.unscaledDeltaTime;
            AdvanceFold(dt);
            keyboardTurn = false;

            // Process a new grab before advancing inertia so the paper under the pointer is
            // exactly the paper that was displayed last frame. Only one device owns a drag.
            var overlay=(ClaimOpen,naming,journal,deletePrompt,paletteOpen,confirmRestart,helpOpen,menu);
            if (ReplayMouse!=null) ReadMouse(ReplayMouse,null);
            else if (!ReadTouch()) ReadMouse(Mouse.current, Keyboard.current);
            pressPoint = releasePoint = null;
            if(ReplayMouse==null && overlay==(ClaimOpen,naming,journal,deletePrompt,paletteOpen,confirmRestart,helpOpen,menu))
                ReadKeyboard(Keyboard.current, Mathf.Min(dt, .05f));
            else
                pendingOverlayKey=KeyCode.None;
            if(!ClaimOpen&&!journal&&!naming)AdvanceView(dt);
        }

        void ReleaseDevices()
        {
            pressingClaim=draggingName=false;
            StopMotion();
            pressPoint = releasePoint = null;
            emptyCandidate=dragRail=false;lastEmptyTime=-1;
            stickerDrag = false;
            if(drawing)FinishStroke();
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

        Rect focus;
        bool Focused(Rect r)=>focus==r;

        void FocusNext(bool backwards)
        {
            var targets=new System.Collections.Generic.List<Rect>();
            if(paletteOpen){targets.Add(BlackSwatch);targets.Add(PaletteConfirm);}
            else if(menu==Menu.Templates)
            {
                for(int i=0;i<inventory.Available.Count;i++)
                    targets.Add(Entry(i));
                targets.Add(Templates);
            }
            else if(menu==Menu.Supplies)
            {
                targets.Add(Tab(0));targets.Add(Tab(1));
                if(AlbumSupplies)
                {
                    for(int i=0;i<SupplyCount;i++)
                    {
                        targets.Add(SupplyRow(i));
                        if(stickers&&HasBadge(i))targets.Add(RemoveBadge(i));
                    }
                }
                else if(!stickers){targets.Add(Tile(0));targets.Add(Tile(1));}
                else if(foil){listOffset=0;targets.Add(Tile(0));if(stickerPlaced)targets.Add(RemoveFoil);}
                targets.Add(Supplies);
            }
            else
            {
                if(tool!=Tool.Fold)
                {
                    for(int i=0;i<3;i++)targets.Add(SizeDot(i));
                    if(tool!=Tool.Eraser)targets.Add(PaintButton);
                    targets.Add(CloseTool);
                }
                if(editing==null)targets.Add(Templates);
                if(started&&!TurtleLesson)targets.Add(Supplies);
                if(editing==null)targets.Add(NotebookButton);
                if(started)targets.Add(Turn);
                if(ShowFaceButtons){targets.Add(Choice(0));targets.Add(Choice(1));}
                targets.Add(LeaveButton);
                if(ShowAstraButton)targets.Add(AstraButton);
                if(CanSave)targets.Add(SaveButton);
            }
            int index=targets.IndexOf(focus);
            if(index<0&&backwards)index=0;
            focus=targets[(index+(backwards?-1:1)+targets.Count)%targets.Count];
        }

        void ReadKeyboard(Keyboard key, float dt)
        {
            if(ClaimOpen||naming||journal){OverlayKeys(key);return;}
            if (key == null || leaving) return;
            if(RetryPiece)
            {
                if(key.escapeKey.wasPressedThisFrame)LeaveWorkshop();
                else if(key.enterKey.wasPressedThisFrame||key.numpadEnterKey.wasPressedThisFrame)LeaveWorkshop(addPiece:true);
                return;
            }
            if(GUIUtility.keyboardControl!=0)return;
            if (!helpOpen&&!confirmRestart&&!paletteOpen&&menu==Menu.None&&key.ctrlKey.isPressed && key.zKey.wasPressedThisFrame)
            {
                // Leave native input controls in charge of their own editing history.
                if (UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject) return;
                foreach (var doc in FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None))
                    if (doc.rootVisualElement?.panel?.focusController?.focusedElement != null) return;
                if (!mouseLeft && touchMode == TouchMode.Idle) UndoEdit();
                return;
            }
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
                focus=default;
                if (helpOpen) ToggleHelp();
                else if (paletteOpen) { CancelMarkerPalette(); ReturnTool(); }
                else if (confirmRestart) confirmRestart = false;
                else if(menu!=Menu.None){focus=menu==Menu.Templates?Templates:Supplies;menu=Menu.None;}
                else if (tool!=Tool.Fold) { CancelGesture(); ReturnTool(); }
                else if (editing!=null && CanAdjustView) EndEditing(false);
                else if (ReturnToChapter!=null && (!started || CanAdjustView)) LeaveWorkshop();
                else CancelGesture();
                return;
            }
            if (helpOpen){if(key.enterKey.wasPressedThisFrame)ToggleHelp();return;}
            if(confirmRestart)
            {
                if(key.tabKey.wasPressedThisFrame)focus=focus==KeepWork?StartOver:KeepWork;
                if(key.enterKey.wasPressedThisFrame||key.numpadEnterKey.wasPressedThisFrame)
                {
                    HandleHud(focus==StartOver?StartOver.center:KeepWork.center);
                    focus=default;
                }
                return;
            }
            bool enter = key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame;
            if(!mouseLeft&&!dragging&&!drawing&&!stickerDrag)
            {
                if(key.tabKey.wasPressedThisFrame){FocusNext(key.shiftKey.isPressed);return;}
                if(enter&&focus.width>0)
                {
                    var point=focus.center;
                    focus=default;
                    if(paletteOpen)HandlePalette(point,true,false);
                    else if(menu==Menu.Supplies&&stickers&&(AlbumSupplies||Tile(0).Contains(point)))
                    {
                        if(HandleHud(point)&&stickerDrag)
                            DropSticker(new Vector2(Screen.width/2f,Screen.height/2f));
                    }
                    else HandleHud(point);
                    return;
                }
            }
            if (!started)
            {
                if (enter)
                {
                    if(menu==Menu.Templates) Choose(inventory.Available[0]);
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
            if (key.backspaceKey.wasPressedThisFrame)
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
            if(menu==Menu.Supplies&&ToGui(p)!=cursor)focus=default;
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
            if (wheel != 0f && !left && !press)
            {
                // Both normalised Input System actions and native 120-unit mouse wheels.
                float ticks = Mathf.Abs(wheel) > 12f ? wheel / 120f : wheel;
                HandleWheel(p,ticks);
            }
            if (PresentationBusy || IsViewMoving || left || mouseOrbit || snapping) Hover(null);
            else if (press || mouse.delta.ReadValue() != Vector2.zero) HoverAtScreen(p);
        }

        public void HandleWheel(Vector2 screen,float ticks)
        {
            if(ClaimOpen){ScrollAward(ticks);return;}
            if(naming)return;
            var pos=ToGui(screen);
            if(journal)
            {
                if(!deletePrompt&&MaxFirst>0&&Spread.Contains(pos)&&pos.x<Rail.xMax)
                {
                    firstRow=Mathf.Clamp(firstRow-(int)Mathf.Sign(ticks)*Mathf.CeilToInt(Mathf.Abs(ticks)),0,MaxFirst);
                    LoadVisiblePrints();
                    focus=default;
                }
                return;
            }
            if(menu==Menu.Supplies&&Page.Contains(pos)&&!helpOpen&&!paletteOpen&&!confirmRestart)
                listOffset=Mathf.Clamp(listOffset-ticks*64,0,MaxOffset);
            else if(menu==Menu.None&&!InHud(pos))
                ZoomBy(Mathf.Exp(Mathf.Clamp(ticks,-4f,4f)*.115f));
        }

        static bool OnScreen(Vector2 p) => p.x >= 0f && p.y >= 0f && p.x < Screen.width && p.y < Screen.height;

        public void HandlePointerFrame(Vector2 screen, bool pressed, bool down)
        {
            if (!deskCamera || !sheet || orbiting || leaving) return;
            if (!OnScreen(screen))
            {
                emptyCandidate=dragRail=false;lastEmptyTime=-1;
                if (dragging || drawing || stickerDrag) CancelGesture();
                return;
            }
            var pos = ToGui(screen);
            cursor=pos;
            // The journal entry is final. A failed return must retry the same piece.
            if(RetryPiece)
            {
                if(pressed&&LeaveButton.Contains(pos))LeaveWorkshop();
                else if(pressed&&SaveButton.Contains(pos))LeaveWorkshop(addPiece:true);
                return;
            }
            if(ClaimOpen){AwardPointer(pos,pressed,down);return;}
            if(naming){if(pressed)NamingClick(pos);return;}
            if(pressed&&Time.unscaledTime<ignoreClaimUntil&&ClaimButton.Contains(pos))return;
            if(pressed&&(drawing||dragging||stickerDrag))return;
            if(pressed)focus=default;
            if(journal)
            {
                if(pressed)JournalClick(pos);
                else if(dragRail)ScrollRail(pos);
                if(!down)dragRail=false;
                return;
            }
            if(!touchDevice&&touchMode==TouchMode.Idle)TrackEmptyClick(screen,pressed,down);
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
                if(tool!=Tool.Fold&&InHud(pos)&&!Brush.Contains(pos)&&!confirmRestart)
                    ReturnTool();
                if (HandleHud(pos) || InHud(pos) || !CanAdjustView) return;
                // The handle has priority over background props but never over the HUD.
                if (!GrabFold(screen))
                {
                    if (Finished && tool == Tool.Fold && Hit(screen,out _,out _)){Jump();return;}
                    if (TakeToolAtScreen(screen) || tool == Tool.Fold) return;
                    if(!Hit(screen,out _,out _)){ReturnTool();return;}
                    strokeLesson=Cue;
                    ink.BeginStroke();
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
                if (!down) FinishStroke();
            }
        }

        Lesson strokeLesson;
        void FinishStroke()
        {
            drawing=paintingSample=false;
            lastPanel=null;
            var restore=ink.EndStroke();
            if(restore==null)return;
            var lesson=strokeLesson;
            if(lesson==Cue){Remember(restore);return;}
            // Undoing a practice mark must not leave the eraser lesson with a blank sheet.
            Remember(()=>
            {
                restore();
                if(Cue==Lesson.None||Cue==Lesson.Done||!Finished)return;
                Cue=lesson;
                if(tool==Tool.Fold)ShowLessonTools();
            });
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
