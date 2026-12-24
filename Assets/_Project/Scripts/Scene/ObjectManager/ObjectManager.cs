using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using Loykas.Scripting;

public class ObjectManager : Singleton<ObjectManager>, ISaveable
{
    public int SaveLoadOrder { get; set; } = 1;

    public event UnityAction<SceneEntity> OnObjectSelected;
    public event UnityAction OnObjectDeselected;
    public event UnityAction OnObjectDeleted;

    public Dictionary<int, SceneEntity> SceneEntityDict = new();
    public List<SceneEntity> SceneEntities { get; set; } = new();
    public EntityGroup SelectionGroup { get; set; } = new();

    [SerializeField] private Transform _holder;
    [SerializeField] private LayerMask _interactionLayer;
    public LayerMask InteractionLayer => _interactionLayer;

    [Header("Entity Data")]
    public TracerEntity TracerPrefab;
    public BoxEntity BoxPrefab;
    public CircleEntity CirclePrefab;
    public PolygonEntity PolygonPrefab;
    public Material BoxMaterial;
    public Material CircleMaterial;
    public Material PolygonMaterial;

    private int _indexForId = 1;

    private ShapeCombineAction _shapeCombineAction = new();

    private List<RaycastHit2D> _selectionResults = new();

    private List<SceneEntity> _snapshotEntities = new();    // use on running scene
    private List<string> _entityNames = new();              // For generate unique name
    private readonly string _baseEntityName = "Entity";

    private void OnEnable()
    {
        if (SceneManager.Instance != null)
        {
            SceneManager.Instance.OnSceneStart += OnSceneStart;
            SceneManager.Instance.OnSceneStop += OnSceneStop;
        }
    }

    private void OnDisable()
    {
        if (SceneManager.Instance != null)
        {
            SceneManager.Instance.OnSceneStart -= OnSceneStart;
            SceneManager.Instance.OnSceneStop -= OnSceneStop;
        }
    }

    public void DoIntersection(SceneEntity entity)
    {
        if (entity is MeshEntity meshEntity)
        {
            _shapeCombineAction.DoIntersection(meshEntity);
        }
    }

    public void DoSubtract(SceneEntity entity)
    {
        if (entity is MeshEntity meshEntity)
        {
            _shapeCombineAction.DoSubtract(meshEntity);
        }
    }

    public void Select(Vector3 screenPoint)
    {
        bool isMultipleSelecting = InputManager.Instance.IsMultipleSelect;
        if (!isMultipleSelecting)
        {
            Deselect();
        }

        if (TryGetSceneEntity(CameraManager.Instance.EditorCamera, screenPoint, out SceneEntity entity))
        {
            Select(entity);
        }
    }

    public void Select(SceneEntity entity)
    {
        if (SelectionGroup.Contains(entity))
        {
            Deselect(entity);
        }
        else
        {
            entity.Select();
            SelectionGroup.Add(entity);
            OnObjectSelected?.Invoke(entity);
        }
    }

    public void Deselect()
    {
        SelectionGroup.Deselect();
        OnObjectDeselected?.Invoke();
    }

    public void Deselect(SceneEntity entity)
    {
        SelectionGroup.Remove(entity);
        OnObjectDeselected?.Invoke();
    }

    public void Click(Vector3 screenPoint)
    {
        SceneManager.Instance.GlobalScript.TriggerEvent(EventHook.Clicked);

        if (!TryGetSceneEntity(CameraManager.Instance.SceneCamera, screenPoint, out SceneEntity entity))
        {
            return;
        }
        
        entity.Script.TriggerEvent(EventHook.Clicked);
    }

    public bool TryGetSceneEntity(Vector3 screenPoint, out SceneEntity entity)
    {
        return TryGetSceneEntity(CameraManager.Instance.Current, screenPoint, out entity);
    }

