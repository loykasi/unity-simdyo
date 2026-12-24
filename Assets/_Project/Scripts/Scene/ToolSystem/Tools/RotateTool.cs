using System.Collections.Generic;
using UnityEngine;

public class RotateTool : BaseTool
{
    public override ToolType Type => ToolType.Rotate;

    private bool _onRotation = false;
    private Vector3 _fromDirection;
    private List<float> _angles = new();
    private List<Vector3> _directions = new();
    private Vector3 _startMouseDirection;
    private bool _isFirstRun = false;

    private float _snapRadius;

    private UITool UITool => UIManager.Instance.UITool;
    private EntityGroup SelectionGroup => ObjectManager.Instance.SelectionGroup;

    public override void Disable()
    {
        if (_onRotation)
        {
            DisableVisualization();
        }
        _onRotation = false;
        _isFirstRun = false;

        if (UITool)
        {
            UITool._visualization.gameObject.SetActive(false);   
        }
    }

    public override bool OnPointerLeftDown(Vector2 position)
    {
        if (SelectionGroup.Count == 0)
        {
            return false;
        }

        if (!ObjectManager.Instance.TryGetSceneEntityWorldSpace(Utils.ToWorldPositon(position), out SceneEntity onHoveredEntity))
        {
            return false;
        }

        if (!SelectionGroup.Contains(onHoveredEntity))
        {
            return false;
        }

        _onRotation = true;
        _isFirstRun = true;
        
        return true;
    }

    public override void OnPointerLeftUp(Vector2 position)
    {
        if (_onRotation)
        {
            _onRotation = false;
            DisableVisualization();
        }
    }

    public override void OnUpdate()
    {
        Rotate(InputManager.Instance.MousePosition);
    }

    private void Rotate(Vector2 screenPosition)
    {
        if (_onRotation)
        {
            Vector3 mouseWorldPosition = Utils.ToWorldPositon(screenPosition);
            List<SceneEntity> entites = SelectionGroup.Entities;
            
            if (_isFirstRun)
            {
                int count = entites.Count;
                _angles.Clear();
                _directions.Clear();
                _fromDirection = mouseWorldPosition - SelectionGroup.Center;
                for (int i = 0; i < count; i++)
                {
                    _directions.Add(entites[i].Position - SelectionGroup.Center);
                    _angles.Add(entites[i].Angle);
                }
                
                EnableVisualization(SelectionGroup.Center, mouseWorldPosition);
                _isFirstRun = false;

                _snapRadius = GetSnapRadiusWorld();
            }

            Vector3 toDirection = mouseWorldPosition - SelectionGroup.Center;

            float angle = Vector3.SignedAngle(_fromDirection, toDirection, Vector3.forward);

            if (IsSnapping(mouseWorldPosition, SelectionGroup.Center))
            {
                angle = Mathf.Round(angle / 15f) * 15f;
            }

            for (int i = 0; i < entites.Count; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.forward) * _directions[i];

                entites[i].Position = SelectionGroup.Center + direction;
                entites[i].Angle = _angles[i] + angle;
            }

            if (UITool)
            {
                UpdateUI(SelectionGroup.Center, mouseWorldPosition);   
            }
            
            Physics2D.SyncTransforms();
            Debug.DrawRay(SelectionGroup.Center, _fromDirection, Color.red);
            Debug.DrawRay(SelectionGroup.Center, toDirection, Color.blue);
        }
    }

    public void EnableVisualization(Vector3 entityPosition, Vector3 mousePosition)
    {
        _startMouseDirection = mousePosition - entityPosition;
        float angle = Mathf.Atan2(_startMouseDirection.y, _startMouseDirection.x) * Mathf.Rad2Deg + 90f;
        
        if (UITool)
        {
            UITool._mouseRotateIndicator.rectTransform.rotation = Quaternion.Euler(0f, 0f, angle);
            UITool._visualization.gameObject.SetActive(true);
            UpdateUI(SelectionGroup.Center, mousePosition);
        }
    }

    public void DisableVisualization()
    {
        if (UITool)
        {
            UITool._visualization.gameObject.SetActive(false);
        }
    }

    public bool IsSnapping(Vector3 mousePosition, Vector3 entityPosition)
    {
        float centerToMouseSqrDist = (mousePosition - entityPosition).sqrMagnitude;
        return centerToMouseSqrDist < _snapRadius * _snapRadius;
    }

    public float GetSnapRadiusWorld()
    {
        Camera camera = CameraManager.Instance.Current;
        float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
        return ToolManager.Instance.SnapRadius * scale;
    }

    public float WorldToUIRadius()
    {
        Camera camera = CameraManager.Instance.Current;
        float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
        return _snapRadius / scale;
    }

    public void UpdateUI(Vector3 worldPosition, Vector3 mousePosition)
    {
        UpdateMouseRotateIndicator(worldPosition, mousePosition);

        Camera camera = CameraManager.Instance.Current;
        Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);

        UITool._visualization.position = screenPoint;
        UITool._visualization.sizeDelta = WorldToUIRadius() * 2f * Vector2.one;
    }
    
    private void UpdateMouseRotateIndicator(Vector3 worldPosition, Vector3 mousePosition)
    {
        Vector3 toDirection = mousePosition - worldPosition;
        float angle = Vector3.SignedAngle(_startMouseDirection, toDirection, Vector3.forward);

        if (IsSnapping(mousePosition, worldPosition))
        {
            angle = Mathf.Round(angle / 15f) * 15f;
        }

        Camera camera = CameraManager.Instance.Current;
        Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);
        Vector3 mouseScreenPoint = camera.WorldToScreenPoint(mousePosition);
        float size = Vector3.Distance(mouseScreenPoint, screenPoint) * 2f / EngineManager.Instance.CanvasScale;

        UITool._mouseRotateIndicator.material.SetFloat("_Percentage", Mathf.Abs(angle / 360f));
        UITool._mouseRotateIndicator.material.SetFloat("_Flip", angle < 0 ? 1 : -1);
        UITool._mouseRotateIndicator.rectTransform.sizeDelta = new Vector2(size, size);
    }
}