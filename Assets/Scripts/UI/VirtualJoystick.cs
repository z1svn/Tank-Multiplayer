using UnityEngine;
using UnityEngine.EventSystems;

namespace TankRemake
{
    public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float dragRange = 80f;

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
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out position))
            {
                float distance = position.magnitude;
                Vector2 direction = position.normalized;

                float clampedDistance = Mathf.Min(distance, dragRange);
                knob.anchoredPosition = direction * clampedDistance;

                InputDirection = direction * (clampedDistance / dragRange);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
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