using Godot;

// Jelenet: Dagger (Node3D) → Light, Heavy, EndingLight, EndingHeavy (Area3D-k)
// A Heavy alatt CollisionPolygon3D, a többi alatt CollisionShape3D.
// A hitboxok méretét és helyét a kód állítja be a _Ready-ben (méterben).
public partial class Dagger : Weapon
{
    public override int EndingOrder => 1;

    // Hitbox méretek
    [ExportGroup("Hitboxes")]
    [Export] public float StabLength = 2.2f;
    [Export] public float StabWidth = 0.5f;
    [Export] public float SweepRadius = 1.8f;
    [Export] public float ThrowLength = 6.4f;
    [Export] public float ThrowWidth = 0.5f;
    [Export] public float DashStabLength = 3f;
    [Export] public float DashStabWidth = 0.7f;

    // Hitboxok
    private Area3D _light;
    private Area3D _heavy;
    private Area3D _endingLight;
    private Area3D _endingHeavy;

    public override void _Ready()
    {
        _light = GetNode<Area3D>("Light");
        _heavy = GetNode<Area3D>("Heavy");
        _endingLight = GetNode<Area3D>("EndingLight");
        _endingHeavy = GetNode<Area3D>("EndingHeavy");

        SetBox(_light, StabLength, StabWidth);
        SetHalfCircle(_heavy, SweepRadius);
        SetBox(_endingLight, ThrowLength, ThrowWidth);
        SetBox(_endingHeavy, DashStabLength, DashStabWidth);
    }

    // Light: 3 szúrás előre
    public override void Light(WeaponHolder holder, Vector3 direction)
    {
        holder.Hit(_light, direction, 1, windup: 0.1f, step: 7f);
        holder.Hit(_light, direction, 1, windup: 0.1f, delay: 0.1f, step: 7f);
        holder.Hit(_light, direction, 1, windup: 0.1f, delay: 0.1f, step: 7f);
    }

    // Heavy: félhold söprés, lassabb
    public override void Heavy(WeaponHolder holder, Vector3 direction)
    {
        holder.Hit(_heavy, direction, 2, windup: 0.2f, step: 10f);
    }

    // Kombózáró L: eldobja a pengéket (hangsúlyosan nagyobb dobás)
    public override void EndingL(WeaponHolder holder, Vector3 direction, bool emphasized)
    {
        holder.Hit(_endingLight, direction, emphasized ? 4 : 3, windup: 0.25f,
                   scale: emphasized ? 1.3f : 1f);
    }

    // Kombózáró H: nagy, gyors előreugrás, a végén szúrás
    public override void EndingH(WeaponHolder holder, Vector3 direction, bool emphasized)
    {
        holder.Hit(_endingHeavy, direction, emphasized ? 5 : 4,
                   windup: emphasized ? 0.35f : 0.3f,
                   step: emphasized ? 28f : 23f,
                   scale: emphasized ? 1.3f : 1f);
    }
}
