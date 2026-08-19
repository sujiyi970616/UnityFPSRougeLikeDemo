using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FPSRougeLike.UI
{
    /// <summary>
    /// 简易滑动条 —— 点击/拖拽调整值。
    /// </summary>
    public class SliderDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private float _min, _max;
        private System.Action<float> _onChanged;
        private RectTransform _rt;

        public void Setup(float min, float max, float initial, System.Action<float> onChanged)
        {
            _min = min; _max = max;
            _onChanged = onChanged;
            _rt = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateValue(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateValue(eventData);
        }

        private void UpdateValue(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rt, eventData.position, eventData.pressEventCamera, out Vector2 localPos);

            float width = _rt.rect.width;
            float t = Mathf.Clamp01((localPos.x + width / 2f) / width);
            _onChanged?.Invoke(t);
        }
    }
}
