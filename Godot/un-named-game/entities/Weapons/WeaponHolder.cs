using Godot;
using System.Collections.Generic;

public partial class WeaponHolder : Node3D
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

    [Export] public float Knockback = 5f;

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
        public Area3D Area;             // a hitbox; null = csak várakozás
        public Vector3 Direction;
        public int Damage;
        public float Delay;             // ennyit vár az előző ütés után
        public float Windup;            // ennyi ideig pirosodik a találat előtt
        public float Step;              // előrelépés sebessége (0 = megáll)
        public float Scale = 1f;        // a hitbox nagyítása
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

    // Az egér iránya, ha épp nem lehet kiszámolni
    private Vector3 _lastDirection = Vector3.Right;

    // Rajzolás: a talajon látszó előrejelzés
    private MeshInstance3D _shownTelegraph;
    private MeshInstance3D _sweetSpot;
    private StandardMaterial3D _sweetSpotMaterial;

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
        First.Position = Vector3.Zero;
        First.Scale = Vector3.One;
        Second.Position = Vector3.Zero;
        Second.Scale = Vector3.One;

        CreateSweetSpot();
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
            if (_flashTimer <= 0)
                HideTelegraph();
        }
    }

    private void BufferInput(char input)
    {
        _bufferedInput = input;
        _bufferTimer = InputBuffer;
    }

    private void OnInput(char input)
    {
        Vector3 direction = MouseDirection();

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

    private void UseNormal(Weapon weapon, char input, Vector3 direction)
    {
        if (input == 'L')
            weapon.Light(this, direction);
        else
            weapon.Heavy(this, direction);
    }

    private void ComboEnding(Vector3 direction)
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

    private void PlayEnding(Weapon weapon, char input, Vector3 direction, bool emphasized)
    {
        if (input == 'L')
            weapon.EndingL(this, direction, emphasized);
        else
            weapon.EndingH(this, direction, emphasized);
    }

    // Az egér: egy sugár a kamerából a talaj síkjára

    // Az a pont a talajon (a játékos magasságában), ahová az egér mutat
    public Vector3 MouseGroundPoint()
    {
        Camera3D camera = GetViewport().GetCamera3D();
        if (camera == null)
            return GlobalPosition + _lastDirection;

        Vector2 mouse = GetViewport().GetMousePosition();
        Vector3 from = camera.ProjectRayOrigin(mouse);
        Vector3 rayDirection = camera.ProjectRayNormal(mouse);

        Plane ground = new Plane(Vector3.Up, GlobalPosition.Y);
        Vector3? point = ground.IntersectsRay(from, rayDirection);

        return point ?? GlobalPosition + _lastDirection;
    }

    // Az egér iránya a játékostól, a talaj síkjában, 1 hosszú
    private Vector3 MouseDirection()
    {
        Vector3 toMouse = MouseGroundPoint() - GlobalPosition;
        toMouse.Y = 0;

        if (toMouse.LengthSquared() > 0.0001f)
            _lastDirection = toMouse.Normalized();

        return _lastDirection;
    }

    // Eszközök a fegyvereknek

    public void Hit(Area3D area, Vector3 direction, int damage,
                    float windup = 0.1f, float delay = 0f, float step = 0f, float scale = 1f,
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
            SweetSpotRadius = sweetSpotRadius,
            SweetSpotDamage = sweetSpotDamage,
        });
    }

    public void Wait(float seconds)
    {
        _queue.Add(new HitInfo { Delay = seconds });
    }

    public void Lunge(Vector3 direction, float speed)
    {
        // Csak vízszintesen löki, a zuhanást (Y) nem bántja
        CharacterBody3D player = GetParent<CharacterBody3D>();
        player.Velocity = new Vector3(direction.X * speed, player.Velocity.Y, direction.Z * speed);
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

        // 3. Windup: pirosodik, a végén találat
        _windupTimer -= dt;
        ShowWindup(_current);

        if (_windupTimer <= 0)
        {
            Strike(_current);
            _current = null;
        }
    }

    private void StartHit(HitInfo hit)
    {
        // A fegyver a talaj síkjában az ütés irányába fordul (a +X néz az irányba)
        Node3D weapon = hit.Area.GetParent<Node3D>();
        weapon.Rotation = new Vector3(0, Mathf.Atan2(-hit.Direction.Z, hit.Direction.X), 0);

        hit.Area.Scale = Vector3.One * hit.Scale;
        Lunge(hit.Direction, hit.Step);
        _flashTimer = 0;
    }

    private void Strike(HitInfo hit)
    {
        foreach (Node3D body in hit.Area.GetOverlappingBodies())
        {
            if (body is not Enemys enemy)
                continue;

            // A távolság a talaj síkjában (a magasság nem számít)
            Vector3 vector = enemy.GlobalPosition - GlobalPosition;
            vector.Y = 0;

            // A belső körben (sweet spot) nagyobb a sebzés
            int damage = hit.Damage;
            if (hit.SweetSpotRadius > 0 && vector.Length() <= hit.SweetSpotRadius * hit.Scale)
                damage = hit.SweetSpotDamage;

            enemy.TakeDamage(damage);
            enemy.ApplyKnockback(vector.Normalized() * Knockback);
        }

        // Villanás
        ShowTelegraph(hit.Area, new Color(1, 1, 1, 0.8f));
        _sweetSpot.Visible = false;
        _flashTimer = FlashTime;

        // Kombó közben a következő ütésig áll, a kombózáró után csak a Recovery ideig
        _recoveryTimer = _comboStep.Length > 0 ? _cooldownTimer : Recovery;
    }

    // Rajzolás: minden hitbox alatt van egy „Telegraph” lap (a Weapon készíti), ezt színezzük

    private void ShowWindup(HitInfo hit)
    {
        float progress = 1f - _windupTimer / hit.Windup;
        ShowTelegraph(hit.Area, new Color(1, 0.15f, 0.15f, 0.6f * progress));

        // Sweet spot: sárga belső kör a játékos körül
        if (hit.SweetSpotRadius > 0)
        {
            float radius = hit.SweetSpotRadius * hit.Scale;
            _sweetSpot.Visible = true;
            _sweetSpot.Scale = new Vector3(radius, 1, radius);
            _sweetSpotMaterial.AlbedoColor = new Color(1, 0.9f, 0.2f, 0.45f * progress);
        }
        else
        {
            _sweetSpot.Visible = false;
        }
    }

    private void ShowTelegraph(Area3D area, Color color)
    {
        MeshInstance3D telegraph = area.GetNodeOrNull<MeshInstance3D>("Telegraph");

        // Az előzőleg mutatott lap eltűnik, ha másik hitbox jön
        if (_shownTelegraph != null && _shownTelegraph != telegraph)
            _shownTelegraph.Visible = false;

        _shownTelegraph = telegraph;
        if (telegraph == null)
            return;

        telegraph.Visible = true;
        ((StandardMaterial3D)telegraph.MaterialOverride).AlbedoColor = color;
    }

    private void HideTelegraph()
    {
        if (_shownTelegraph != null)
            _shownTelegraph.Visible = false;

        _shownTelegraph = null;
        _sweetSpot.Visible = false;
    }

    // Egy 1 sugarú, lapos sárga kör; a méretét a Scale adja
    private void CreateSweetSpot()
    {
        _sweetSpotMaterial = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };

        _sweetSpot = new MeshInstance3D
        {
            Name = "SweetSpot",
            Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 0.01f },
            Position = new Vector3(0, 0.07f, 0),
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = _sweetSpotMaterial,
        };

        AddChild(_sweetSpot);
    }
}
