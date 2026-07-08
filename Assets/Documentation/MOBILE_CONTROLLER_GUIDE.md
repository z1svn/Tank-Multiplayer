# The Ultimate Guide to Unity Mobile Controls: Input System Integration & Touch Interface Migration

This comprehensive guide is designed to walk you through the architecture, design, and implementation of high-performance mobile touch controls in **Unity 6**. It details how to bridge on-screen touch interfaces (virtual joysticks and buttons) with the **New Input System**, ensuring smooth multi-touch response and zero control conflicts for cross-platform play.

---

## Part 1: The Mobile Landscape & Core Concepts

Migrating a desktop-first keyboard/mouse game to mobile touchscreens involves far more than simply mapping buttons to keys. Touchscreens introduce unique physical, structural, and logical constraints that must be handled gracefully.

### 1. The Screen as a Controller: Ergonomics & safe Areas
On a desktop or console, the player has physical keys and sticks that provide tactile feedback. On mobile, the screen serves as both the display and the input canvas:
* **Glass Latency & Lack of Tactile Feedback:** Players cannot feel where their thumbs are. Input areas must be large, forgiving, and positioned precisely in standard "thumb zones."
* **Aspect Ratios & Safe Areas:** Modern mobile devices have notches, camera cutouts, and rounded corners. Essential UI and virtual controls must be anchored inside the **Safe Area** to prevent physical obstruction by the device frame or player hands.
* **Canvas Scaling:** A layout that works on a 6-inch phone will feel cramped on a 12-inch tablet unless the Canvas scales dynamically based on DPI and screen dimensions.

---

### 2. The Multi-Touch Dilemma: Avoiding Control Conflicts

In a twin-stick shooter like *Tank Arena*, players need to drive with one thumb, aim/shoot with the other thumb, and occasionally tap a dedicated fire or special ability button. This introduces a major logical challenge:

#### The Mouse-Touch Conflict (Double-Fire Bug)
In Unity, a single tap or drag on a touchscreen is automatically registered as a mouse click/position.
1. If the player presses a virtual joystick, Unity detects a "touch down" at those coordinates.
2. If your desktop aiming code looks at the "pointer position" (mouse position) and triggers a shot on left-click, the player touching the virtual joystick will cause the tank to instantly aim and fire directly at the joystick!
3. **The Solution:** We must detect when a player is actively interacting with *virtual mobile controls* and suppress desktop-style mouse/pointer callbacks during that period.

```
                  [ Player Screen Touch ]
                             │
              ┌──────────────┴──────────────┐
              ▼                             ▼
   [ Over Virtual Joystick? ]     [ Over Empty Screen Space? ]
              │                             │
              ▼                             ▼
    Reads drag direction.         Failsafe mouse emulation.
   SUPPRESSES desktop mouse       Allows standard mouse/raycast aiming.
    inputs to prevent fire!
```

---

### 3. State-Driven Hybrid Input Model

Instead of maintaining separate scripts or scenes for mobile and desktop, *Tank Arena* implements a **Hybrid Input Model** inside `TankInput.cs`. It acts as an orchestrator that dynamically switches or falls back between inputs:

* **Movement Fallback:**
  $$\text{Move Vector} = \begin{cases} \vec{V}_{\text{Joystick}} & \text{if Left Joystick is actively dragged} \\ \vec{V}_{\text{InputSystem}} & \text{if Keyboard (WASD) or Gamepad is used} \end{cases}$$
* **Aiming Fallback:**
  $$\text{Aim Target} = \begin{cases} \text{Tank Position} + (\vec{D}_{\text{Right Joystick}} \times \text{Distance}) & \text{if Right Joystick is active} \\ \text{Screen-to-Ground Raycast Intersection} & \text{if Mouse/Cursor is active} \end{cases}$$
* **Firing Suppression:**
  If *any* virtual mobile control is in use, standard screen-tap firing (mouse button simulation) is completely disabled. Firing is restricted strictly to dragging the Right Joystick past a deadzone, or tapping the dedicated Virtual Fire Button.

---

## Part 2: Step-by-Step Manual Implementation Guide

This section outlines how the mobile control system is integrated into *Tank Arena*. It provides the full code and setup instructions for recreating the components from scratch.

---

### Step 1: Building the Virtual Joystick Component

The Virtual Joystick is a lightweight, UI-driven touch control. It consists of a static background and a draggable knob that is restricted to a maximum pixel radius.

#### UI Structure:
```
[VirtualJoystick GameObject] <-- RectTransform, Image (Background Ring)
    └── [Knob (Child)]       <-- RectTransform, Image (Center Joystick Knob)
```

Create a script named `VirtualJoystick.cs` and implement the standard Unity pointer event handlers (`IDragHandler`, `IPointerDownHandler`, `IPointerUpHandler`):

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

namespace TankRemake
{
    /// <summary>
    /// A custom touch joystick that handles pointer dragging on mobile screens.
    /// Exposes a normalized Vector2 direction to represent player input.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float dragRange = 80f;

