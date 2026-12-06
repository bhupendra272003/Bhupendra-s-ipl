using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IPLLegends.Presentation
{
    /// <summary>Attach to a raycastable pitch diagram. Drag to set line and length.</summary>
    public sealed class BowlingPitchTargetPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public event Action<float, float> TargetChanged;
        public float Line01 { get; private set; }
        public float Length01 { get; private set; }

        private RectTransform rectTransform;
        private Camera eventCamera;

        private void Awake() { rectTransform = transform as RectTransform; }

        public void OnPointerDown(PointerEventData eventData)
        {
            eventCamera = eventData.pressEventCamera;
            UpdateTarget(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            eventCamera = eventData.pressEventCamera;
            UpdateTarget(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            eventCamera = eventData.pressEventCamera;
            UpdateTarget(eventData.position);
        }

        private void UpdateTarget(Vector2 screenPosition)
        {
            if (rectTransform == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, eventCamera, out local))
                return;

            var rect = rectTransform.rect;
            var x01 = Mathf.Clamp01(Mathf.InverseLerp(rect.xMin, rect.xMax, local.x));
            var y01 = Mathf.Clamp01(Mathf.InverseLerp(rect.yMin, rect.yMax, local.y));

            // Left/right is line; bottom (batter end) is yorker, top (bowler end) is short.
            Line01 = (x01 * 2f) - 1f;
            Length01 = 1f - y01;
            TargetChanged?.Invoke(Line01, Length01);
        }
    }
}
