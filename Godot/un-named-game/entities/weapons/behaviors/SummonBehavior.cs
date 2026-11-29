using Godot;

[GlobalClass]
public partial class SummonBehavior : AttackBehavior
{
    [Export] public PackedScene SummonScene;
    [Export] public int Count = 1;
    [Export] public int MaxActive = 3;
    [Export] public float SpawnDistance = 50f;

    // Spawn
    public override void OnActiveStart(WeaponHolder holder)
    {
        if (SummonScene == null || holder.Player == null)
            return;

        Node parent = holder.SpawnParent;

        for (int i = 0; i < Count; i++)
        {
            if (Summon.ActiveCount >= MaxActive)
                break;

            float angle = (i - (Count - 1) * 0.5f) * 0.6f;
            Vector2 offset = holder.AttackDirection.Rotated(angle) * SpawnDistance;

            var summon = SummonScene.Instantiate<Summon>();
            parent.AddChild(summon);
            summon.GlobalPosition = holder.AttackOrigin + offset;
        }
    }

    // Indicator
    public override void ShowIndicator(RangeIndicator indicator, Vector2 direction, bool active)
    {
        indicator.ShowArc(direction, SpawnDistance, 360f, active);
    }
}