public class TracerEntityData : EntityData
{
    public float Time;
    public float Diameter;
    public ColorHSV Color;
    public int ParentId;

    public override SceneEntity CreateEntity()
    {
        TracerEntity entity = ObjectManager.Instance.AddTracer(Position);
        entity.CreateFromData(this);
        return entity;
    }
}