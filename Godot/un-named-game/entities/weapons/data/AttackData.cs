using Godot;

[GlobalClass]
public partial class AttackData : Resource
{
    // Info
    [Export] public string AttackName = "";

    // Damage
    [ExportGroup("Damage")]
    [Export] public int Damage = 1;
    [Export] public float Knockback = 300f;

    // Behavior
    [ExportGroup("Behavior")]
    [Export] public AttackBehavior Behavior = new MeleeBehavior();

    // Timing
    [ExportGroup("Timing")]
    [Export] public float Windup = 0.08f;
    [Export] public float Active = 0.10f;
    [Export] public float Recovery = 0.20f;
    [Export] public float ComboWindow = 0.35f;

    // Cancel
    [ExportGroup("Cancel")]
    [Export] public bool CanBlinkCancel = false;

    // Feeling
    [ExportGroup("Feeling")]
    [Export] public float LungeDistance = 15f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float MoveSpeedMultiplier = 0.3f;
    [Export] public float HitStop = 0.04f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float ScreenShake = 0.2f;
    [Export] public float CameraKick = 4f;
}