using Godot;
using System.Collections.Generic;

public partial class WeaponHolder : Node2D
{
    // Input
    private static readonly StringName LightInput = "attack_light";
    private static readonly StringName HeavyInput = "attack_heavy";

    private const char Light = 'L';
    private const char Heavy = 'H';
    private const char NoInput = '\0';

    // Phases
    public enum AttackPhase
    {
        None,
        Windup,
        Active,
        Recovery,
    }

    // Weapon
    [ExportGroup("Weapon")]
    [Export] public WeaponData CurrentWeapon;

    // Combo
    [ExportGroup("Combo")]
    [Export] public int MaxComboLength = 3;
    [Export] public float InputBufferTime = 0.2f;
    [Export] public float BlinkComboGrace = 0.3f;

    // Aim
    [ExportGroup("Aim")]
    [Export] public bool AimWithMouse = false;

    // Hit
    [ExportGroup("Hit")]
    [Export] public float HitStopTimeScale = 0.05f;
    [Export] public int MaxHitsPerQuery = 64;

    // References
    [ExportGroup("References")]
    [Export] public RangeIndicator Indicator;
    [Export] public Camera Camera;

    private Mc _owner;

    private string _comboSequence = "";
    private float _comboWindowLeft;

    private char _bufferedInput = NoInput;
    private float _bufferLeft;

    // Attack state
    private AttackPhase _phase = AttackPhase.None;
    private float _phaseTimeLeft;
    private AttackData _currentAttack;
    private Vector2 _attackDirection = Vector2.Right;
    private readonly HashSet<Enemys> _hitThisSwing = new();

    // Hit detection
    private readonly CircleShape2D _circleShape = new();
    private readonly RectangleShape2D _rectShape = new();
    private PhysicsShapeQueryParameters2D _query;

    // Public state
    public Mc Player => _owner;
    public AttackPhase Phase => _phase;
    public AttackData CurrentAttack => _currentAttack;
    public Vector2 AttackDirection => _attackDirection;
    public Vector2 AttackOrigin => Indicator != null ? Indicator.GlobalPosition : (_owner != null ? _owner.GlobalPosition : GlobalPosition);
    public Node SpawnParent => GetTree().CurrentScene ?? GetTree().Root;

    public bool IsAttacking => _phase != AttackPhase.None;
    public float MoveSpeedMultiplier => IsAttacking && _currentAttack != null ? _currentAttack.MoveSpeedMultiplier : 1f;
    public bool CanBlinkNow => _phase == AttackPhase.None
        || (_phase == AttackPhase.Recovery && _currentAttack != null && _currentAttack.CanBlinkCancel);

    public Vector2 LungeVelocity
    {
        get
        {
            if (_phase != AttackPhase.Active || _currentAttack == null || _currentAttack.Active <= 0f)
                return Vector2.Zero;
            return _attackDirection * (_currentAttack.LungeDistance / _currentAttack.Active);
        }
    }

    // Lifecycle
    public override void _Ready()
    {
        Indicator ??= GetNodeOrNull<RangeIndicator>("RangeIndicator");
        Camera ??= GetNodeOrNull<Camera>("../Camera2D");

        _owner = Owner as Mc ?? GetParent() as Mc;

        _query = new PhysicsShapeQueryParameters2D
        {
            CollideWithBodies = true,
            CollideWithAreas = false,
        };

        if (_owner != null)
            _query.Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        GD.Print($"[WH] owner={_owner}, weapon={CurrentWeapon}, indicator={Indicator}, combos={CurrentWeapon?.Combos.Count}");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Input
        ReadInput(dt);

        // Phase
        UpdatePhase(dt);

        // Combo window
        if (_phase == AttackPhase.None && _comboSequence.Length > 0)
        {
            _comboWindowLeft -= dt;
            if (_comboWindowLeft <= 0f)
                ResetCombo();
        }
    }

    // Weapon
    public void EquipWeapon(WeaponData weapon)
    {
        if (IsAttacking)
            EndAttack();

        CurrentWeapon = weapon;
        ResetCombo();
    }

    // Input
    private void ReadInput(float dt)
    {
        if (Input.IsActionJustPressed(LightInput)) GD.Print("[WH] light lenyomva");
        if (Input.IsActionJustPressed(HeavyInput)) GD.Print("[WH] heavy lenyomva");


        if (Input.IsActionJustPressed(LightInput))
        {
            _bufferedInput = Light;
            _bufferLeft = InputBufferTime;
        }
        else if (Input.IsActionJustPressed(HeavyInput))
        {
            _bufferedInput = Heavy;
            _bufferLeft = InputBufferTime;
        }
        else if (_bufferedInput != NoInput)
        {
            _bufferLeft -= dt;
            if (_bufferLeft <= 0f)
                _bufferedInput = NoInput;
        }

        if (_bufferedInput != NoInput && (_phase == AttackPhase.None || _phase == AttackPhase.Recovery))
        {
            if (!TryStartAttack(_bufferedInput))
                _bufferedInput = NoInput;
        }
    }

