using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IPLLegends.Presentation
{
    /// <summary>Attach to a raycastable UI Image that acts as the batting swipe pad.</summary>
    public sealed class BattingDirectionPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, Min(10f)] private float minimumSwipePixels = 35f;
        public event Action<ShotDirection> DirectionSelected;

        private Vector2 pointerDownPosition;
        private bool tracking;

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerDownPosition = eventData.position;
            tracking = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!tracking) return;
            tracking = false;
            var delta = eventData.position - pointerDownPosition;
            if (delta.sqrMagnitude < minimumSwipePixels * minimumSwipePixels) return;
            DirectionSelected?.Invoke(ShotDirectionClassifier.Classify(delta, minimumSwipePixels));
        }

        private void OnDisable() { tracking = false; }
    }
}
