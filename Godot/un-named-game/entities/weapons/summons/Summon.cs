using Godot;

public partial class Summon : CharacterBody2D
{
    public static int ActiveCount { get; private set; }

    // Stats
    [ExportGroup("Stats")]
    [Export] public float MoveSpeed = 160f;
    [Export] public float AttackRange = 45f;
    [Export] public float AttackCooldown = 0.7f;
    [Export] public int Damage = 1;
    [Export] public float Knockback = 150f;
    [Export] public float Lifetime = 10f;

    // AI
    [ExportGroup("AI")]
    [Export] public float RetargetInterval = 0.3f;
    [Export] public float FollowDistance = 80f;

    private Enemys _target;
    private float _retargetLeft;
    private float _cooldownLeft;
    private float _lifeLeft;

    // Lifecycle
    public override void _EnterTree()
    {
        ActiveCount++;
    }

    public override void _ExitTree()
    {
        ActiveCount--;
    }

    public override void _Ready()
    {
        MotionMode = MotionModeEnum.Floating;
        _lifeLeft = Lifetime;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Lifetime
        _lifeLeft -= dt;
        if (_lifeLeft <= 0f)
        {
            QueueFree();
            return;
        }

        // Timers
        if (_cooldownLeft > 0f)
            _cooldownLeft -= dt;

        _retargetLeft -= dt;
        if (_retargetLeft <= 0f || !IsValidTarget(_target))
        {
            _retargetLeft = RetargetInterval;
            _target = FindNearestEnemy();
        }

        // Movement
        Vector2 velocity = Vector2.Zero;

        if (IsValidTarget(_target))
        {
            Vector2 toTarget = _target.GlobalPosition - GlobalPosition;
            if (toTarget.LengthSquared() > AttackRange * AttackRange)
                velocity = toTarget.Normalized() * MoveSpeed;
            else
                TryAttack(toTarget);
        }
        else if (Mc.Instance != null)
        {
            Vector2 toPlayer = Mc.Instance.GlobalPosition - GlobalPosition;
            if (toPlayer.LengthSquared() > FollowDistance * FollowDistance)
                velocity = toPlayer.Normalized() * MoveSpeed;
        }

        Velocity = velocity;
        if (velocity != Vector2.Zero)
            MoveAndSlide();
    }

    // Targeting
    private static bool IsValidTarget(Enemys enemy)
    {
        return IsInstanceValid(enemy) && !enemy.IsDead;
    }

    private Enemys FindNearestEnemy()
    {
        Enemys nearest = null;
        float bestDistSq = float.MaxValue;

        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {
            if (node is not Enemys enemy || enemy.IsDead)
                continue;

            float distSq = GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                nearest = enemy;
            }
        }

        return nearest;
    }

    // Attack
    private void TryAttack(Vector2 toTarget)
    {
        if (_cooldownLeft > 0f)
            return;

        _cooldownLeft = AttackCooldown;
        _target.TakeDamage(Damage);

        Vector2 direction = toTarget.LengthSquared() > 0.0001f ? toTarget.Normalized() : Vector2.Right;
        _target.ApplyKnockback(direction * Knockback);
    }
}