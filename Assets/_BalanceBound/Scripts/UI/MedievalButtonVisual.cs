using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BalanceBound.UI
{
    public sealed class MedievalButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Button button;
        private Image plate, cursor;
        private Text label;
        private Sprite normal, selected;
        private bool hovering, focused, pressing, previousEnabled;
        private Text[] captions;
        private Color[] captionColors;
        public void ConfigureCaptions(params Text[] text)
        {
            captions = text; captionColors = new Color[text.Length];
            for (int i = 0; i < text.Length; i++) captionColors[i] = text[i].color;
            Apply();
        }
        public void Configure(Button control, Image background, Image arrow, Text text, Sprite idle, Sprite highlight)
        {
            button = control; plate = background; cursor = arrow; label = text; normal = idle; selected = highlight;
            focused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Apply();
        }
        private void Update() { if (button != null && previousEnabled != button.interactable) Apply(); }
        private void Apply()
        {
            if (button == null) return;
            previousEnabled = button.interactable;
            bool active = button.interactable && (hovering || focused);
            plate.sprite = active ? selected : normal;
            plate.color = !button.interactable ? new Color(0.55f, 0.55f, 0.6f) : pressing ? new Color(0.82f, 0.78f, 0.68f) : Color.white;
            label.color = active ? new Color(0.1f, 0.085f, 0.065f) : button.interactable ? new Color(0.79f, 0.79f, 0.82f) : new Color(0.4f, 0.42f, 0.46f);
            if (captions != null) for (int i = 0; i < captions.Length; i++)
                captions[i].color = active ? new Color(0.1f, 0.085f, 0.065f) : captionColors[i];
            cursor.enabled = active;
        }
        public void OnPointerEnter(PointerEventData data) { hovering = true; Apply(); }
        public void OnPointerExit(PointerEventData data) { hovering = pressing = false; Apply(); }
        public void OnSelect(BaseEventData data) { focused = true; Apply(); }
        public void OnDeselect(BaseEventData data) { focused = pressing = false; Apply(); }
        public void OnPointerDown(PointerEventData data) { pressing = true; Apply(); }
        public void OnPointerUp(PointerEventData data) { pressing = false; Apply(); }
    }
}
