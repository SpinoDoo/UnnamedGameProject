using Godot;

public partial class WeaponHolder : Node2D
{
    private static readonly StringName LightInput = "attack_light";
    private static readonly StringName HeavyInput = "attack_heavy";

    public static WeaponHolder Instance { get; private set; }

    // A két slot
    public Weapon First = new Daggers();
    public Weapon Second = new ClockOnChain();

    // Időzítés
    [ExportGroup("Timing")]
    [Export] public float LightStepTime = 0.25f;
    [Export] public float HeavyStepTime = 0.45f;
    [Export] public float EndingGap = 0.15f;
    [Export] public float EndingCooldown = 1f;

    [Export] public float Knockback = 250f;
    [Export] public float Recovery = 0.15f;
    [Export] public float InputBuffer = 0.2f;

    private float _cooldownTimer;
    public bool CanAttack => _cooldownTimer <= 0 && !IsWindingUp;
    public bool IsBusy => IsWindingUp || _pendingTimer > 0 || _recoveryTimer > 0;

    // Kombó
    private string _comboStep = "";

    // A túl korán lenyomott ütés
    private char _bufferedInput;
    private float _bufferTimer;

    // A kombózáró második fele
    private Weapon _pendingWeapon;
    private char _pendingInput;
    private bool _pendingEmphasized;
    private Vector2 _pendingDirection;
    private float _pendingTimer;

    // Az éppen készülő ütés
    private enum Shape { Arc, Line, Circle }

    private Shape _shape;
    private Vector2 _direction;
    private int _damage;
    private float _range;
    private float _width;
    private float _windupTime;
    private float _windupTimer;
    private bool IsWindingUp => _windupTimer > 0;

    // Villanás a találat után
    private const float FlashTime = 0.12f;
    private float _flashTimer;

    // Találat után még egy kicsit áll
    private float _recoveryTimer;

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Timerek
        if (_cooldownTimer > 0)
            _cooldownTimer -= dt;

        if (_recoveryTimer > 0)
            _recoveryTimer -= dt;

        // Felkészülés, a végén találat
        if (IsWindingUp)
        {
            _windupTimer -= dt;
            if (_windupTimer <= 0)
                Strike();
            QueueRedraw();
        }

        // A kombózáró második fele, csak ha az első már betalált
        if (_pendingTimer > 0 && !IsWindingUp)
        {
            _pendingTimer -= dt;
            if (_pendingTimer <= 0)
                PlayEnding(_pendingWeapon, _pendingInput, _pendingDirection, _pendingEmphasized);
        }

        // Villanás
        if (_flashTimer > 0)
        {
            _flashTimer -= dt;
            QueueRedraw();
        }

        // Input: megjegyzi, és amint lehet, elindítja
        if (Input.IsActionJustPressed(LightInput))
            BufferInput('L');
        else if (Input.IsActionJustPressed(HeavyInput))
            BufferInput('H');

