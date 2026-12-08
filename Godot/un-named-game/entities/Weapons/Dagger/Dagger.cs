using Godot;

// Jelenet: Dagger (Node2D) → Light, Heavy, EndingLight, EndingHeavy (Area2D-k)
// A hitboxok méretét és helyét a kód állítja be a _Ready-ben (az Inspectorban az exportokkal).
public partial class Dagger : Weapon
{
    public override int EndingOrder => 1;

    // Hitbox méretek
    [ExportGroup("Hitboxes")]
    [Export] public float StabLength = 110f;
    [Export] public float StabWidth = 26f;
    [Export] public float SweepRadius = 90f;
    [Export] public float ThrowLength = 320f;
    [Export] public float ThrowWidth = 24f;
    [Export] public float DashStabLength = 150f;
    [Export] public float DashStabWidth = 36f;

    // Hitboxok
    private Area2D _light;
    private Area2D _heavy;
    private Area2D _endingLight;
    private Area2D _endingHeavy;

    public override void _Ready()
    {
        _light = GetNode<Area2D>("Light");
        _heavy = GetNode<Area2D>("Heavy");
        _endingLight = GetNode<Area2D>("EndingLight");
        _endingHeavy = GetNode<Area2D>("EndingHeavy");

        SetRect(_light, StabLength, StabWidth);
        SetHalfCircle(_heavy, SweepRadius);
        SetRect(_endingLight, ThrowLength, ThrowWidth);
        SetRect(_endingHeavy, DashStabLength, DashStabWidth);
    }

    // Light: 3 szúrás előre
    public override void Light(WeaponHolder holder, Vector2 direction)
    {
        holder.Hit(_light, direction, 1, windup: 0.1f, step: 350f);
        holder.Hit(_light, direction, 1, windup: 0.1f, delay: 0.1f, step: 350f);
        holder.Hit(_light, direction, 1, windup: 0.1f, delay: 0.1f, step: 350f);
    }

    // Heavy: félhold söprés, lassabb
    public override void Heavy(WeaponHolder holder, Vector2 direction)
    {
        holder.Hit(_heavy, direction, 2, windup: 0.2f, step: 500f);
    }

    // Kombózáró L: eldobja a pengéket (hangsúlyosan nagyobb dobás)
    public override void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        holder.Hit(_endingLight, direction, emphasized ? 4 : 3, windup: 0.25f,
                   scale: emphasized ? 1.3f : 1f);
    }

    // Kombózáró H: nagy, gyors előreugrás, a végén szúrás
    public override void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        holder.Hit(_endingHeavy, direction, emphasized ? 5 : 4,
                   windup: emphasized ? 0.35f : 0.3f,
                   step: emphasized ? 1400f : 1150f,
                   scale: emphasized ? 1.3f : 1f);
    }
}