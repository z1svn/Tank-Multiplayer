using UnityEngine;
using UnityEngine.InputSystem;

namespace TankRemake
{
    /// Reads raw player input using Unity's NEW Input System 
    public class TankInput : MonoBehaviour
    {
        [Tooltip("The .inputactions asset containing a 'Gameplay' action map with Move/Aim/Fire.")]
        [SerializeField] private InputActionAsset controls;

        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _fireAction;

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

        private void OnEnable()
        {
            _gameplayMap?.Enable();
        }

        private void OnDisable()
        {
            _gameplayMap?.Disable();
        }

        public Vector2 MoveAxis
        {
            get
            {
                if (_leftJoystick != null && _leftJoystick.InputDirection.sqrMagnitude > 0.001f)
                    return _leftJoystick.InputDirection;
                return _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            }
        }

        public bool FireHeld
        {
            get
            {
                bool mobileFire = (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.15f) || (_fireButton != null && _fireButton.IsPressed);

                bool isUsingVirtualControls = (_leftJoystick != null && _leftJoystick.InputDirection.sqrMagnitude > 0.001f) ||
                                             (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.001f) ||
                                             (_fireButton != null && _fireButton.IsPressed);

                if (isUsingVirtualControls)
                {
                    return mobileFire;
                }

                return mobileFire || (_fireAction != null && _fireAction.IsPressed());
            }
        }

        public bool TryGetAimPoint(Camera cam, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;

            if (_rightJoystick != null && _rightJoystick.InputDirection.sqrMagnitude > 0.01f)
            {
                Vector2 aimDir = _rightJoystick.InputDirection;
                worldPoint = transform.position + new Vector3(aimDir.x, 0f, aimDir.y) * 15f;
                return true;
            }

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