        if (_bufferTimer > 0)
        {
            _bufferTimer -= dt;
            if (CanAttack)
            {
                _bufferTimer = 0;
                OnInput(_bufferedInput);
            }
        }
    }

    private void BufferInput(char input)
    {
        _bufferedInput = input;
        _bufferTimer = InputBuffer;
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
        }
        else if (_comboStep.Length == 1)
        {
            // 2. ütés: a 2. slot fegyvere
            _comboStep += input;
            UseNormal(Second, input, direction);
            _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
        }
        else
        {
            // 3. ütés: a kombózáró
            ComboEnding(direction);
            _cooldownTimer = EndingCooldown;
            _comboStep = "";
        }
    }

    private void UseNormal(Weapon weapon, char input, Vector2 direction)
    {
        if (input == 'L')
            weapon.Light(this, direction);
        else
            weapon.Heavy(this, direction);
    }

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

    private Vector2 MouseDirection()
    {
        return (GetGlobalMousePosition() - GlobalPosition).Normalized();
    }

    // Eszközök a fegyvereknek

    public void HitArc(Vector2 direction, int damage, float range, float windup = 0.1f, float step = 0f)
    {
        StartAttack(Shape.Arc, direction, damage, range, 0f, windup, step);
    }

    public void HitLine(Vector2 direction, int damage, float length, float width, float windup = 0.1f, float step = 0f)
    {
        StartAttack(Shape.Line, direction, damage, length, width, windup, step);
    }

    public void HitCircle(Vector2 direction, int damage, float range, float windup = 0.1f)
    {
        StartAttack(Shape.Circle, direction, damage, range, 0f, windup, 0f);
    }

    public void Lunge(Vector2 direction, float speed)
    {
        CharacterBody2D player = GetParent<CharacterBody2D>();
        player.Velocity = direction * speed;
    }

    // Ütés: felkészülés, majd találat

    private void StartAttack(Shape shape, Vector2 direction, int damage, float range, float width, float windup, float step)
    {
        _shape = shape;
        _direction = direction;
        _damage = damage;
        _range = range;
        _width = width;
        _windupTime = windup;
        _windupTimer = windup;
        _flashTimer = 0;

        // step = 0 esetén megállítja a játékost
        Lunge(direction, step);

        if (windup <= 0)
            Strike();

        QueueRedraw();
    }

    private void Strike()
    {
        _windupTimer = 0;

        foreach (Node node in GetTree().GetNodesInGroup(Enemys.EnemyGroup))
        {
            if (node is not Enemys enemy) continue;

            Vector2 vektor = enemy.GlobalPosition - GlobalPosition;

            if (!IsInside(vektor))
                continue;

            enemy.TakeDamage(_damage);

            Vector2 push = _shape == Shape.Line ? _direction : vektor.Normalized();
            enemy.ApplyKnockback(push * Knockback);
        }

        _flashTimer = FlashTime;

        // Kombó közben a következő ütésig áll, a kombózáró után csak a Recovery ideig
        _recoveryTimer = _comboStep.Length > 0 ? _cooldownTimer : Recovery;
    }

    private bool IsInside(Vector2 vektor)
    {
        if (_shape == Shape.Line)
        {
            float along = vektor.Dot(_direction);
            float side = Mathf.Abs(vektor.Cross(_direction));
            return along >= 0 && along <= _range && side <= _width / 2;
        }

        if (vektor.LengthSquared() > _range * _range)
            return false;

        if (_shape == Shape.Arc)
            return _direction.Dot(vektor.Normalized()) >= 0;

        return true;
    }

    // Rajzolás

    public override void _Draw()
    {
        if (IsWindingUp)
        {
            float progress = 1f - _windupTimer / _windupTime;
            DrawShape(1f, new Color(1, 1, 1, 0.12f));
            DrawShape(progress, new Color(1, 0.15f, 0.15f, 0.6f));
        }
        else if (_flashTimer > 0)
        {
            DrawShape(1f, new Color(1, 1, 1, 0.8f));
        }
    }

    private void DrawShape(float progress, Color color)
    {
        if (progress <= 0)
            return;

        if (_shape == Shape.Line)
        {
            DrawLine(Vector2.Zero, _direction * _range * progress, color, _width);
            return;
        }

        // Arc: oldalról oldalra söpör, Circle: körbefordul
        float start = _shape == Shape.Arc ? _direction.Angle() - Mathf.Pi / 2 : _direction.Angle();
        float size = _shape == Shape.Arc ? Mathf.Pi : Mathf.Tau;
        FillSector(_range, start, start + size * progress, color);
    }

    private void FillSector(float radius, float from, float to, Color color)
    {
        if (to - from >= Mathf.Tau)
        {
            DrawCircle(Vector2.Zero, radius, color);
            return;
        }

        if (to - from < 0.01f)
            return;

        const int steps = 24;
        Vector2[] points = new Vector2[steps + 2];
        points[0] = Vector2.Zero;

        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(from, to, i / (float)steps);
            points[i + 1] = Vector2.FromAngle(angle) * radius;
        }

        DrawColoredPolygon(points, color);
    }
}