using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIManager : Singleton<UIManager>
{
    [Header("References")]
    public UIContextMenu EntityContextMenu;
    public UITool UITool;

    [Header("Helpers")]
    [SerializeField] private Transform[] raycastIgnoredObjects;

    private readonly List<RaycastResult> _raycastResults = new();
    private readonly PointerEventData _pointerData = new(EventSystem.current);

    public bool IsOverUI()
    {
        _pointerData.position = InputManager.Instance.MousePosition;
        EventSystem.current.RaycastAll(_pointerData, _raycastResults);
        for (int i = _raycastResults.Count - 1; i >= 0; i--)
        {
            foreach (Transform ignoredObject in raycastIgnoredObjects)
            {
                if (_raycastResults[i].gameObject.transform.IsChildOf(ignoredObject))
                {
                    _raycastResults.RemoveAt(i);
                }
            }
        }
        return _raycastResults.Count > 0;
    }
}