    // Combo
    private bool TryStartAttack(char input)
    {
        if (CurrentWeapon == null || _owner == null)
            return false;

        string next = _comboSequence + input;
        GD.Print($"[WH] keresett kombó: {next}, talált: {CurrentWeapon.GetAttack(next)}");
        AttackData attack = next.Length <= MaxComboLength ? CurrentWeapon.GetAttack(next) : null;

        if (attack == null)
        {
            next = input.ToString();
            attack = CurrentWeapon.GetAttack(next);
            if (attack == null)
                return false;
        }

        _comboSequence = next;
        _bufferedInput = NoInput;
        StartAttack(attack);
        return true;
    }

    private void ResetCombo()
    {
        _comboSequence = "";
        _comboWindowLeft = 0f;
    }

    // Blink cancel
    public void OnBlink()
    {
        if (_phase == AttackPhase.Recovery)
            EndAttack();

        _comboWindowLeft = Mathf.Max(_comboWindowLeft, BlinkComboGrace);
    }

    // Attack
    private void StartAttack(AttackData attack)
    {
        if (_phase != AttackPhase.None)
            CurrentWeapon?.OnAttackEnd(_owner, _currentAttack);

        _currentAttack = attack;

        Vector2 aim = AimWithMouse ? GetGlobalMousePosition() - AttackOrigin : _owner.FacingDirection;
        _attackDirection = aim.LengthSquared() > 0.0001f ? aim.Normalized() : Vector2.Right;

        _hitThisSwing.Clear();
        CurrentWeapon.OnAttackStart(_owner, attack);
        EnterPhase(AttackPhase.Windup, attack.Windup);
    }

    private void UpdatePhase(float dt)
    {
        if (_phase == AttackPhase.None)
            return;

        if (_phase == AttackPhase.Active)
            _currentAttack.Behavior?.OnActiveTick(this);

        _phaseTimeLeft -= dt;
        if (_phaseTimeLeft > 0f)
            return;

        switch (_phase)
        {
            case AttackPhase.Windup:
                EnterPhase(AttackPhase.Active, _currentAttack.Active);
                break;
            case AttackPhase.Active:
                EnterPhase(AttackPhase.Recovery, _currentAttack.Recovery);
                break;
            case AttackPhase.Recovery:
                EndAttack();
                break;
        }
    }

    private void EnterPhase(AttackPhase phase, float duration)
    {
        GD.Print($"[WH] fázis: {phase}, behavior: {_currentAttack?.Behavior}");
        _phase = phase;
        _phaseTimeLeft = duration;

        switch (phase)
        {
            case AttackPhase.Windup:
                ShowIndicator(false);
                break;

            case AttackPhase.Active:
                ShowIndicator(true);
                Camera?.Kick(_attackDirection, _currentAttack.CameraKick);
                _currentAttack.Behavior?.OnActiveStart(this);
                break;

            case AttackPhase.Recovery:
                Indicator?.HideShape();
                break;
        }
    }

    private void EndAttack()
    {
        CurrentWeapon?.OnAttackEnd(_owner, _currentAttack);
        _phase = AttackPhase.None;
        _comboWindowLeft = _currentAttack != null ? _currentAttack.ComboWindow : 0f;
        Indicator?.HideShape();
    }

    private void ShowIndicator(bool active)
    {
        if (Indicator == null)
            return;

        if (_currentAttack?.Behavior != null)
            _currentAttack.Behavior.ShowIndicator(Indicator, _attackDirection, active);
        else
            Indicator.HideShape();
    }

    // Queries
    public Godot.Collections.Array<Godot.Collections.Dictionary> QueryCircle(Vector2 center, float radius)
    {
        _circleShape.Radius = radius;
        _query.Shape = _circleShape;
        _query.Transform = new Transform2D(0f, center);
        return GetWorld2D().DirectSpaceState.IntersectShape(_query, MaxHitsPerQuery);
    }

    public Godot.Collections.Array<Godot.Collections.Dictionary> QueryRect(Vector2 center, float angle, Vector2 size)
    {
        _rectShape.Size = size;
        _query.Shape = _rectShape;
        _query.Transform = new Transform2D(angle, center);
        return GetWorld2D().DirectSpaceState.IntersectShape(_query, MaxHitsPerQuery);
    }

    // Hits
    public void TryHitThisSwing(Enemys enemy)
    {
        if (_currentAttack == null || !_hitThisSwing.Add(enemy))
            return;

        Vector2 away = enemy.GlobalPosition - AttackOrigin;
        Vector2 knockbackDirection = away.LengthSquared() > 0.0001f ? away.Normalized() : _attackDirection;
        HitEnemy(enemy, _currentAttack, knockbackDirection);
    }

    public void HitEnemy(Enemys enemy, AttackData attack, Vector2 knockbackDirection)
    {
        if (enemy == null || enemy.IsDead || attack == null)
            return;

        enemy.TakeDamage(attack.Damage);
        enemy.ApplyKnockback(knockbackDirection * attack.Knockback);
        CurrentWeapon?.OnHit(_owner, enemy, attack);
        StartHitStop(attack.HitStop);
        Camera?.AddTrauma(attack.ScreenShake);
    }

    // Hit stop
    private void StartHitStop(float duration)
    {
        if (duration <= 0f || Engine.TimeScale < 1.0)
            return;

        Engine.TimeScale = HitStopTimeScale;
        GetTree().CreateTimer(duration, true, false, true).Timeout += () => Engine.TimeScale = 1.0;
    }
}