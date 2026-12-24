using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIResizeHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public BoundsHandleDirection Direction;
    [SerializeField] private UIResizeBounds _resizeBounds;
    [SerializeField] private RectTransform _rectTransform;

    public void OnBeginDrag(PointerEventData eventData)
    {
        _resizeBounds.BeginDrag(Direction);
    }

    public void OnDrag(PointerEventData eventData)
    {
        _resizeBounds.Drag(Direction, eventData.position);
    }
}