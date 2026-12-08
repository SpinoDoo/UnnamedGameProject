using Godot;

// Minden fegyver ebből származik. Most már Node2D: a fegyver egy jelenet, benne a hitboxokkal (Area2D).
// A hitboxokat jobbra néző fegyverhez rajzold meg (+X irány), a WeaponHolder forgatja az egér felé.
// A fegyver neve a node neve (Name), ezért nincs külön Name property.
public abstract partial class Weapon : Node2D
{
    // A kombózárónál ez dönti el a sorrendet: a kisebb szám jön előbb
    public abstract int EndingOrder { get; }

    // Sima támadások (a kombó 1. és 2. ütése)
    public abstract void Light(WeaponHolder holder, Vector2 direction);
    public abstract void Heavy(WeaponHolder holder, Vector2 direction);

    // Kombózárók. Az emphasized = ez a fegyver van az 1. slotban.
    public abstract void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized);
    public abstract void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized);

    // A hitboxok beállítása kódból. A jelenetben elég egy Area2D, alatta egy CollisionShape2D
    // (a félkörnél CollisionPolygon2D). A helyet, a forgatást és az alakot ezek állítják be,
    // így nem lehet ferde vagy elcsúszott.

    // Téglalap, ami a játékostól indul előre
    protected static void SetRect(Area2D area, float length, float width)
    {
        ResetArea(area);
        CollisionShape2D shapeNode = area.GetNode<CollisionShape2D>("CollisionShape2D");
        shapeNode.Rotation = 0;
        shapeNode.Scale = Vector2.One;
        shapeNode.Position = new Vector2(length / 2, 0);
        shapeNode.Shape = new RectangleShape2D { Size = new Vector2(length, width) };
    }

    // Kör, a játékostól distance távolságra előre (0 = a játékos körül)
    protected static void SetCircle(Area2D area, float radius, float distance = 0f)
    {
        ResetArea(area);
        CollisionShape2D shapeNode = area.GetNode<CollisionShape2D>("CollisionShape2D");
        shapeNode.Rotation = 0;
        shapeNode.Scale = Vector2.One;
        shapeNode.Position = new Vector2(distance, 0);
        shapeNode.Shape = new CircleShape2D { Radius = radius };
    }

    // Előre néző félkör a játékos körül
    protected static void SetHalfCircle(Area2D area, float radius)
    {
        ResetArea(area);
        CollisionPolygon2D polygonNode = area.GetNode<CollisionPolygon2D>("CollisionPolygon2D");
        polygonNode.Rotation = 0;
        polygonNode.Scale = Vector2.One;
        polygonNode.Position = Vector2.Zero;
        polygonNode.Polygon = HalfCircle(radius);
    }

    private static void ResetArea(Area2D area)
    {
        area.Position = Vector2.Zero;
        area.Rotation = 0;
        area.Scale = Vector2.One;
    }

    // Egy előre (+X) néző félkör pontjai, a játékos középen
    protected static Vector2[] HalfCircle(float radius, int steps = 16)
    {
        Vector2[] points = new Vector2[steps + 2];
        points[0] = Vector2.Zero;

        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(-Mathf.Pi / 2, Mathf.Pi / 2, i / (float)steps);
            points[i + 1] = Vector2.FromAngle(angle) * radius;
        }

        return points;
    }
}