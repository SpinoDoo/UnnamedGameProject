using Godot;

public class ClockOnChain : Weapon
{
    public override string Name => nameof(ClockOnChain);
    public override int EndingOrder => 2;

    // Light: széles, rövid csapás maga előtt, kis lépéssel
    public override void Light(WeaponHolder holder, Vector2 direction)
    {
        holder.HitLine(direction, 1, 90f, 180f, windup: 0.1f, step: 260f);
    }

    // Heavy: lassú, nehéz félkör, helyben marad
    public override void Heavy(WeaponHolder holder, Vector2 direction)
    {
        holder.HitArc(direction, 2, 110f, windup: 0.25f);
    }

    // Kombózáró L: előredobja az órát, nagy sebzés
    public override void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitLine(direction, 5, 220f, 40f, windup: 0.3f);
        else
            holder.HitLine(direction, 3, 180f, 30f, windup: 0.25f);
    }

    // Kombózáró H: körbepörgeti az órát (mint Darius Q)
    public override void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitCircle(direction, 4, 160f, windup: 0.35f);
        else
            holder.HitCircle(direction, 3, 120f, windup: 0.3f);
    }
}