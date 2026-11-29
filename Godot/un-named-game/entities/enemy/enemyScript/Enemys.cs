using Godot;

public partial class Enemys : CharacterBody2D
{
    public static readonly StringName EnemyGroup = "enemy";

    // Stats
    [ExportGroup("Health")]
    [Export] public int MaxHp = 1;

    [ExportGroup("Movement")]
    [Export] public float MoveSpeed = 80f;
    [Export] public float KnockbackFriction = 900f;

    [ExportGroup("Attack")]
    [Export] public float AttackRange = 125f;
    [Export] public float AttackCooldown = 1.2f;
    [Export] public int Damage = 1;
    

    private int _hp;
    private bool _isDead;
    private Vector2 _knockback;

    public int Hp => _hp;
    public bool IsDead => _isDead;
    public int Facing { get; private set; } = 1;

    // Lifecycle
    public override void _Ready()
    {
        _hp = MaxHp;
        AddToGroup(EnemyGroup);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_isDead)
            return;

        float dt = (float)delta;

        // Knockback
        _knockback = _knockback.MoveToward(Vector2.Zero, KnockbackFriction * dt);
        bool stunned = _knockback != Vector2.Zero;

        // Chase
        Vector2 chase = Vector2.Zero;
        Mc player = Mc.Instance;
        if (player != null && !stunned)
        {
            Vector2 toPlayer = player.GlobalPosition - GlobalPosition;

            if (toPlayer.X != 0f)
                Facing = toPlayer.X > 0f ? 1 : -1;

            if (toPlayer.LengthSquared() > AttackRange * AttackRange)
                chase = toPlayer.Normalized() * MoveSpeed;
        }

        // Movement
        Vector2 velocity = chase + _knockback;
        Velocity = velocity;
        if (velocity != Vector2.Zero)
            MoveAndSlide();
    }

    // Damage
    public void TakeDamage(int amount)
    {
        if (_isDead)
            return;

        _hp -= amount;
        if (_hp <= 0)
            Die();
    }

    public void ApplyKnockback(Vector2 force)
    {
        if (_isDead)
            return;

        _knockback = force;
    }

    private void Die()
    {
        _isDead = true;
        QueueFree();
    }
}