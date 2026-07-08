using UnityEngine;
using UnityEngine.EventSystems;

namespace TankRemake
{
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