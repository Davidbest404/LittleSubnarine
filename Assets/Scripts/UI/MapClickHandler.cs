using UnityEngine;
using UnityEngine.EventSystems;

public class MapClickHandler : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private RectTransform mapArea;

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("[MapClick]  лик дошЄл!");
        if (MapView.Instance == null || mapArea == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            mapArea, eventData.position, eventData.pressEventCamera, out Vector2 local);

        MapView.Instance.TogglePin(local);
    }
}