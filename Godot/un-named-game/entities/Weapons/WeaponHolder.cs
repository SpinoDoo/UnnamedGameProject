using Godot;
using System;

public partial class WeaponHolder : Node2D
{
    private static readonly StringName lightAttack= "attack_light";
    private static readonly StringName heavyAttack = "attack_heavy";


    [ExportGroup("Light Attack")]
    [Export] public int LightDamage = 1;
    [Export] public float LightRange = 100f;
    [Export] public float LightCooldown = 1f;

    [ExportGroup("Heavy Attack")]
    [Export] public int HeavyDamage = 3;
    [Export] public float HeavyRange = 130f;
    [Export] public float HeavyCooldown = 2f;

    [Export] public float Knockback = 250f;

    private float _cooldownTimer;
    private bool CanAttack => _cooldownTimer <= 0;

    //Combo system variables
    [ExportGroup("Combo")]
    [Export] public int MaxCombo = 3;
    [Export] public float ComboWindow = 0.6f;
    [Export] public float ComboLightAttackTime = 0.25f;
    [Export] public float ComboHeavyAttackTime = 0.25f;

    private int _comboStep;
    private float _comboTimer;

    // A rajzoláshoz
    private float _showTimer;
    private float _showRange;
    private Vector2 _showDirection;
    private Color _showColor;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;



        if(!CanAttack) _cooldownTimer -= dt;

        if (_showTimer > 0)
        {
            _showTimer -= dt;
            QueueRedraw();
        }


        if (Input.IsActionJustPressed(lightAttack) && CanAttack)
        {
            LightAttack();
        }
        else if (Input.IsActionJustPressed(heavyAttack) && CanAttack)
        {
            HeavyAttack();
        }

    }

    private void LightAttack()
    {
        _comboStep++;
        if (_comboStep > MaxCombo)
        {
            ResetCombo();
            _cooldownTimer = LightCooldown; 
        }
        else
        {
            _cooldownTimer = ComboLightAttackTime;
            _comboTimer = ComboWindow;
        }



        // 1. ütés: 1 sebzés, 2. ütés: 2, 3. ütés: 3
        int damage = LightDamage + (_comboStep - 1);
        Hit(damage, LightRange);

        // minél későbbi a kombóban, annál pirosabb
        byte gb = (byte)(255 - _comboStep * 60);
        Show(LightRange, Color.Color8(255, gb, gb));
    }

    private void HeavyAttack()
    {
        int damage = HeavyDamage;
        if (_comboStep >= 2)
            damage += 2;       // két könnyű után erősebb (LLH)

        Hit(damage, HeavyRange);
        Show(HeavyRange, new Color(1, 0.3f, 0.2f));

        _cooldownTimer = HeavyCooldown;
        ResetCombo();
    }



    private void Hit(int damage, float range)
    {

        Vector2 direction = (GetGlobalMousePosition() - GlobalPosition).Normalized();
        _showDirection = direction;

        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {


            if (node is not Enemys enemy) continue;

            Vector2 vektor = enemy.GlobalPosition - GlobalPosition;


            if(vektor.LengthSquared() > range * range)
                continue;

            
            if (direction.Dot(vektor.Normalized()) < 0)
                continue;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(vektor.Normalized() * Knockback);
        }
    }


    private void Show(float range, Color color)
    {
        _showRange = range;
        _showColor = color;
        _showTimer = 0.15f;
        QueueRedraw();
    }

    
    public override void _Draw()
    {
        if (_showTimer <= 0)
            return;

        float angle = _showDirection.Angle();
        DrawArc(Vector2.Zero, _showRange, angle - Mathf.Pi / 2, angle + Mathf.Pi / 2, 24, _showColor, 3f);
        DrawLine(Vector2.Zero, _showDirection * _showRange, _showColor, 2f);
    }

    private void ResetCombo()
    {
        _comboStep = 0;
        _comboTimer = 0;
    }
}
