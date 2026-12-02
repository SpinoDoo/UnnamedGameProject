using Godot;

public partial class WeaponHolder : Node2D
{
    private static readonly StringName LightInput = "attack_light";
    private static readonly StringName HeavyInput = "attack_heavy";

    // A két slot
    public Weapon First = new Daggers();
    public Weapon Second = new ClockOnChain();

    // Időzítés
    [ExportGroup("Timing")]
    [Export] public float LightStepTime = 0.25f;
    [Export] public float HeavyStepTime = 0.45f;
    [Export] public float ComboWindow = 0.6f;
    [Export] public float EndingGap = 0.2f;
    [Export] public float EndingCooldown = 1f;

    [Export] public float Knockback = 250f;

    private float _cooldownTimer;
    private bool CanAttack => _cooldownTimer <= 0;

    // Kombó
    private string _comboStep = "";
    private float _comboTimer;

    // A kombózáró második fele
    private Weapon _pendingWeapon;
    private char _pendingInput;
    private bool _pendingEmphasized;
    private Vector2 _pendingDirection;
    private float _pendingTimer;

    // Rajzolás
    private enum Shape { Arc, Line, Circle }

    private Shape _showShape;
    private float _showTimer;
    private float _showRange;
    private float _showWidth;
    private Vector2 _showDirection;
    private Color _showColor;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Timerek
        if (!CanAttack)
            _cooldownTimer -= dt;

        if (_comboTimer > 0)
        {
            _comboTimer -= dt;
            if (_comboTimer <= 0)
                ResetCombo();
        }

        // A kombózáró második fele
        if (_pendingTimer > 0)
        {
            _pendingTimer -= dt;
            if (_pendingTimer <= 0)
            {
                PlayEnding(_pendingWeapon, _pendingInput, _pendingDirection, _pendingEmphasized);
            }
        }

        // Rajz
        if (_showTimer > 0)
        {
            _showTimer -= dt;
            QueueRedraw();
        }

        // Input
        if (CanAttack) 
        {
            if (Input.IsActionJustPressed(LightInput))
                OnInput('L');
            else if (Input.IsActionJustPressed(HeavyInput))
                OnInput('H');
        }
    }

    private void OnInput(char input)
    {
        Vector2 direction = MouseDirection();

        if (_comboStep.Length == 0)
        {
            // 1. ütés: az 1. slot fegyvere
            _comboStep += input;
            UseNormal(First, input, direction);
            _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
            _comboTimer = ComboWindow;
            //StartComboWait(input);
        }
        else if (_comboStep.Length == 1)
        {
            // 2. ütés: a 2. slot fegyvere
            _comboStep += input;
            UseNormal(Second, input, direction);
            _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
            _comboTimer = ComboWindow;
            //StartComboWait(input);
        }
        else
        {
            // 3. ütés: a kombózáró
            ComboEnding(direction);
            _cooldownTimer = EndingCooldown;
            ResetCombo();
        }
    }

    private void UseNormal(Weapon weapon, char input, Vector2 direction)
    {
        if (input == 'L')
            weapon.Light(this, direction);
        else
            weapon.Heavy(this, direction);
    }

    //private void StartComboWait(char input)
    //{
    //    _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
    //    _comboTimer = ComboWindow;
    //}

    private void ComboEnding(Vector2 direction)
    {
        char firstInput = _comboStep[0];
        char secondInput = _comboStep[1];

        // A kisebb EndingOrder jön előbb, a hangsúly mindig az 1. sloté
        if (First.EndingOrder <= Second.EndingOrder)
        {
            PlayEnding(First, firstInput, direction, true);
            QueueEnding(Second, secondInput, direction, false);
        }
        else
        {
            PlayEnding(Second, secondInput, direction, false);
            QueueEnding(First, firstInput, direction, true);
        }
    }

    private void PlayEnding(Weapon weapon, char input, Vector2 direction, bool emphasized)
    {
        if (input == 'L')
            weapon.EndingL(this, direction, emphasized);
        else
            weapon.EndingH(this, direction, emphasized);
    }

    private void QueueEnding(Weapon weapon, char input, Vector2 direction, bool emphasized)
    {
        _pendingWeapon = weapon;
        _pendingInput = input;
        _pendingDirection = direction;
        _pendingEmphasized = emphasized;
        _pendingTimer = EndingGap;
    }

    private void ResetCombo()
    {
        _comboStep = "";
        _comboTimer = 0;
    }

    private Vector2 MouseDirection()
    {
        return (GetGlobalMousePosition() - GlobalPosition).Normalized();
    }

    // Eszközök a fegyvereknek

    public void HitArc(Vector2 direction, int damage, float range)
    {
        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {
            if (node is not Enemys enemy) continue;

            Vector2 vektor = enemy.GlobalPosition - GlobalPosition;

            if (vektor.LengthSquared() > range * range)
                continue;

            if (direction.Dot(vektor.Normalized()) < 0)
                continue;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(vektor.Normalized() * Knockback);
        }

        ShowArc(direction, range, new Color(1, 1, 1));
    }

    public void HitLine(Vector2 direction, int damage, float length, float width)
    {
        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {
            if (node is not Enemys enemy) continue;

            Vector2 vektor = enemy.GlobalPosition - GlobalPosition;

            float along = vektor.Dot(direction);
            float side = Mathf.Abs(vektor.Cross(direction));

            if (along < 0 || along > length || side > width / 2)
                continue;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(direction * Knockback);
        }

        ShowLine(direction, length, width, new Color(1, 0.6f, 0.2f));
    }

    public void HitCircle(int damage, float range)
    {
        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {
            if (node is not Enemys enemy) continue;

            Vector2 vektor = enemy.GlobalPosition - GlobalPosition;

            if (vektor.LengthSquared() > range * range)
                continue;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(vektor.Normalized() * Knockback);
        }

        ShowCircle(range, new Color(0.6f, 0.4f, 1f));
    }

    //public void Lunge(Vector2 direction, float speed)
    //{
    //    CharacterBody2D player = GetParent<CharacterBody2D>();
    //    player.Velocity = direction * speed;
    //}

    // Rajzolás

    private void ShowArc(Vector2 direction, float range, Color color)
    {
        _showShape = Shape.Arc;
        _showDirection = direction;
        _showRange = range;
        _showColor = color;
        StartShow();
    }

    private void ShowLine(Vector2 direction, float length, float width, Color color)
    {
        _showShape = Shape.Line;
        _showDirection = direction;
        _showRange = length;
        _showWidth = width;
        _showColor = new Color(color, 0.5f);
        StartShow();
    }

    private void ShowCircle(float range, Color color)
    {
        _showShape = Shape.Circle;
        _showRange = range;
        _showColor = color;
        StartShow();
    }

    private void StartShow()
    {
        _showTimer = 0.15f;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_showTimer <= 0)
            return;

        if (_showShape == Shape.Line)
        {
            DrawLine(Vector2.Zero, _showDirection * _showRange, _showColor, _showWidth);
            return;
        }

        if (_showShape == Shape.Circle)
        {
            DrawArc(Vector2.Zero, _showRange, 0, Mathf.Tau, 48, _showColor, 3f);
            return;
        }

        float angle = _showDirection.Angle();
        DrawArc(Vector2.Zero, _showRange, angle - Mathf.Pi / 2, angle + Mathf.Pi / 2, 24, _showColor, 3f);
        DrawLine(Vector2.Zero, _showDirection * _showRange, _showColor, 2f);
    }
}