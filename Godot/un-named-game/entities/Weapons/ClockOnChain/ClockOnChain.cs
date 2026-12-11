using Godot;

// Jelenet: ClockOnChain (Node3D) → LightFirst, LightSecond, Heavy, EndingLight, EndingHeavy (Area3D-k)
// Mindegyik alatt egy CollisionShape3D. A méretet és a helyet a kód állítja be (méterben).
public partial class ClockOnChain : Weapon
{
    public override int EndingOrder => 2;

    // Hitbox méretek
    [ExportGroup("Hitboxes")]
    [Export] public float ChainLength = 4.4f;
    [Export] public float ChainWidth = 0.36f;
    [Export] public float WeightRadius = 0.9f;
    [Export] public float DariusRadius = 3f;
    [Export] public float EndingDariusRadius = 3.6f;
    [Export] public float ImpactRadius = 1.4f;

    // Sweet spot: ennél közelebb a játékoshoz nagyobb a sebzés
    [ExportGroup("Sweet spot")]
    [Export] public float SweetSpotRadius = 1.4f;
    [Export] public float EndingSweetSpotRadius = 1.7f;

    // Hitboxok
    private Area3D _lightFirst;
    private Area3D _lightSecond;
    private Area3D _heavy;
    private Area3D _endingLight;
    private Area3D _endingHeavy;

    public override void _Ready()
    {
        _lightFirst = GetNode<Area3D>("LightFirst");
        _lightSecond = GetNode<Area3D>("LightSecond");
        _heavy = GetNode<Area3D>("Heavy");
        _endingLight = GetNode<Area3D>("EndingLight");
        _endingHeavy = GetNode<Area3D>("EndingHeavy");

        SetBox(_lightFirst, ChainLength, ChainWidth);
        SetCircle(_lightSecond, WeightRadius, ChainLength);   // a lánc végén
        SetCircle(_heavy, DariusRadius);                       // a játékos körül
        SetCircle(_endingLight, EndingDariusRadius);           // a játékos körül
        SetCircle(_endingHeavy, ImpactRadius);                 // a helyét az EndingH állítja
    }

    // Light: kidobja a láncot, a súly a végén nagyot üt, visszahúzáskor kisebbet
    public override void Light(WeaponHolder holder, Vector3 direction)
    {
        holder.Hit(_lightFirst, direction, 1, windup: 0.15f);
        holder.Hit(_lightSecond, direction, 4, windup: 0.05f);
        holder.Hit(_lightFirst, direction, 1, windup: 0.1f, delay: 0.1f);
    }

    // Heavy: Darius Q, a belső kör nagyobbat sebez
    public override void Heavy(WeaponHolder holder, Vector3 direction)
    {
        holder.Hit(_heavy, direction, 2, windup: 0.35f,
                   sweetSpotRadius: SweetSpotRadius, sweetSpotDamage: 4);
    }

    // Kombózáró L: nagy Darius Q
    public override void EndingL(WeaponHolder holder, Vector3 direction, bool emphasized)
    {
        holder.Hit(_endingLight, direction, 2, windup: 0.4f,
                   scale: emphasized ? 1.3f : 1f,
                   sweetSpotRadius: EndingSweetSpotRadius, sweetSpotDamage: emphasized ? 6 : 5);
    }

    // Kombózáró H: a súlyt az egérhez csapja, de legfeljebb a Darius kör széléig
    public override void EndingH(WeaponHolder holder, Vector3 direction, bool emphasized)
    {
        float scale = emphasized ? 1.4f : 1f;

        Vector3 toMouse = holder.MouseGroundPoint() - GlobalPosition;
        toMouse.Y = 0;
        float distance = Mathf.Min(toMouse.Length(), DariusRadius);

        // A scale a távolságot is nagyítja, ezért elosztjuk vele, hogy pontosan az egérnél legyen
        SetCircle(_endingHeavy, ImpactRadius, distance / scale);

        holder.Hit(_endingHeavy, direction, emphasized ? 6 : 5, windup: 0.45f, scale: scale);
    }
}
