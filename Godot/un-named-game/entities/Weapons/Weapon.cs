using Godot;

// Minden fegyver ebből származik. Node3D: a fegyver egy jelenet, benne a hitboxokkal (Area3D).
// A hitboxok +X irányba (előre) néznek, a WeaponHolder forgatja a fegyvert az egér felé.
// A magasságot (Y) nem használjuk: minden hitbox 2 méter magas, így csak az X és a Z számít.
public abstract partial class Weapon : Node3D
{
    // A kombózárónál ez dönti el a sorrendet: a kisebb szám jön előbb
    public abstract int EndingOrder { get; }

    // Sima támadások (a kombó 1. és 2. ütése)
    public abstract void Light(WeaponHolder holder, Vector3 direction);
    public abstract void Heavy(WeaponHolder holder, Vector3 direction);

    // Kombózárók. Az emphasized = ez a fegyver van az 1. slotban.
    public abstract void EndingL(WeaponHolder holder, Vector3 direction, bool emphasized);
    public abstract void EndingH(WeaponHolder holder, Vector3 direction, bool emphasized);

    // A hitboxok beállítása kódból. A jelenetben elég egy Area3D, alatta egy CollisionShape3D
    // (a félkörnél CollisionPolygon3D). A helyet, az alakot és a talajon látszó
    // előrejelzést (Telegraph) ezek állítják be.

    protected const float HitboxHeight = 2f;
    private const float TelegraphY = 0.05f;

    // Téglalap, ami a játékostól indul előre
    protected static void SetBox(Area3D area, float length, float width)
    {
        ResetArea(area);
        CollisionShape3D shapeNode = area.GetNode<CollisionShape3D>("CollisionShape3D");
        shapeNode.Rotation = Vector3.Zero;
        shapeNode.Scale = Vector3.One;
        shapeNode.Position = new Vector3(length / 2, HitboxHeight / 2, 0);
        shapeNode.Shape = new BoxShape3D { Size = new Vector3(length, HitboxHeight, width) };

        SetTelegraph(area, new PlaneMesh { Size = new Vector2(length, width) },
                     new Vector3(length / 2, TelegraphY, 0));
    }

    // Kör (henger), a játékostól distance távolságra előre (0 = a játékos körül)
    protected static void SetCircle(Area3D area, float radius, float distance = 0f)
    {
        ResetArea(area);
        CollisionShape3D shapeNode = area.GetNode<CollisionShape3D>("CollisionShape3D");
        shapeNode.Rotation = Vector3.Zero;
        shapeNode.Scale = Vector3.One;
        shapeNode.Position = new Vector3(distance, HitboxHeight / 2, 0);
        shapeNode.Shape = new CylinderShape3D { Radius = radius, Height = HitboxHeight };

        SetTelegraph(area, new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 0.01f },
                     new Vector3(distance, TelegraphY, 0));
    }

    // Előre néző félkör a játékos körül
    protected static void SetHalfCircle(Area3D area, float radius)
    {
        ResetArea(area);
        Vector2[] points = HalfCircle(radius);

        // A CollisionPolygon3D a sokszöget a saját XY síkjában kapja, és Z irányba húzza ki.
        // -90°-os forgatással a sokszög a talajra fekszik, és felfelé lesz vastag.
        CollisionPolygon3D polygonNode = area.GetNode<CollisionPolygon3D>("CollisionPolygon3D");
        polygonNode.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);
        polygonNode.Scale = Vector3.One;
        polygonNode.Position = Vector3.Zero;
        polygonNode.Depth = HitboxHeight * 2;
        polygonNode.Polygon = points;

        SetTelegraph(area, FlatPolygonMesh(points), new Vector3(0, TelegraphY, 0));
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

    private static void ResetArea(Area3D area)
    {
        area.Position = Vector3.Zero;
        area.Rotation = Vector3.Zero;
        area.Scale = Vector3.One;
    }

    // A talajon fekvő, átlátszó lap, amit a WeaponHolder pirosít és villant
    private static void SetTelegraph(Area3D area, Mesh mesh, Vector3 position)
    {
        MeshInstance3D telegraph = area.GetNodeOrNull<MeshInstance3D>("Telegraph");
        if (telegraph == null)
        {
            telegraph = new MeshInstance3D { Name = "Telegraph" };
            area.AddChild(telegraph);
        }

        telegraph.Mesh = mesh;
        telegraph.Position = position;
        telegraph.Visible = false;
        telegraph.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        telegraph.MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = new Color(1, 0.15f, 0.15f, 0),
        };
    }

    // Egy domború sokszögből lapos mesh a talaj síkjában (2D x → 3D X, 2D y → 3D Z)
    private static Mesh FlatPolygonMesh(Vector2[] points)
    {
        SurfaceTool surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);

        for (int i = 1; i < points.Length - 1; i++)
        {
            surface.AddVertex(new Vector3(points[0].X, 0, points[0].Y));
            surface.AddVertex(new Vector3(points[i].X, 0, points[i].Y));
            surface.AddVertex(new Vector3(points[i + 1].X, 0, points[i + 1].Y));
        }

        return surface.Commit();
    }
}
