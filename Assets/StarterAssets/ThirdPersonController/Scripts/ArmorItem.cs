using UnityEngine;

/// <summary>
/// Armor piece that can be equipped in a specific armor slot.
/// </summary>
[CreateAssetMenu(fileName = "NewArmor", menuName = "Husk/Items/Armor")]
public class ArmorItem : Item
{
    [Header("Armor")]
    [Tooltip("Which armor slot this piece occupies.")]
    public ArmorSlot slot;

    [Tooltip("Bonus health this armor grants when equipped (e.g. torso +50).")]
    public int maxHealthBonus = 0;
}