    public bool TryGetSceneEntity(Camera camera, Vector3 screenPoint, out SceneEntity entity)
    {
        Ray ray = camera.ScreenPointToRay(screenPoint);
        int count = Physics2D.GetRayIntersection(ray, 20f, _selectionResults, _interactionLayer);

        if (count == 0)
        {
            entity = null;
            return false;
        }

        _selectionResults.Sort((a, b) =>
        {
           var entityA = a.collider.GetComponent<Interactable>().Get();
           var entityB = b.collider.GetComponent<Interactable>().Get();

           return entityB.ZDepth.CompareTo(entityA.ZDepth);
        });

        entity = _selectionResults[0].collider.GetComponent<Interactable>().Get();
        return true;
    }

    public bool TryGetSceneEntityWorldSpace(Vector3 worldPoint, out SceneEntity entity)
    {
        Vector3 offset = new(0f, 0f, -10f);
        Ray ray = new(worldPoint + offset, Vector3.forward);
        int count = Physics2D.GetRayIntersection(ray, 20f, _selectionResults, _interactionLayer);

        if (count == 0)
        {
            entity = null;
            return false;
        }

        _selectionResults.Sort((a, b) =>
        {
           var entityA = a.collider.GetComponent<Interactable>().Get();
           var entityB = b.collider.GetComponent<Interactable>().Get();

           return entityB.ZDepth.CompareTo(entityA.ZDepth);
        });

        entity = _selectionResults[0].collider.GetComponent<Interactable>().Get();
        return true;
    }

    public bool TryGetSceneEntityBelowWorldSpace(Vector3 worldPoint, int zDepth, out SceneEntity entity)
    {
        Vector3 offset = new(0f, 0f, -10f);
        Ray ray = new(worldPoint + offset, Vector3.forward);
        int count = Physics2D.GetRayIntersection(ray, 20f, _selectionResults, _interactionLayer);

        if (count == 0)
        {
            entity = null;
            return false;
        }

        SceneEntity targetEntity = null;
        for (int i = 0; i < _selectionResults.Count; i++)
        {
            SceneEntity checkEntity = _selectionResults[i].collider.GetComponent<Interactable>().Get();

            if (checkEntity is not MeshEntity) continue;

            if ((targetEntity == null && checkEntity.ZDepth < zDepth)
            || (targetEntity != null && checkEntity.ZDepth > targetEntity.ZDepth && checkEntity.ZDepth < zDepth))
            {
                targetEntity = checkEntity;
            }
        }

        entity = targetEntity;
        return entity != null;
    }

    public SceneEntity GetEntityById(int id)
    {
        SceneEntityDict.TryGetValue(id, out SceneEntity entity);
        return entity;
    }

    public List<string> GetEntityOptions(SceneEntity entity = null)
    {
        var list = SceneEntities.Select(e => e.Name).ToList();
        list.Insert(0, entity == null ? "Null" : "This");
        return list;
    }

    public List<string> GetSignalEntityOptions()
    {
        var list = SceneEntities.Select(e => e.Name).ToList();
        list.Insert(0, "All");
        return list;
    }

    public int GetIndexByEntityID(int id)
    {
        return SceneEntities.FindIndex(e => e.Id == id) + 1;
    }

    public SceneEntity GetEntityByIndex(int index)
    {
        index--;

        if (index == -1)
        {
            return null;
        }

        return SceneEntities[index];
    }
    
    public void AddBox(Vector3 from, Vector3 to)
    {
        MeshEntity entity = ShapeGenerator.AddBox(from, to);
        if (entity == null)
        {
            return;
        }

        AddEntity(entity);
    }

    public BoxEntity AddBox(Vector3 center, float width, float height)
    {
        BoxEntity entity = ShapeGenerator.AddBox(center, width, height);
        if (entity == null)
        {
            return null;
        }

        AddEntity(entity);
        return entity;
    }