        /// <summary>The current normalized input direction (clamped between 0 and 1).</summary>
        public Vector2 InputDirection { get; private set; }

        private void Awake()
        {
            if (background == null)
                background = GetComponent<RectTransform>();
            if (knob == null && transform.childCount > 0)
                knob = transform.GetChild(0).GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null || knob == null)
                return;

            Vector2 position;
            // Convert screen touch coordinates into localized coordinates relative to the background ring
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out position))
            {
                float distance = position.magnitude;
                Vector2 direction = position.normalized;

                // Clamp the knob's physical position to the maximum allowed range
                float clampedDistance = Mathf.Min(distance, dragRange);
                knob.anchoredPosition = direction * clampedDistance;

                // Expose the normalized direction (0 to 1 magnitude)
                InputDirection = direction * (clampedDistance / dragRange);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // Reset state when the player lifts their thumb
            InputDirection = Vector2.zero;
            if (knob != null)
                knob.anchoredPosition = Vector2.zero;
        }

        private void OnDisable()
        {
            InputDirection = Vector2.zero;
            if (knob != null)
                knob.anchoredPosition = Vector2.zero;
        }
    }
}
```

---

### Step 2: Building the Virtual Button Component

The Virtual Button handles discrete on-screen events (such as a firing trigger or turbo boost). It updates a simple boolean flag while pressed and scales slightly to provide visual juice.

#### UI Structure:
```
[VirtualButton GameObject] <-- RectTransform, Image (Button Graphic), VirtualButton.cs
```

Create a script named `VirtualButton.cs`:

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

namespace TankRemake
{
    /// <summary>
    /// A custom touch button that detects pressed states and shrinks slightly when clicked for visual feedback.
    /// </summary>
    public class VirtualButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool IsPressed { get; private set; }

        [SerializeField] private Vector3 pressedScale = new Vector3(0.9f, 0.9f, 0.9f);
        private Vector3 _originalScale;

        private void Awake()
        {
            _originalScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            transform.localScale = Vector3.Scale(_originalScale, pressedScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsPressed = false;
            transform.localScale = _originalScale;
        }

        private void OnDisable()
        {
            IsPressed = false;
            transform.localScale = _originalScale;
        }
    }
}
```

---

### Step 3: Implementing the Hybrid Orchestrator (`TankInput.cs`)

