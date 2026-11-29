using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class WeaponData : Resource
{
    // Info
    [ExportGroup("Info")]
    [Export] public string WeaponName = "";
    [Export] public Texture2D Icon;
    [Export] public PackedScene VisualScene;

    // Combos
    [ExportGroup("Combos")]
    [Export] public Godot.Collections.Dictionary<string, AttackData> Combos = new();

    private Dictionary<string, AttackData> _comboLookup;

    // Lookup
    public AttackData GetAttack(string sequence)
    {
        _comboLookup ??= BuildLookup();
        return _comboLookup.TryGetValue(sequence, out AttackData attack) ? attack : null;
    }

    private Dictionary<string, AttackData> BuildLookup()
    {
        var lookup = new Dictionary<string, AttackData>(Combos.Count);
        foreach (KeyValuePair<string, AttackData> pair in Combos)
        {
            if (pair.Value != null)
                lookup[pair.Key.Trim().ToUpperInvariant()] = pair.Value;
        }
        return lookup;
    }

    // Hooks
    public virtual void OnAttackStart(Mc owner, AttackData attack) { }
    public virtual void OnHit(Mc owner, Enemys target, AttackData attack) { }
    public virtual void OnAttackEnd(Mc owner, AttackData attack) { }
}