    public void AddCircle(Vector3 from, Vector3 to)
    {
        CircleEntity entity = ShapeGenerator.AddCircle(from, to);
        if (entity == null)
        {
            return;
        }

        AddEntity(entity);
    }

    public CircleEntity AddCircle(Vector3 center, float radius)
    {
        CircleEntity entity = ShapeGenerator.AddCircle(center, radius);
        if (entity == null)
        {
            return null;
        }

        AddEntity(entity);
        return entity;
    }

    public PolygonEntity AddPolygon(List<Vector3> points)
    {
        if (points.Count == 0)
        {
            return null;
        }

        points.Add(points[0]);
        PolygonEntity entity = ShapeGenerator.AddPolygon(points);
        if (entity == null)
        {
            return null;
        }

        AddEntity(entity);
        return entity;
    }

    public PolygonEntity AddPolygon(Vector3 position, Vector2[] points)
    {
        PolygonEntity entity = ShapeGenerator.AddPolygon(position, points);
        if (entity == null)
        {
            return null;
        }

        AddEntity(entity);
        return entity;
    }

    public TracerEntity AddTracer(Vector3 position)
    {
        TracerEntity tracer = Instantiate(TracerPrefab, position, Quaternion.identity);
        tracer.Init();
        tracer.Diameter = 0.3f;

        AddEntity(tracer);

        return tracer;
    }

    public void AddEntity(SceneEntity entity)
    {
        entity.Id = _indexForId++;

        // name
        string entityName = GetEntityName(_baseEntityName);
        entity.Name = entityName;

        // z depth
        int depth = -1;
        for (int i = 0; i < SceneEntities.Count; i++)
        {
            SceneEntity target = SceneEntities[i];
            if (target.ZDepth > depth)
            {
                depth = target.ZDepth;
            }
        }
        entity.ZDepth = depth + 1;

        if (SceneManager.Instance.IsRunning)
        {
            entity.IsAddOnRuntime = true;
        }

        entity.transform.SetParent(_holder);
        
        SceneEntities.Add(entity);
        SceneEntityDict.Add(entity.Id, entity);
    }

    public void RenameEntity(SceneEntity entity, string name)
    {
        int index = SceneEntities.FindIndex(e => e.Name == name);
        entity.Name = index == -1 ? name : GetEntityName(name);
    }

    private string GetEntityName(string baseName)
    {
        _entityNames.Clear();
        for (int i = 0; i < SceneEntities.Count; i++)
        {
            _entityNames.Add(SceneEntities[i].Name);
        }

        return Utils.GenerateUniqueName(baseName, _entityNames);
    }

    public void DeleteEntity(SceneEntity entity)
    {
        SelectionGroup.Remove(entity);
        SceneEntities.Remove(entity);
        SceneEntityDict.Remove(entity.Id);

        if (SceneManager.Instance.IsRunning)
        {
            if (entity.IsAddOnRuntime)
            {
                entity.Delete();
            }
            else
            {
                entity.gameObject.SetActive(false);
            }
        }
        else
        {
            entity.Delete();
        }
    }

    public void MoveToBack(SceneEntity entity)
    {
        for (int i = 0; i < SceneEntities.Count; i++)
        {
            SceneEntity target = SceneEntities[i];
            if (target.ZDepth < entity.ZDepth)
            {
                target.ZDepth++;
            }
        }
        entity.ZDepth = 0;
    }

    public void MoveToFront(SceneEntity entity)
    {
        int depth = 0;
        for (int i = 0; i < SceneEntities.Count; i++)
        {
            SceneEntity target = SceneEntities[i];
            if (target.ZDepth > depth)
            {
                depth = target.ZDepth;
            }
            if (target.ZDepth > entity.ZDepth)
            {
                target.ZDepth--;
            }
        }
        entity.ZDepth = depth;
    }

    private void OnSceneStart()
    {
        _snapshotEntities.Clear();
        _snapshotEntities.AddRange(SceneEntities);
    }

