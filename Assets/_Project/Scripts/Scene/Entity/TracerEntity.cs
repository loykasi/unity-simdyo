using UnityEngine;

public class TracerEntity : SceneEntity
{
    public override EntityType EntityType => EntityType.Tracer;

    [SerializeField] private TrailRenderer _trailRenderer;
    [SerializeField] private MeshFilter _meshFilter;
    [SerializeField] private MeshRenderer _renderer;
    [SerializeField] private Texture2D _trailTexture;
    [SerializeField] private CircleCollider2D _interactionCircle;
    public bool ShouldHideIndicatorOnStart;
    
    public override Bounds Bounds => _bounds;
    public int ParentId { get; private set; }
    public SceneEntity Parent { get; private set; }
    private MeshWrapper _mesh;
    private Material _material;
    private float _diameter;
    private Bounds _bounds = new();

    private readonly int _radiusProperty = Shader.PropertyToID("_Radius");
    private readonly int _textureProperty = Shader.PropertyToID("_BaseMap");
    private readonly int _colorProperty = Shader.PropertyToID("_BaseColor");
    private readonly int _selectedProperty = Shader.PropertyToID("_Selected");

    public float Time
    {
        get => _trailRenderer.time;
        set => _trailRenderer.time = value;
    }

    public float Diameter
    {
        get => _diameter;
        set
        {
            _diameter = value;
            ApplyDiameter();
        }
    }

    public ColorHSV Color
    {
        get => _color;
        set
        {
            _color = value;
            ApplyColor();
        }
    }
    private ColorHSV _color = ColorHSV.Default;

    public void Init()
    {
        MeshWrapper mesh = CircleMeshGenerator.Generate(1f);

        SetMesh(mesh, ObjectManager.Instance.CircleMaterial, 1f);

        _material.SetTexture(_textureProperty, _trailTexture);
        Color = ColorHSV.Default;

        Physics2D.SyncTransforms();
    }

    public override void OnSceneStart()
    {
        _trailRenderer.emitting = true;
        _trailRenderer.Clear();
        
        if (ShouldHideIndicatorOnStart)
        {
            _renderer.enabled = false;
        }
    }

    public override void OnSceneStop()
    {
        _trailRenderer.emitting = false;
        _trailRenderer.Clear();

        _renderer.enabled = true;
    }

    public override void Select()
    {
        _material.SetFloat(_selectedProperty, 1f);
    }

    public override void Deselect()
    {
        _material.SetFloat(_selectedProperty, 0f);
    }

    public void SetMesh(MeshWrapper meshWrapper, Material material, float radius)
    {
        _mesh = meshWrapper;
        _material = Instantiate(material);

        _renderer.sharedMaterial = _material;
        meshWrapper.AssignTo(_meshFilter);

        _material.SetFloat(_radiusProperty, radius);

        _bounds.center = Position;
        _bounds.size = new Vector3(radius * 2f, radius * 2f);
    }

    public void ApplyDiameter()
    {
        float radius = _diameter * 0.5f;
        
        _trailRenderer.startWidth = _diameter;
        _interactionCircle.radius = radius;
        
        int length = GameConstants.CircleVertexCount;
        float angleStep = 2 * Mathf.PI / length;
        float vertRadius = radius / Mathf.Cos(Mathf.PI / length);
        for (int i = 0; i < length; i++)
        {
            float angle = i * angleStep;
            _mesh.Vertices[i] = new Vector3
            (
                vertRadius * Mathf.Sin(angle),
                vertRadius * Mathf.Cos(angle),
                0f
            );
        }
        _mesh.Update();
        _material.SetFloat(_radiusProperty, radius);

        _bounds.center = Position;
        _bounds.size = new Vector3(_diameter, _diameter);
    }

    public void ApplyColor()
    {
        Color color = _color.ToUnityColor();
        _material.SetColor(_colorProperty, color);
        _trailRenderer.startColor = color;

        color.a = 0f;
        _trailRenderer.endColor = color;
    }

    public override SceneEntity CloneEntity()
    {
        throw new System.NotImplementedException();
    }

    public void AutoAttachToMeshEntity()
    {
        bool result = ObjectManager.Instance.TryGetSceneEntityBelowWorldSpace(Position, ZDepth, out SceneEntity entity);
        if (result)
        {
            if (Parent != null)
            {
                Parent.RemoveRelationship(this);
            }

            ParentId = entity.Id;
            Parent = entity;
            transform.SetParent(entity.transform);
            entity.AddRelationship(this);
        }
    }

    public override void LoadRelationship()
    {
        Parent = ObjectManager.Instance.GetEntityById(ParentId);
        if (Parent == null)
        {
            ParentId = 0;
        }
        else
        {
            transform.SetParent(Parent.transform);
            Parent.AddRelationship(this);
        }
    }

    public override EntityData CreateSaveData()
    {
        return new TracerEntityData
        {
            Id = Id,
            Name = Name,
            Type = EntityType,
            Position = transform.position,
            Rotation = transform.rotation,
            ZDepth = ZDepth,
            Time = Time,
            Diameter = Diameter,
            Color = Color,
            ParentId = ParentId,
        };
    }

    public void CreateFromData(TracerEntityData data)
    {
        Id = data.Id;
        Name = data.Name;
        Rotation = data.Rotation;
        ZDepth = data.ZDepth;
        Time = data.Time;
        Diameter = data.Diameter;
        Color = data.Color;
        ParentId = data.ParentId;
    }

    protected override void DefineProperties()
    {
        base.DefineProperties();

        RegisterProperty
        (
            EntityPropertyType.TracerTime,
            new EntityProperty<float>
            (
                getter: () => Time,
                setter: (value) => Time = value
            )
        );

        RegisterProperty
        (
            EntityPropertyType.TracerDiameter,
            new EntityProperty<float>
            (
                getter: () => Diameter,
                setter: (value) => Diameter = value
            )
        );

        RegisterProperty
        (
            EntityPropertyType.TracerColor,
            new EntityProperty<ColorHSV>
            (
                getter: () => Color,
                setter: (value) => Color = value
            )
        );

        RegisterProperty
        (
            EntityPropertyType.TracerHideOnStart,
            new EntityProperty<bool>
            (
                getter: () => ShouldHideIndicatorOnStart,
                setter: (value) => ShouldHideIndicatorOnStart = value
            )
        );
    }
}