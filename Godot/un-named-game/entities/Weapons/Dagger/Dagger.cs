using Godot;

public class Daggers : Weapon
{
    public override string Name => nameof(Daggers);
    public override int EndingOrder => 1;

    // Light: gyors szúrás, kis lépés előre
    public override void Light(WeaponHolder holder, Vector2 direction)
    {
        holder.HitLine(direction, 1, 70f, 20f, windup: 0.06f, step: 300f);
    }

    // Heavy: félhold söprés, nagyobb lépés előre
    public override void Heavy(WeaponHolder holder, Vector2 direction)
    {
        holder.HitArc(direction, 2, 80f, windup: 0.15f, step: 380f);
    }

    // Kombózáró L: eldobja a pengéket, a piros a játékostól indul kifelé
    public override void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitLine(direction, 3, 300f, 25f, windup: 0.25f);
        else
            holder.HitLine(direction, 2, 220f, 20f, windup: 0.2f);
    }

    // Kombózáró H: erős félköríves csapás előrelépéssel
    public override void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        if (emphasized)
            holder.HitArc(direction, 4, 130f, windup: 0.2f, step: 450f);
        else
            holder.HitArc(direction, 3, 100f, windup: 0.18f, step: 380f);
    }
}