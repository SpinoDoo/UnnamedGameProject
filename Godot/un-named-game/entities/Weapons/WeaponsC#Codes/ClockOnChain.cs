using Godot;

public class ClockOnChain : Weapon
{
    public override string Name => nameof(ClockOnChain);
    public override int EndingOrder => 2;

    // Light: széles, rövid csapás maga előtt
    public override void Light(WeaponHolder holder, Vector2 direction)
    {
        holder.HitLine(direction, 1, 90f, 180f);
    }

    // Heavy: félkör
    public override void Heavy(WeaponHolder holder, Vector2 direction)
    {
        holder.HitCircle(3, 120f);
    }

    // Kombózáró L: előredobja az órát, nagy sebzés
    public override void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitLine(direction, 5, 220f, 40f);
        else
            holder.HitLine(direction, 3, 180f, 30f);
    }

    // Kombózáró H: körbepörgeti az órát (mint Darius Q), kör alakú AoE
    public override void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitCircle(4, 160f);
        else
            holder.HitCircle(3, 120f);
    }
}