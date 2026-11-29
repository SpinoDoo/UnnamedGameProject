using Godot;

[GlobalClass]
public partial class AttackBehavior : Resource
{
    public virtual void OnActiveStart(WeaponHolder holder) { }

    public virtual void OnActiveTick(WeaponHolder holder) { }

    public virtual void ShowIndicator(RangeIndicator indicator, Vector2 direction, bool active)
    {
        indicator.HideShape();
    }
}