This is the brain of the input system. It binds New Input System actions (WASD, mouse-aim, gamepad) and blends them dynamically with any `VirtualJoystick` and `VirtualButton` instances found in the active scene.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankRemake
{
    /// <summary>
    /// Reads raw player input using Unity's NEW Input System and blends it with
    /// mobile virtual controls to provide seamless, cross-platform inputs.
    /// </summary>
    public class TankInput : MonoBehaviour
    {
        [Tooltip("The .inputactions asset containing a 'Gameplay' action map with Move/Aim/Fire.")]
        [SerializeField] private InputActionAsset controls;

        // Cached individual actions from the "Gameplay" map.
        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _fireAction;

        // References to virtual controls for mobile compatibility.
        private VirtualJoystick _leftJoystick;
        private VirtualJoystick _rightJoystick;
        private VirtualButton _fireButton;

        private void Awake()
        {
            if (controls == null)
            {
                Debug.LogWarning("[TankInput] No InputActionAsset assigned.");
                return;
            }

            _gameplayMap = controls.FindActionMap("Gameplay", throwIfNotFound: false);
            if (_gameplayMap == null)
            {
                Debug.LogWarning("[TankInput] Could not find a 'Gameplay' action map.");
                return;
            }

            _moveAction = _gameplayMap.FindAction("Move", throwIfNotFound: false);
            _aimAction = _gameplayMap.FindAction("Aim", throwIfNotFound: false);
            _fireAction = _gameplayMap.FindAction("Fire", throwIfNotFound: false);
        }

        private void Start()
        {
            // Dynamically search the scene for mobile on-screen controls (handles runtime additions/removals)
            var joysticks = FindObjectsByType<VirtualJoystick>(FindObjectsInactive.Include);
            foreach (var js in joysticks)
            {
                if (js.name.Contains("Left") || js.name.Contains("Move"))
                    _leftJoystick = js;
                else if (js.name.Contains("Right") || js.name.Contains("Aim"))
                    _rightJoystick = js;
            }

            _fireButton = FindAnyObjectByType<VirtualButton>(FindObjectsInactive.Include);
        }

        private void OnEnable() => _gameplayMap?.Enable();
        private void OnDisable() => _gameplayMap?.Disable();

        /// <summary>Movement direction on the ground plane (x = strafe, y = forward).</summary>
        public Vector2 MoveAxis
        {
            get
            {
                // Priority 1: Mobile Virtual Joystick
                if (_leftJoystick != null && _leftJoystick.InputDirection.sqrMagnitude > 0.001f)
                    return _leftJoystick.InputDirection;

                // Priority 2: Physical Device (Keyboard WASD / Gamepad Left Stick)
                return _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        /// <summary>True while the fire button is held down.</summary>
        public bool FireHeld
        {
            get
            {
                // Aiming joystick acts as an autoshot trigger if pushed past a deadzone
                bool mobileFire = (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.15f) || 
                                  (_fireButton != null && _fireButton.IsPressed);

                // CRITICAL EXCLUSION: If any on-screen controls are being actively touched,
                // we bypass mouse-click firing to prevent pointer emulation bugs.
                bool isUsingVirtualControls = (_leftJoystick != null && _leftJoystick.InputDirection.sqrMagnitude > 0.001f) ||
                                             (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.001f) ||
                                             (_fireButton != null && _fireButton.IsPressed);

                if (isUsingVirtualControls)
                {
                    return mobileFire;
                }

                // If not using touch interfaces, fall back to mouse click / gamepad trigger
                return mobileFire || (_fireAction != null && _fireAction.IsPressed());
            }
        }

        /// <summary>
        /// Converts the on-screen aim position into a point on the ground (the y = 0 plane).
        /// Handles both direct twin-stick vector aiming and screen raycasting.
        /// </summary>
        public bool TryGetAimPoint(Camera cam, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;

            // Priority 1: If using the right virtual joystick, project direction directly relative to tank body
            if (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.01f)
            {
                Vector2 aimDir = _rightJoystick.InputDirection;
                worldPoint = transform.position + new Vector3(aimDir.x, 0f, aimDir.y) * 15f;
                return true;
            }

            // Priority 2: Classical mouse-aim raycast
            if (cam == null || _aimAction == null)
                return false;

            Vector2 screenPos = _aimAction.ReadValue<Vector2>();
            Ray ray = cam.ScreenPointToRay(screenPos);

            Plane ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float distance))
            {
                worldPoint = ray.GetPoint(distance);
                return true;
            }

            return false;
        }
    }
}
```

---

## Part 3: UI Layout & Canvas Configuration

To guarantee that your touch controls behave identically on all screen sizes, configure the Unity Canvas with the following layout standards:

### 1. Canvas Setup
1. Create an in-scene **Canvas** named `MobileOverlayCanvas`.
2. Add a **Canvas Scaler** component to it:
   * Set **UI Scale Mode** to **Scale With Screen Size**.
   * Set **Reference Resolution** to `1920` x `1080` (Standard 16:9 Landscape).
   * Set **Screen Match Mode** to **Match Width Or Height**.
   * Set the **Match** slider to `0.5` (Balances scaling evenly between landscape-wide and portrait-high aspects).

---

### 2. Left Joystick Placement (Movement)
1. Add an empty GameObject child to `MobileOverlayCanvas` named `LeftJoystickArea`.
2. Set its RectTransform **Anchor** to **Bottom-Left**.
3. Set its **Pivot** to `(0, 0)`.
4. Position it at `X: 80, Y: 80` (offset comfortably from the bezel).
5. Attach the `VirtualJoystick` script. Assign the local `LeftJoystickArea` background and its inner `Knob` child image into their respective script fields.

---

### 3. Right Joystick Placement (Aim & Shoot)
1. Add an empty GameObject child to `MobileOverlayCanvas` named `RightJoystickArea`.
2. Set its RectTransform **Anchor** to **Bottom-Right**.
3. Set its **Pivot** to `(1, 0)`.
4. Position it at `X: -80, Y: 80`.
5. Attach the `VirtualJoystick` script. Set the name to contain `"Right"` or `"Aim"`.
6. Ensure the knob and background references are linked in the inspector.

---

### 4. Failsafe Fire Button (Optional)
If your game design favors a dedicated fire button alongside movement joysticks (rather than twin-stick drag-to-shoot):
1. Create a UI Button child under `MobileOverlayCanvas` named `VirtualFireButton`.
2. Set its **Anchor** to **Bottom-Right** and position it slightly above/beside the Right Joystick (e.g., `X: -280, Y: 180`).
3. Attach the `VirtualButton` script.

---

## Part 4: Testing & Device Simulation

Testing touch controls inside the standard Unity Game View is challenging because the mouse pointer simulates only a single tap. To validate multi-touch and proper mobile layout:

### 1. The Device Simulator
1. Open the **Device Simulator** tab via **Window > General > Device Simulator** (or switch your Game View top-left dropdown from "Game" to "Simulator").
2. Select a target device (e.g., *iPad Pro*, *Samsung Galaxy S22*, or *iPhone 15 Pro*).
3. Check the **Safe Area** overlay toggle. Ensure the joysticks reside fully inside the highlighted safe boundaries.
4. Rotate the simulator to verify that the Canvas Scaler successfully handles screen-flipping transitions.

### 2. Multi-Touch Simulation
* To simulate multi-touch in the Unity Editor with a mouse, use the **Input System Debugger** (`Window > Analysis > Input Debugger`) to track virtual touch indices.
* For actual device debugging, use **Unity Remote** connected via USB. Ensure the **Active Input Handling** project setting is configured to **Both** so that Editor-driven mouse emulation is allowed during remote gameplay testing.
