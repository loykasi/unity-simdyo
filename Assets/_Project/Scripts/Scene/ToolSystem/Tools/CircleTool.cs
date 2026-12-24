using UnityEngine;

public class CircleTool : BaseTool
{
    public override ToolType Type => ToolType.Circle;

    private bool _onMouseMove;
    private Vector3 _startPosition;

    public override void Disable()
    {
        if (_onMouseMove)
        {
            _onMouseMove = false;
            ShapePreview.Instance.StopCirclePreview();
        }
    }

    public override bool OnPointerLeftDown(Vector2 position)
    {
        Vector2 mousePosition = Utils.ToWorldPositon(InputManager.Instance.MousePosition);
        _startPosition = Vector3Utils.GetGridPosition(mousePosition);

        _onMouseMove = true;
        ShapePreview.Instance.StartCirclePreview();
        ShapePreview.Instance.PreviewCircle(_startPosition, Vector3Utils.GetGridPosition(mousePosition));

        return true;
    }

    public override void OnPointerLeftUp(Vector2 position)
    {
        if (_onMouseMove)
        {
            _onMouseMove = false;

            Vector2 mousePosition = Utils.ToWorldPositon(InputManager.Instance.MousePosition);
            Vector3 endPosition = Vector3Utils.GetGridPosition(mousePosition);
            if (ObjectManager.CanCreateCircle(_startPosition, endPosition))
            {
                ObjectManager.Instance.AddCircle(_startPosition, endPosition);   
            }
            ShapePreview.Instance.StopCirclePreview();
        }
    }

    public override void OnPointerMove(Vector2 position)
    {
        if (_onMouseMove)
        {
            Vector2 mouseWorldPostiion = Utils.ToWorldPositon(position);
            ShapePreview.Instance.PreviewCircle(_startPosition, Vector3Utils.GetGridPosition(mouseWorldPostiion));

            // Debug.DrawRay(_startPosition, Vector3.up, Color.red);
            // Debug.DrawRay(Vector3Utils.GetGridPosition(mouseWorldPostiion), Vector3.up, Color.red);
        }
    }
}