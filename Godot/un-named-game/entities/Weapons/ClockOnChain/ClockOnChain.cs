using Godot;

// Jelenet: ClockOnChain (Node2D) → LightFirst, LightSecond, Heavy, EndingLight, EndingHeavy (Area2D-k)
// A hitboxok méretét és helyét a kód állítja be a _Ready-ben (az Inspectorban az exportokkal).
public partial class ClockOnChain : Weapon
{
    public override int EndingOrder => 2;

    // Hitbox méretek
    [ExportGroup("Hitboxes")]
    [Export] public float ChainLength = 220f;
    [Export] public float ChainWidth = 18f;
    [Export] public float WeightRadius = 45f;
    [Export] public float DariusRadius = 150f;
    [Export] public float EndingDariusRadius = 180f;
    [Export] public float ImpactRadius = 70f;

    // Sweet spot: ennél közelebb a játékoshoz nagyobb a sebzés
    [ExportGroup("Sweet spot")]
    [Export] public float SweetSpotRadius = 70f;
    [Export] public float EndingSweetSpotRadius = 85f;

    // Hitboxok
    private Area2D _lightFirst;
    private Area2D _lightSecond;
    private Area2D _heavy;
    private Area2D _endingLight;
    private Area2D _endingHeavy;

    public override void _Ready()
    {
        _lightFirst = GetNode<Area2D>("LightFirst");
        _lightSecond = GetNode<Area2D>("LightSecond");
        _heavy = GetNode<Area2D>("Heavy");
        _endingLight = GetNode<Area2D>("EndingLight");
        _endingHeavy = GetNode<Area2D>("EndingHeavy");

        SetRect(_lightFirst, ChainLength, ChainWidth);
        SetCircle(_lightSecond, WeightRadius, ChainLength);   // a lánc végén
        SetCircle(_heavy, DariusRadius);                       // a játékos körül
        SetCircle(_endingLight, EndingDariusRadius);           // a játékos körül
        SetCircle(_endingHeavy, ImpactRadius);                 // a helyét az EndingH állítja
    }

    // Light: kidobja a láncot, a súly a végén nagyot üt, visszahúzáskor kisebbet
    public override void Light(WeaponHolder holder, Vector2 direction)
    {
        holder.Hit(_lightFirst, direction, 1, windup: 0.15f);
        holder.Hit(_lightSecond, direction, 4, windup: 0.05f);
        holder.Hit(_lightFirst, direction, 1, windup: 0.1f, delay: 0.1f);
    }

    // Heavy: Darius Q, a belső kör nagyobbat sebez
    public override void Heavy(WeaponHolder holder, Vector2 direction)
    {
        holder.Hit(_heavy, direction, 2, windup: 0.35f,
                   sweetSpotRadius: SweetSpotRadius, sweetSpotDamage: 4);
    }

    // Kombózáró L: nagy Darius Q
    public override void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        holder.Hit(_endingLight, direction, 2, windup: 0.4f,
                   scale: emphasized ? 1.3f : 1f,
                   sweetSpotRadius: EndingSweetSpotRadius, sweetSpotDamage: emphasized ? 6 : 5);
    }

    // Kombózáró H: a súlyt az egérhez csapja, de legfeljebb a Darius kör széléig
    public override void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized)
    {
        float scale = emphasized ? 1.4f : 1f;

        float mouseDistance = GlobalPosition.DistanceTo(GetGlobalMousePosition());
        float distance = Mathf.Min(mouseDistance, DariusRadius);

        // A scale a távolságot is nagyítja, ezért elosztjuk vele, hogy pontosan az egérnél legyen
        SetCircle(_endingHeavy, ImpactRadius, distance / scale);

        holder.Hit(_endingHeavy, direction, emphasized ? 6 : 5, windup: 0.45f, scale: scale);
    }
}