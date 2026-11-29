using Godot;

[GlobalClass]
public partial class ProjectileBehavior : AttackBehavior
{
    [Export] public PackedScene ProjectileScene;
    [Export] public float Speed = 600f;
    [Export] public float Lifetime = 1.2f;
    [Export] public int Count = 1;
    [Export(PropertyHint.Range, "0,360,1")] public float SpreadDegrees = 0f;
    [Export] public int Pierce = 0;

    // Fire
    public override void OnActiveStart(WeaponHolder holder)
    {
        if (ProjectileScene == null || holder.Player == null || Count <= 0)
            return;

        Node parent = holder.SpawnParent;
        float spread = Mathf.DegToRad(SpreadDegrees);

        for (int i = 0; i < Count; i++)
        {
            float t = Count == 1 ? 0.5f : (float)i / (Count - 1);
            float angle = -spread * 0.5f + spread * t;
            Vector2 direction = holder.AttackDirection.Rotated(angle);

            var projectile = ProjectileScene.Instantiate<Projectile>();
            parent.AddChild(projectile);
            projectile.GlobalPosition = holder.AttackOrigin;
            projectile.Launch(holder, holder.CurrentAttack, direction, Speed, Lifetime, Pierce);
        }
    }

    // Indicator
    public override void ShowIndicator(RangeIndicator indicator, Vector2 direction, bool active)
    {
        indicator.ShowRect(direction, Speed * Lifetime, 4f, active);
    }
}