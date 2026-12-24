using UnityEngine;
using UnityEngine.UI;

public class UITool : MonoBehaviour
{
    [Header("Selection")]
    public RectTransform _selectionAreaRect;

    [Header("Rotate Tool")]
    public RectTransform _visualization;
    public Material _rotationMaterial;
    public RawImage _mouseRotateIndicator;

    [Header("Resize Tool")]
    public RectTransform ResizeBound;
    public RectTransform[] ResizeHandles;
}