    private void OnSceneStop()
    {
        for (int i = SceneEntities.Count - 1; i >= 0; i--)
        {
            SceneEntity entity = SceneEntities[i];
            if (entity.IsAddOnRuntime)
            {
                entity.Delete();
                SceneEntities.RemoveAt(i);
            }
        }

        SceneEntities.Clear();
        SceneEntities.AddRange(_snapshotEntities);
        
        for (int i = 0; i < SceneEntities.Count; i++)
        {
            SceneEntity entity = SceneEntities[i];
            entity.gameObject.SetActive(true);
        }
        _snapshotEntities.Clear();
        _snapshotEntities.AddRange(SceneEntities);
    }

    public void ResetState()
    {
        SelectionGroup.Deselect();

        for (int i = 0; i < SceneEntities.Count; i++)
        {
            SceneEntities[i].Delete();
        }

        SceneEntities.Clear();
        SceneEntityDict.Clear();
        _indexForId = 1;
    }

    public void SaveData(GameData data)
    {
        data.Scene.Entities.Clear();
        foreach (var entity in SceneEntities)
        {
            EntityData entityData = entity.CreateSaveData();
            ScriptSaveHandler.Save(entityData.Script, entity.Script);

            data.Scene.Entities.Add(entityData);
        }
    }

    public void LoadData(GameData data)
    {
        foreach (var entity in SceneEntities)
        {
            Destroy(entity.gameObject);
        }
        SceneEntities.Clear();

        Debug.Log($"Load {data.Scene.Entities.Count} entities");

        foreach (var entityData in data.Scene.Entities)
        {
            SceneEntity entity = entityData.CreateEntity();
            ScriptSaveHandler.Load(entityData.Script, entity.Script);
        }

        foreach (SceneEntity entity in SceneEntities)
        {
            entity.LoadRelationship();
        }

        SceneEntities.Sort((a, b) => a.Id.CompareTo(b.Id));
        _indexForId = SceneEntities.Count > 0 ? SceneEntities[^1].Id + 1 : 1;
    }


    public static bool CanCreateBox(Vector3 from, Vector3 to)
    {
        Vector2 size = new
        (
            Mathf.Abs(from.x - to.x),
            Mathf.Abs(from.y - to.y)
        );
        Camera camera = CameraManager.Instance.Current;
        float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
        Vector2 uiSize = size / scale;
        return uiSize.x > 20f && uiSize.y > 20f;
    }

    public static bool CanCreateCircle(Vector3 from, Vector3 to)
    {
        float radius = Vector3.Distance(from, to);
        Camera camera = CameraManager.Instance.Current;
        float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
        float uiSize = radius / scale;
        return uiSize > 20f;
    }

    public static bool CanCreatePolygon(List<Vector3> points)
    {
        int count = points.Count;
        // find line of best fit: y = mx + b
        float sumX = 0;
        float sumY = 0;
        float sumXSquared = 0;
        float sumXY = 0;
        foreach (Vector3 point in points)
        {
            sumX += point.x;
            sumY += point.y;
            sumXSquared += point.x * point.x;
            sumXY += point.x * point.y;
            Debug.DrawRay(point, Vector3.down, Color.white, 10f);
        }
        float m = (sumXY * count - sumX * sumY) / (sumXSquared * count - sumX * sumX);
        float b = (sumY - m * sumX) / count;

        float meanDistance = 0;
        Camera camera = CameraManager.Instance.Current;
        float scale = camera.orthographicSize * 2 / Screen.height * EngineManager.Instance.CanvasScale;
        foreach (Vector3 point in points)
        {
            meanDistance += PointToLineDistance(point, m, b) / scale;
        }
        meanDistance /= count;

        return meanDistance > 15f;
    }

    private static float PointToLineDistance(Vector2 point, float m, float b)
    {
        // perpendicular distance
        return Mathf.Abs(m * point.x - point.y + b) / Mathf.Sqrt(m * m + 1);
    }
}