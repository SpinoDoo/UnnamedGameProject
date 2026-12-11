using Godot;

public partial class Mc : CharacterBody3D
{
    // Input
    private static readonly StringName MoveLeft = "Left";
    private static readonly StringName MoveRight = "Right";
    private static readonly StringName MoveUp = "Up";
    private static readonly StringName MoveDown = "Bottom";

    // Movement (3D-ben méterben: a 2D-s 300 pixel/mp kb. 6 méter/mp)
    [ExportGroup("Movement")]
    [Export] public float MaxSpeed = 6f;
    [Export] public float Acceleration = 40f;
    [Export] public float Friction = 50f;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // Gravitáció


        // Input: a talaj síkján (X és Z)
        Vector2 input = Input.GetVector(MoveRight, MoveLeft, MoveDown, MoveUp);
        Vector3 direction = new Vector3(input.X, 0, input.Y);

        // Movement
        Vector3 target = direction * MaxSpeed;
        float maxChange = (direction != Vector3.Zero ? Acceleration : Friction) * dt;

        velocity.X = Mathf.MoveToward(velocity.X, target.X, maxChange);
        velocity.Z = Mathf.MoveToward(velocity.Z, target.Z, maxChange);

        Velocity = velocity;
        MoveAndSlide();
    }
}