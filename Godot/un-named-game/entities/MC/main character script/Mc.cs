using Godot;

public partial class Mc : CharacterBody2D
{
    // Input
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName BlinkInput = "rolling";

    public static readonly StringName PlayerGroup = "player";

    public static Mc Instance { get; private set; }

    // Movement
    [ExportGroup("Movement")]
    [Export] public float MaxSpeed = 300f;
    [Export] public float Acceleration = 1500f;
    [Export] public float Friction = 1200f;

    // Blink
    [ExportGroup("Blink")]
    [Export] public float BlinkDistance = 180f;
    [Export] public float BlinkCooldown = 1f;
    [Export] public bool BlinkStopsAtObstacles = true;

    private WeaponHolder _weapons;
    private float _blinkCooldownLeft;
    private Vector2 _moveVelocity;

    public Vector2 FacingDirection { get; private set; } = Vector2.Right;
    public bool CanBlink => _blinkCooldownLeft <= 0f && (_weapons == null || _weapons.CanBlinkNow);

    // Lifecycle
    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _Ready()
    {
        GD.PrintErr("[MC] fut");
        AddToGroup(PlayerGroup);
        _weapons = GetNodeOrNull<WeaponHolder>("WeaponHolder");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Input
        Vector2 inputDirection = Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown);
        bool attacking = _weapons != null && _weapons.IsAttacking;
        if (inputDirection != Vector2.Zero && !attacking)
            FacingDirection = inputDirection.Normalized();

        // Blink
        if (_blinkCooldownLeft > 0f)
            _blinkCooldownLeft -= dt;

        if (CanBlink && Input.IsActionJustPressed(BlinkInput))
            Blink(inputDirection);

        // Movement
        float speedMultiplier = _weapons?.MoveSpeedMultiplier ?? 1f;
        Vector2 targetVelocity = inputDirection * MaxSpeed * speedMultiplier;
        float maxChange = (inputDirection != Vector2.Zero ? Acceleration : Friction) * dt;
        _moveVelocity = _moveVelocity.MoveToward(targetVelocity, maxChange);

        Vector2 lunge = _weapons?.LungeVelocity ?? Vector2.Zero;
        Velocity = _moveVelocity + lunge;
        MoveAndSlide();
    }

    // Blink
    private void Blink(Vector2 inputDirection)
    {
        Vector2 direction = inputDirection != Vector2.Zero ? inputDirection.Normalized() : FacingDirection;
        FacingDirection = direction;
        Vector2 offset = direction * BlinkDistance;

        if (BlinkStopsAtObstacles)
            MoveAndCollide(offset);
        else
            GlobalPosition += offset;

        _blinkCooldownLeft = BlinkCooldown;
        _weapons?.OnBlink();
    }
}