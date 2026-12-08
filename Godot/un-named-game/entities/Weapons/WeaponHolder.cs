using Godot;
using System.Collections.Generic;

public partial class WeaponHolder : Node2D
{
    private static readonly StringName LightInput = "attack_light";
    private static readonly StringName HeavyInput = "attack_heavy";

    public static WeaponHolder Instance { get; private set; }

    // A két slot: a WeaponHolder első két gyereke (a sorrend a jelenetfában számít)
    public Weapon First { get; private set; }
    public Weapon Second { get; private set; }

    // Időzítés
    [ExportGroup("Timing")]
    [Export] public float LightStepTime = 0.25f;
    [Export] public float HeavyStepTime = 0.45f;
    [Export] public float EndingGap = 0.15f;
    [Export] public float EndingCooldown = 1f;
    [Export] public float Recovery = 0.15f;
    [Export] public float InputBuffer = 0.2f;

    [Export] public float Knockback = 250f;

    private float _cooldownTimer;
    private float _recoveryTimer;

    public bool CanAttack => _cooldownTimer <= 0 && _current == null && _queue.Count == 0;
    public bool IsBusy => _current != null || _queue.Count > 0 || _recoveryTimer > 0;

    // Kombó
    private string _comboStep = "";

    // Input buffer
    private char _bufferedInput;
    private float _bufferTimer;

    // Egy felírt ütés („cetli”). Csak a WeaponHolder használja, ezért van itt belül.
    private class HitInfo
    {
        public Area2D Area;             // a hitbox; null = csak várakozás
        public Vector2 Direction;
        public int Damage;
        public float Delay;             // ennyit vár az előző ütés után
        public float Windup;            // ennyi ideig pirosodik a találat előtt
        public float Step;              // előrelépés sebessége (0 = megáll)
        public float Scale = 1f;        // a hitbox nagyítása minden irányba
        public float Stretch = 1f;      // csak előre nyújtja (hosszabb, de nem szélesebb)
        public float SweetSpotRadius;   // ennél közelebb a játékoshoz: SweetSpotDamage (0 = nincs)
        public int SweetSpotDamage;
    }

    // Az ütések sora
    private readonly List<HitInfo> _queue = new();
    private HitInfo _current;
    private bool _started;
    private float _delayTimer;
    private float _windupTimer;

    // Villanás a találat után
    private const float FlashTime = 0.12f;
    private float _flashTimer;
    private HitInfo _flashHit;

    public override void _EnterTree()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _Ready()
    {
        First = GetChild<Weapon>(0);
        Second = GetChild<Weapon>(1);

        // A fegyverek a játékos közepén legyenek, torzítás nélkül
        First.Position = Vector2.Zero;
        First.Scale = Vector2.One;
        Second.Position = Vector2.Zero;
        Second.Scale = Vector2.One;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        // Timerek
        if (_cooldownTimer > 0)
            _cooldownTimer -= dt;

        if (_recoveryTimer > 0)
            _recoveryTimer -= dt;

        // Input: felírja
        if (Input.IsActionJustPressed(LightInput))
            BufferInput('L');
        else if (Input.IsActionJustPressed(HeavyInput))
            BufferInput('H');

        // Buffer: ha lehet ütni, indítja
        if (_bufferTimer > 0)
        {
            _bufferTimer -= dt;
            if (CanAttack)
            {
                _bufferTimer = 0;
                OnInput(_bufferedInput);
            }
        }

        // Ütések sora
        UpdateQueue(dt);

        // Villanás
        if (_flashTimer > 0)
        {
            _flashTimer -= dt;
            QueueRedraw();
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
            UseNormal(First, input, direction);
            _comboStep += input;
            _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
        }
        else if (_comboStep.Length == 1)
        {
            // 2. ütés: a 2. slot fegyvere
            UseNormal(Second, input, direction);
            _comboStep += input;
            _cooldownTimer = input == 'L' ? LightStepTime : HeavyStepTime;
        }
        else
        {
            // 3. ütés: a kombózáró
            ComboEnding(direction);
            _comboStep = "";
            _cooldownTimer = EndingCooldown;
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
            Wait(EndingGap);
            PlayEnding(Second, secondInput, direction, false);
        }
        else
        {
            PlayEnding(Second, secondInput, direction, false);
            Wait(EndingGap);
            PlayEnding(First, firstInput, direction, true);
        }
    }

    private void PlayEnding(Weapon weapon, char input, Vector2 direction, bool emphasized)
    {
        if (input == 'L')
            weapon.EndingL(this, direction, emphasized);
        else
            weapon.EndingH(this, direction, emphasized);
    }

    private Vector2 MouseDirection()
    {
        return (GetGlobalMousePosition() - GlobalPosition).Normalized();
    }

    // Eszközök a fegyvereknek

