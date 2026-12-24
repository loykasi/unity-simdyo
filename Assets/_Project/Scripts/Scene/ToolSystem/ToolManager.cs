using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class ToolManager : Singleton<ToolManager>
{
    public UnityAction OnToolChanged;

    public ToolType CurrentTool { get; private set; }
    public bool HasTool => _tool != null;

    [SerializeField] private ToolType _defaultTool;

    [Header("Rotate Tool")]
    public float SnapRadius;

    [Header("Polygon Tool")]
    public float _baseWidth = 0.05f;
    
    // tools
    private readonly MasterTool _masterTool = new();
    private ITool _tool;
    private ITool[] _tools = new ITool[]
    {
        new MoveTool(),
        new RotateTool(),
        new PanTool(),
        new ResizeTool(),
        new BoxTool(),
        new CircleTool(),
        new PolygonTool(),
        new TracerTool(),
    };
    private Dictionary<ToolType, ITool> _toolTable = new();

    protected override void Awake()
    {
        base.Awake();

        CreateToolTable();
        _masterTool.Enable();
    }

    private void Start()
    {
        SwitchTool(_defaultTool);

        if (SceneManager.Instance)
        {
            SceneManager.Instance.OnSceneStart += OnSceneStart;
            SceneManager.Instance.OnSceneStop += OnSceneStop;   
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _masterTool.Disable();

        if (SceneManager.Instance)
        {
            SceneManager.Instance.OnSceneStart -= OnSceneStart;
            SceneManager.Instance.OnSceneStop -= OnSceneStop;
        }
    }

    private void OnSceneStart()
    {
        switch (CameraManager.Instance.Type)
        {
            case CameraType.Free:
                SwitchTool(ToolType.Pan);
                break;
            case CameraType.Game:
                _masterTool.Disable();
                break;
        }
    }

    private void OnSceneStop()
    {
        switch (CameraManager.Instance.Type)
        {
            case CameraType.Free:
                break;
            case CameraType.Game:
                _masterTool.Enable();
                break;
        }
    }

    private void CreateToolTable()
    {
        foreach (ITool tool in _tools)
        {
            if (!_toolTable.ContainsKey(tool.Type))
            {
                _toolTable.Add(tool.Type, tool);
            }
        }
    }

    private void Update()
    {
        _masterTool.Update();
    }

    public void SwitchTool(ToolType type)
    {
        if (!_toolTable.TryGetValue(type, out ITool tool)) return;
        
        _tool?.Disable();
        _tool = tool;
        _tool.Enable();
        _masterTool.SetTool(_tool);
        CurrentTool = type;
        OnToolChanged?.Invoke();
    }

    public ITool GetTool(ToolType type)
    {
        return _toolTable.TryGetValue(type, out ITool tool) ? tool : null;
    }
}