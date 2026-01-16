using UnityEngine;

/// <summary>
/// Weapon or shield that can be equipped in a hand slot.
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Husk/Items/Weapon")]
public class WeaponItem : Item
{
    [Header("Weapon")]
    [Tooltip("Prefab to spawn when this weapon is equipped.")]
    public GameObject weaponPrefab;

    [Tooltip("Default hand this weapon prefers. Can still be equipped in either hand by systems/UI if desired.")]
    public WeaponSlot defaultHand = WeaponSlot.RightHand;

    [Header("Blocking")]
    [Range(0f, 1f)]
    [Tooltip("Additional damage reduction while blocking with this weapon (0 = no extra block, 0.5 = block half of incoming damage, 1 = block all). This is added on top of the base block value.")]
    public float blockBonusPercent = 0f;
}
