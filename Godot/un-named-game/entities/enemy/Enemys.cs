using Godot;

public partial class Enemys : CharacterBody3D
{
    public static readonly StringName EnemyGroup = "enemy";

    [ExportGroup("Stats")]
    [Export] public int MaxHp = 3;
    [Export] public float MoveSpeed = 3f;
    [Export] public float KnockbackFriction = 18f;

    [ExportGroup("Attack")]
    [Export] public float AttackRange = 2.5f;
    [Export] public float AttackCooldown = 1f;
    [Export] public int Damage = 1;

    private int _hp;
    private bool _isDead;
    private Vector3 _knockback;
    private Vector3 _facing = Vector3.Right;

    public int Hp => _hp;
    public bool IsDead => _isDead;
    public Vector3 Facing => _facing;

    public override void _Ready()
    {
        _hp = MaxHp;
        AddToGroup(EnemyGroup);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector3 velocity = Velocity;

        // Knockback
        _knockback = _knockback.MoveToward(Vector3.Zero, KnockbackFriction * dt);
        bool stunned = _knockback != Vector3.Zero;


        Vector3 move = Vector3.Zero;
        if (!stunned && Mc.Instance != null)
        {
            Vector3 toPlayer = Mc.Instance.GlobalPosition - GlobalPosition;
            toPlayer.Y = 0;

            if (toPlayer.LengthSquared() > AttackRange * AttackRange)
            {
                _facing = toPlayer.Normalized();
                move = _facing * MoveSpeed;
            }

        }

        velocity.X = move.X + _knockback.X;
        velocity.Z = move.Z + _knockback.Z;
        Velocity = velocity;


        if (velocity != Vector3.Zero || !IsOnFloor())
            MoveAndSlide();
    }

    public void TakeDamage(int damage)
    {
        if (_isDead)
            return;

        _hp -= damage;
        if (_hp <= 0)
            Die();
    }

    public void ApplyKnockback(Vector3 force)
    {
        force.Y = 0;
        _knockback = force;
    }

    private void Die()
    {
        _isDead = true;
        QueueFree();
    }
}
