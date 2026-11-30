using UnityEngine;
using UnityEngine.UI;

namespace DoNotStray
{
    public sealed class ResourceMeter : MonoBehaviour
    {
        [SerializeField] Image fillImage;
        [SerializeField] RectTransform needMarker;

        public void SetValues(int stock, int max, int need)
        {
            float capacity = Mathf.Max(1, max);
            if (fillImage != null)
                fillImage.fillAmount = Mathf.Clamp01(stock / capacity);

            if (needMarker != null)
            {
                float markerPosition = Mathf.Clamp01(need / capacity);
                needMarker.anchorMin = new Vector2(markerPosition, 0f);
                needMarker.anchorMax = new Vector2(markerPosition, 1f);
            }
        }
    }
}
