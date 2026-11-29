using Godot;

[GlobalClass]
public partial class MeleeBehavior : AttackBehavior
{
    public enum HitShape
    {
        Arc,
        Rectangle,
    }

    [Export] public HitShape Shape = HitShape.Arc;

    // Arc
    [ExportGroup("Arc")]
    [Export] public float Range = 70f;
    [Export(PropertyHint.Range, "0,360,1")] public float ArcDegrees = 120f;

    // Rectangle
    [ExportGroup("Rectangle")]
    [Export] public float Length = 140f;
    [Export] public float Width = 30f;

    // Hit
    public override void OnActiveTick(WeaponHolder holder)
    {
        if (holder.Player == null)
            return;

        Vector2 origin = holder.AttackOrigin;
        Vector2 direction = holder.AttackDirection;

        if (Shape == HitShape.Rectangle)
        {
            Vector2 center = origin + direction * (Length * 0.5f);
            var rectResults = holder.QueryRect(center, direction.Angle(), new Vector2(Length, Width));
            foreach (var result in rectResults)
            {
                if (result["collider"].AsGodotObject() is Enemys enemy)
                    holder.TryHitThisSwing(enemy);
            }
            return;
        }

        bool fullCircle = ArcDegrees >= 359f;
        float minDot = Mathf.Cos(Mathf.DegToRad(ArcDegrees * 0.5f));

        var circleResults = holder.QueryCircle(origin, Range);
        foreach (var result in circleResults)
        {
            if (result["collider"].AsGodotObject() is not Enemys enemy)
                continue;

            if (!fullCircle)
            {
                Vector2 toEnemy = enemy.GlobalPosition - origin;
                if (toEnemy.LengthSquared() > 0.0001f && direction.Dot(toEnemy.Normalized()) < minDot)
                    continue;
            }

            holder.TryHitThisSwing(enemy);
        }
    }

    // Indicator
    public override void ShowIndicator(RangeIndicator indicator, Vector2 direction, bool active)
    {
        if (Shape == HitShape.Rectangle)
            indicator.ShowRect(direction, Length, Width, active);
        else
            indicator.ShowArc(direction, Range, ArcDegrees, active);
    }
}