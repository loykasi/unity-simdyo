using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum CameraType
{
    Free,
    Game
}

public class CameraManager : Singleton<CameraManager>
{
    public Action<Color> OnColorChanged = delegate { };

    [SerializeField] private Camera _editorCamera;
    [SerializeField] private Camera _sceneCamera;
    [SerializeField] private Color _defaultBackground;
    [SerializeField] private SceneCameraArea _sceneCameraArea;

    public CameraType Type { get; private set; } = CameraType.Free;
    public Camera Current => _isGameMode || !_editorCamera ? _sceneCamera : _editorCamera;
    public Camera EditorCamera => _editorCamera;
    public Camera SceneCamera => _sceneCamera;
    public Color Color => Current.backgroundColor;
    public float CameraHeight { get; set; } = 5f;

    public CameraSettings CameraSettings = new();
    private CameraSettings _playSnapshot = new();

    private const float GameAspectRatio = 16.0f/ 9.0f;

    private bool _isGameMode;

    protected override void Awake()
    {
        base.Awake();
        _isGameMode = _editorCamera == null;

        CameraSettings.Position = _sceneCamera.transform.position;
        CameraSettings.Size = _sceneCamera.orthographicSize;
        CameraSettings.Color = new(_defaultBackground);
    }

    private void Start()
    {
        SetType(CameraType.Free);
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
    }

    private void Update()
    {
        if (SceneManager.Instance.State == SceneState.Running)
        {
            UpdateGameCameraAspect();    
        }
    }

    private void UpdateGameCameraAspect()
    {
        switch (Type)
        {
            case CameraType.Game:
                LockAspectRatio(_sceneCamera, GameAspectRatio);
                break;
        }
    }

    private void LockAspectRatio(Camera camera, float aspect)
    {
        float screenRatio = (float)Screen.width / Screen.height;
        float scale = aspect / screenRatio;

        Rect rect = new(0f, 0f, 1f, 1f);
        if (scale < 1f)
        {
            rect.x = (1f - scale) / 2f;
            rect.y = 0f;
            rect.width = scale;
            rect.height = 1f;
        }
        else
        {
            scale = 1 / scale;
            rect.x = 0f;
            rect.y = (1f - scale) / 2f;
            rect.width = 1f;
            rect.height = scale;
        }

        camera.rect = rect;
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera != _sceneCamera) return;

        Rect rect = camera.rect;
        camera.rect = new(0f, 0f, 1f, 1f);
        GL.Clear(true, true, Color.black);
        camera.rect = rect;
    }

    public void EnterPlay()
    {
        _isGameMode = true;

        switch (Type)
        {
            case CameraType.Free:
                _sceneCamera.transform.position = _editorCamera.transform.position;
                _sceneCamera.orthographicSize = _editorCamera.orthographicSize;
                break;
            case CameraType.Game:
                CaptureSnapshot(_sceneCamera, _playSnapshot);
                _sceneCamera.transform.position = CameraSettings.Position;
                _sceneCamera.orthographicSize = CameraSettings.Size;
                _sceneCameraArea.gameObject.SetActive(false);
                break;
        }

        if (_editorCamera) _editorCamera.gameObject.SetActive(false);
        _sceneCamera.gameObject.SetActive(true);
    }

    public void ExitPlay()
    {
        switch (Type)
        {
            case CameraType.Free:
                _editorCamera.transform.position = _sceneCamera.transform.position;
                _editorCamera.orthographicSize = _sceneCamera.orthographicSize;
                break;
            case CameraType.Game:
                RestoreSnapshot(_sceneCamera, _playSnapshot);
                _sceneCameraArea.gameObject.SetActive(true);
                break;
        }

        if (_editorCamera) _editorCamera.gameObject.SetActive(true);
        _sceneCamera.gameObject.SetActive(false);

        _isGameMode = false;
    }

    public void RestartPlay()
    {
        RestoreSnapshot(_sceneCamera, _playSnapshot);
    }

    public void ResetToDefault()
    {
        _editorCamera.transform.position = new Vector3(0f, 0f, _editorCamera.transform.position.z);
        _editorCamera.orthographicSize = 5f;
        CameraHeight = 5f;
    }

    public void UpdatePosition(Vector3 position)
    {
        CameraSettings.Position = new Vector3(position.x, position.y, _sceneCamera.transform.position.z);
        _sceneCamera.transform.position = CameraSettings.Position;

        _sceneCameraArea.transform.position = position;
    }

    public void UpdateSize(float value)
    {
        CameraSettings.Size = value;
        _sceneCamera.orthographicSize = CameraSettings.Size;

        float height = CameraSettings.Size * 2f;
        float width = height * SceneCamera.aspect;
        _sceneCameraArea.SetSize(new Vector2(width, height));
    }

    public void UpdateColor(ColorHSV color)
    {
        CameraSettings.Color = color;
        Color unityColor = color.ToUnityColor();
        _editorCamera.backgroundColor = unityColor;
        if (_editorCamera) _sceneCamera.backgroundColor = unityColor;
        OnColorChanged.Invoke(unityColor);
    }

    public void SetType(CameraType type)
    {
        Type = type;
        switch (Type)
        {
            case CameraType.Free:
                _sceneCameraArea.gameObject.SetActive(false);
                break;
            case CameraType.Game:
                _sceneCameraArea.gameObject.SetActive(true);
                break;
        }
    }

    private void CaptureSnapshot(Camera camera, CameraSettings snapshot)
    {
        snapshot.Color = new ColorHSV(camera.backgroundColor);
        snapshot.Position = camera.transform.position;
        snapshot.Size = camera.orthographicSize;
    }

    private void RestoreSnapshot(Camera camera, CameraSettings snapshot)
    {
        camera.backgroundColor = snapshot.Color.ToUnityColor();
        camera.transform.position = snapshot.Position;
        camera.orthographicSize = snapshot.Size;
    }
}