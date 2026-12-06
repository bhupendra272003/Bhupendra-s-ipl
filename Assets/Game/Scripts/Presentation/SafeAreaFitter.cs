using UnityEngine;
namespace IPLLegends.Presentation
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private void Awake() { rectTransform = GetComponent<RectTransform>(); ApplySafeArea(); }
        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplySafeArea();
        }
        private void ApplySafeArea()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Mathf.Max(1, Screen.width); min.y /= Mathf.Max(1, Screen.height);
            max.x /= Mathf.Max(1, Screen.width); max.y /= Mathf.Max(1, Screen.height);
            rectTransform.anchorMin = min; rectTransform.anchorMax = max;
            rectTransform.offsetMin = Vector2.zero; rectTransform.offsetMax = Vector2.zero;
        }
    }
}