    public void Hit(Area2D area, Vector2 direction, int damage,
                    float windup = 0.1f, float delay = 0f, float step = 0f,
                    float scale = 1f, float stretch = 1f,
                    float sweetSpotRadius = 0f, int sweetSpotDamage = 0)
    {
        _queue.Add(new HitInfo
        {
            Area = area,
            Direction = direction,
            Damage = damage,
            Windup = windup,
            Delay = delay,
            Step = step,
            Scale = scale,
            Stretch = stretch,
            SweetSpotRadius = sweetSpotRadius,
            SweetSpotDamage = sweetSpotDamage,
        });
    }

    public void Wait(float seconds)
    {
        _queue.Add(new HitInfo { Delay = seconds });
    }

    public void Lunge(Vector2 direction, float speed)
    {
        CharacterBody2D player = GetParent<CharacterBody2D>();
        player.Velocity = direction * speed;
    }

    // A sor lejátszása: várakozás → windup → találat → következő

    private void UpdateQueue(float dt)
    {
        // Ha nincs folyamatban semmi, jön a következő a sorból
        if (_current == null)
        {
            if (_queue.Count == 0)
                return;

            _current = _queue[0];
            _queue.RemoveAt(0);
            _delayTimer = _current.Delay;
            _started = false;
        }

        // 1. Várakozás
        if (_delayTimer > 0)
        {
            _delayTimer -= dt;
            return;
        }

        // Csak várakozás volt (Wait)
        if (_current.Area == null)
        {
            _current = null;
            return;
        }

        // 2. Windup indítása
        if (!_started)
        {
            _started = true;
            StartHit(_current);
            _windupTimer = _current.Windup;
        }

        // 3. Windup, a végén találat
        _windupTimer -= dt;
        QueueRedraw();

        if (_windupTimer <= 0)
        {
            Strike(_current);
            _current = null;
        }
    }

    private void StartHit(HitInfo hit)
    {
        // A fegyver az ütés irányába fordul, a hitbox nagyítódik, a játékos lép
        Node2D weapon = hit.Area.GetParent<Node2D>();
        weapon.Rotation = hit.Direction.Angle();
        hit.Area.Scale = new Vector2(hit.Scale * hit.Stretch, hit.Scale);
        Lunge(hit.Direction, hit.Step);
        _flashTimer = 0;
    }

    private void Strike(HitInfo hit)
    {
        foreach (Node2D body in hit.Area.GetOverlappingBodies())
        {
            if (body is not Enemys enemy)
                continue;

            Vector2 vector = enemy.GlobalPosition - GlobalPosition;

            // A belső körben (sweet spot) nagyobb a sebzés
            int damage = hit.Damage;
            if (hit.SweetSpotRadius > 0 && vector.Length() <= hit.SweetSpotRadius * hit.Scale)
                damage = hit.SweetSpotDamage;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(vector.Normalized() * Knockback);
        }

        _flashHit = hit;
        _flashTimer = FlashTime;

        // Kombó közben a következő ütésig áll, a kombózáró után csak a Recovery ideig
        _recoveryTimer = _comboStep.Length > 0 ? _cooldownTimer : Recovery;
    }

    // Rajzolás

    public override void _Draw()
    {
        if (_current != null && _started)
        {
            float progress = 1f - _windupTimer / _current.Windup;
            DrawArea(_current.Area, new Color(1, 0.15f, 0.15f, 0.6f * progress));

            // Sweet spot: sárga belső kör
            if (_current.SweetSpotRadius > 0)
            {
                float radius = _current.SweetSpotRadius * _current.Scale;
                DrawCircle(Vector2.Zero, radius, new Color(1, 0.9f, 0.2f, 0.35f * progress));
                DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 48, new Color(1, 0.9f, 0.2f), 2f);
            }
        }
        else if (_flashTimer > 0)
        {
            DrawArea(_flashHit.Area, new Color(1, 1, 1, 0.8f));
        }
    }

    // Kirajzolja egy hitbox alakját (kör, téglalap vagy sokszög) a helyén, forgatva és nagyítva
    private void DrawArea(Area2D area, Color color)
    {
        foreach (Node child in area.GetChildren())
        {
            if (child is CollisionShape2D shapeNode && shapeNode.Shape != null)
            {
                DrawSetTransformMatrix(GlobalTransform.AffineInverse() * shapeNode.GlobalTransform);

                if (shapeNode.Shape is CircleShape2D circle)
                    DrawCircle(Vector2.Zero, circle.Radius, color);
                else if (shapeNode.Shape is RectangleShape2D rect)
                    DrawRect(new Rect2(-rect.Size / 2, rect.Size), color);
            }
            else if (child is CollisionPolygon2D polygonNode && polygonNode.Polygon.Length >= 3)
            {
                DrawSetTransformMatrix(GlobalTransform.AffineInverse() * polygonNode.GlobalTransform);
                DrawColoredPolygon(polygonNode.Polygon, color);
            }
        }

        DrawSetTransformMatrix(Transform2D.Identity);
    }
}