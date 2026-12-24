using System.Collections.Generic;
using UnityEngine;

public class MoveTool : BaseTool
{
    public override ToolType Type => ToolType.Move;
    private readonly InteractionMove _move = new();


    private bool _isDragToSelect;
    private Vector3 _dragFromPosition;
    private List<Collider2D> _results = new();
    private UITool UITool => UIManager.Instance.UITool;

    public override void Disable()
    {
        _move.End();
        _isDragToSelect = false;
    }

    public override void OnUpdate()
    {
        UpdateDragToSelect(InputManager.Instance.MousePosition);
    }

    public override bool OnPointerLeftDown(Vector2 position)
    {
        if (Utils.IsMouseOverSelections(position))
        {
            _move.Begin();    
        }
        else
        {
            _isDragToSelect = true;
            _dragFromPosition = Utils.ToWorldPositon(position);
            KDebug.Log("[MoveTool] Start drag to select");
        }
        
        return true;
    }

    public override void OnPointerLeftUp(Vector2 position)
    {
        _move.End();
        if (_isDragToSelect)
        {
            _isDragToSelect = false;
            UITool._selectionAreaRect.gameObject.SetActive(false);

            Vector3 dragToPosition = Utils.ToWorldPositon(position);
            if (_dragFromPosition == dragToPosition)
                return;
            
            Vector2 center = (_dragFromPosition + dragToPosition) / 2f;
            Vector2 size = new
            (
                Mathf.Abs(dragToPosition.x - _dragFromPosition.x),
                Mathf.Abs(dragToPosition.y - _dragFromPosition.y)
            );

            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.SetLayerMask(ObjectManager.Instance.InteractionLayer);
            int count = Physics2D.OverlapBox(center, size, 0f, filter, _results);
            KDebug.Log($"[MoveTool] Select after drag: {count}");
            if (count > 0)
            {
                foreach (Collider2D collider in _results)
                {
                    SceneEntity entity = collider.GetComponentInParent<SceneEntity>();
                    if (entity == null) continue;
                    if (entity is PolygonEntity && collider is EdgeCollider2D) continue;
                    ObjectManager.Instance.Select(entity);
                }
            }
        }
    }

    public override void OnPointerMove(Vector2 position)
    {
        _move.Update(position);
        // UpdateDragToSelect(position);
    }

    private void UpdateDragToSelect(Vector2 position)
    {
        if (_isDragToSelect)
        {
            Vector3 dragToPosition = Utils.ToWorldPositon(position);
            
            if (dragToPosition != _dragFromPosition)
            {
                ObjectManager.Instance.Deselect();
            }

            UITool._selectionAreaRect.gameObject.SetActive(true);
            Vector2 center = (_dragFromPosition + dragToPosition) / 2f;
            Vector2 size = new
            (
                Mathf.Abs(dragToPosition.x - _dragFromPosition.x),
                Mathf.Abs(dragToPosition.y - _dragFromPosition.y)
            );

            Vector2 screenPoint = CameraManager.Instance.Current.WorldToScreenPoint(center);

            Camera camera = CameraManager.Instance.Current;
            float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
            size /= scale;

            UITool._selectionAreaRect.position = screenPoint;
            UITool._selectionAreaRect.sizeDelta = size;
        }
    }
}