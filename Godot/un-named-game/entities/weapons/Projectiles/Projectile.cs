using Godot;
using System.Collections.Generic;

public partial class Projectile : Area2D
{
    private WeaponHolder _source;
    private AttackData _attack;
    private Vector2 _direction = Vector2.Right;
    private float _speed;
    private float _lifeLeft;
    private int _pierceLeft;
    private readonly HashSet<Enemys> _alreadyHit = new();

    // Setup
    public void Launch(WeaponHolder source, AttackData attack, Vector2 direction, float speed, float lifetime, int pierce)
    {
        _source = source;
        _attack = attack;
        _direction = direction;
        _speed = speed;
        _lifeLeft = lifetime;
        _pierceLeft = pierce;
        Rotation = direction.Angle();
    }

    // Lifecycle
    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        GlobalPosition += _direction * _speed * dt;

        _lifeLeft -= dt;
        if (_lifeLeft <= 0f)
            QueueFree();
    }

    // Hit
    private void OnBodyEntered(Node2D body)
    {
        if (body is Mc || body is Summon)
            return;

        if (body is Enemys enemy)
        {
            if (enemy.IsDead || !_alreadyHit.Add(enemy))
                return;

            if (IsInstanceValid(_source))
                _source.HitEnemy(enemy, _attack, _direction);
            else if (_attack != null)
                enemy.TakeDamage(_attack.Damage);

            _pierceLeft--;
            if (_pierceLeft < 0)
                QueueFree();
            return;
        }

        QueueFree();
    }
}