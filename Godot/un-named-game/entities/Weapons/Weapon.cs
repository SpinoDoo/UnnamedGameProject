using Godot;

// Minden fegyver ebből származik. Ez sima C# osztály: nem Node, nem kell node-ra tenni.
public abstract class Weapon
{
    // A fegyver neve (pl. a különleges párokhoz)
    public abstract string Name { get; }

    // A kombózárónál ez dönti el a sorrendet: a kisebb szám jön előbb
    public abstract int EndingOrder { get; }

    // Sima támadások (a kombó 1. és 2. ütése)
    public abstract void Light(WeaponHolder holder, Vector2 direction);
    public abstract void Heavy(WeaponHolder holder, Vector2 direction);

    // Kombózárók (a 3. ütés egyik fele). Az emphasized = ez a fegyver van az 1. slotban.
    public abstract void EndingL(WeaponHolder holder, Vector2 direction, bool emphasized);
    public abstract void EndingH(WeaponHolder holder, Vector2 direction, bool emphasized);
}