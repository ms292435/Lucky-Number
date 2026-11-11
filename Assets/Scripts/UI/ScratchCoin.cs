using UnityEngine;
using UnityEngine.EventSystems;

namespace LuckyNumber
{
    /// <summary>
    /// La pièce qui sert à gratter : on l'attrape (clic maintenu), on la fait glisser sur les ronds gris,
    /// elle gratte sous son centre ; relâchée, elle revient à sa place à côté du ticket.
    /// </summary>
    public class ScratchCoin : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        [SerializeField] ScratchTicketView view;

        RectTransform rect;
        bool held;

        void Awake() => rect = (RectTransform)transform;

        public void OnPointerDown(PointerEventData e)
        {
            if (view == null || !view.CanScratch) return;
            held = true;
            transform.SetAsLastSibling(); // la pièce passe au-dessus du ticket
            Follow(e);
        }

        public void OnBeginDrag(PointerEventData e) { }

        public void OnDrag(PointerEventData e)
        {
            if (held) Follow(e);
        }

        public void OnEndDrag(PointerEventData e) => Release();
        public void OnPointerUp(PointerEventData e) => Release();

        void Follow(PointerEventData e)
        {
            if (rect.parent is RectTransform parent &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local))
                rect.anchoredPosition = local;
            view.ScratchAt(e.position, e.pressEventCamera);
        }

        void Release()
        {
            if (!held) return;
            held = false;
            view.ReturnCoin();
        }
    }
}
