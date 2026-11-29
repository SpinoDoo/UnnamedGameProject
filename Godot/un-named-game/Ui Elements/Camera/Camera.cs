using Godot;

public partial class Camera : Camera2D
{
    // Shake
    [ExportGroup("Shake")]
    [Export] public float MaxOffset = 10f;
    [Export] public float TraumaDecay = 1.8f;
    [Export] public float NoiseSpeed = 35f;

    // Kick
    [ExportGroup("Kick")]
    [Export] public float KickReturnSpeed = 60f;

    private float _trauma;
    private float _time;
    private Vector2 _kick;
    private readonly FastNoiseLite _noise = new();

    // Lifecycle
    public override void _Ready()
    {
        _noise.Seed = (int)GD.Randi();
        _noise.Frequency = 0.5f;
    }

    public override void _Process(double delta)
    {
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, 0.0001));

        // Trauma
        _trauma = Mathf.Max(_trauma - TraumaDecay * dt, 0f);

        // Kick
        _kick = _kick.MoveToward(Vector2.Zero, KickReturnSpeed * dt);

        // Offset
        if (_trauma <= 0f && _kick == Vector2.Zero)
        {
            Offset = Vector2.Zero;
            return;
        }

        _time += dt * NoiseSpeed;
        float shake = _trauma * _trauma;
        Vector2 noise = new Vector2(_noise.GetNoise2D(_time, 0f), _noise.GetNoise2D(0f, _time));
        Offset = noise * MaxOffset * shake + _kick;
    }

    // Public
    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Min(_trauma + amount, 1f);
    }

    public void Kick(Vector2 direction, float strength)
    {
        _kick += direction * strength;
    }
}