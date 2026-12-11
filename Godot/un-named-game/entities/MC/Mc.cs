using Godot;

public partial class Mc : CharacterBody3D
{
    // Input
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName BlinkInput = "rolling";

    public static readonly StringName PlayerGroup = "player";

    public static Mc Instance { get; private set; }

    // Movement (méterben: 1 méter kb. 50 pixel volt 2D-ben)
    [ExportGroup("Movement")]
    [Export] public float MaxSpeed = 6f;
    [Export] public float Acceleration = 30f;
    [Export] public float Friction = 24f;
    [Export] public float AttackFriction = 60f;

    // Blink
    [ExportGroup("Blink")]
    [Export] public float BlinkDistance = 3.6f;
    [Export] public float BlinkCooldown = 1f;
    [Export] public bool BlinkStopsAtObstacles = true;

    private float _blinkCooldownLeft;
    private Vector3 _facingDirection = Vector3.Right;

    public bool CanBlink => _blinkCooldownLeft <= 0f;
    public Vector3 FacingDirection => _facingDirection;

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
        AddToGroup(PlayerGroup);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // Input
        Vector2 input = Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown);
        Vector3 inputDirection = new Vector3(input.X, 0, input.Y);
        if (inputDirection != Vector3.Zero)
            _facingDirection = inputDirection.Normalized();

        // Blink
        if (_blinkCooldownLeft > 0f)
            _blinkCooldownLeft -= dt;

        if (CanBlink && Input.IsActionJustPressed(BlinkInput))
            Blink();

        // Movement
        bool busy = WeaponHolder.Instance != null && WeaponHolder.Instance.IsBusy;

        Vector3 target = busy ? Vector3.Zero : inputDirection * MaxSpeed;
        float rate;
        if (busy)
            rate = AttackFriction;
        else
            rate = inputDirection != Vector3.Zero ? Acceleration : Friction;

        velocity = velocity.MoveToward(target, rate * dt);

        Velocity = velocity;
        MoveAndSlide();
    }

    // Blink
    private void Blink()
    {
        Vector3 offset = _facingDirection * BlinkDistance;

        if (BlinkStopsAtObstacles)
        {
            KinematicCollision3D hit = MoveAndCollide(offset, testOnly: true);

            
            if (hit != null)
                offset = hit.GetTravel();
        }

        GlobalPosition += offset;
        _blinkCooldownLeft = BlinkCooldown;
    }
}
