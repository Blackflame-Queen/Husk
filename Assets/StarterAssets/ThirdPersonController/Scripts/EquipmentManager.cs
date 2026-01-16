using System;
using UnityEngine;

/// <summary>
/// Central authority for what armor and weapons the player has equipped.
/// Enforces rules:
/// - Weapons can only be equipped in left/right hand slots.
/// - A hand cannot hold a weapon if its arm is not equipped.
/// - Arms cannot be equipped without a torso.
/// - Unequipping the torso automatically unequips arms and weapons.
/// - Torso can grant a max-health bonus (e.g. +50 HP).
///
/// This component does not implement UI; menu scripts can call the
/// public TryEquip/Unequip methods and subscribe to the events.
/// </summary>
[DisallowMultipleComponent]
public class EquipmentManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Inventory inventory;
    [SerializeField] private Health health;
    [SerializeField] private WeaponEquipper leftHandEquipper;
    [SerializeField] private WeaponEquipper rightHandEquipper;
    [SerializeField] private ArmorVisualController armorVisuals;

    [Header("Starting Armor")]
    [Tooltip("Optional: legs armor the player starts with so new games begin as 'legs only'.")]
    [SerializeField] private ArmorItem startingLegs;

    // Cached base max health before armor bonuses.
    private int _baseMaxHealth = 50;

    public ArmorItem EquippedLegs { get; private set; }
    public ArmorItem EquippedTorso { get; private set; }
    public ArmorItem EquippedLeftArm { get; private set; }
    public ArmorItem EquippedRightArm { get; private set; }

    public WeaponItem EquippedLeftWeapon { get; private set; }
    public WeaponItem EquippedRightWeapon { get; private set; }

    public event Action OnEquipmentChanged;
    public event Action OnArmorChanged;
    public event Action OnWeaponsChanged;

    private void Reset()
    {
        if (inventory == null)
        {
            inventory = GetComponent<Inventory>();
        }

        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (armorVisuals == null)
        {
            armorVisuals = GetComponentInChildren<ArmorVisualController>();
        }

        // Try to auto-wire hand equippers based on their configured slot.
        var equippers = GetComponentsInChildren<WeaponEquipper>(true);
        foreach (var eq in equippers)
        {
            if (eq == null) continue;

            if (eq.handSlot == WeaponSlot.LeftHand && leftHandEquipper == null)
            {
                leftHandEquipper = eq;
            }
            else if (eq.handSlot == WeaponSlot.RightHand && rightHandEquipper == null)
            {
                rightHandEquipper = eq;
            }
        }
    }

    private void Awake()
    {
        if (inventory == null)
        {
            inventory = GetComponent<Inventory>();
        }

        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (armorVisuals == null)
        {
            armorVisuals = GetComponentInChildren<ArmorVisualController>();
        }

        if (health != null)
        {
            _baseMaxHealth = Mathf.Max(1, health.MaxHealth);
        }

        // New game: start with legs only if configured.
        if (startingLegs != null)
        {
            TryEquipArmor(startingLegs);
        }

        RefreshVisualsAndStats();
    }

    #region Public API

    public bool TryEquipArmor(ArmorItem armor)
    {
        if (armor == null) return false;

        bool changed = false;

        switch (armor.slot)
        {
            case ArmorSlot.Legs:
                if (EquippedLegs != armor)
                {
                    EquippedLegs = armor;
                    changed = true;
                }
                break;

            case ArmorSlot.Torso:
                if (EquippedTorso != armor)
                {
                    EquippedTorso = armor;
                    changed = true;
                }
                break;

            case ArmorSlot.LeftArm:
                if (!CanEquipArm()) return false;
                if (EquippedLeftArm != armor)
                {
                    EquippedLeftArm = armor;
                    changed = true;
                }
                break;

            case ArmorSlot.RightArm:
                if (!CanEquipArm()) return false;
                if (EquippedRightArm != armor)
                {
                    EquippedRightArm = armor;
                    changed = true;
                }
                break;
        }

        if (!changed) return false;

        RefreshVisualsAndStats();
        RaiseArmorChanged();
        return true;
    }

    public bool TryUnequipArmor(ArmorSlot slot)
    {
        bool changed = false;

        switch (slot)
        {
            case ArmorSlot.Legs:
                if (EquippedLegs != null)
                {
                    EquippedLegs = null;
                    changed = true;
                }
                break;

            case ArmorSlot.Torso:
                if (EquippedTorso != null)
                {
                    EquippedTorso = null;
                    changed = true;
                }

                // Losing the torso forces arms + weapons off.
                if (EquippedLeftArm != null)
                {
                    EquippedLeftArm = null;
                    changed = true;
                }

                if (EquippedRightArm != null)
                {
                    EquippedRightArm = null;
                    changed = true;
                }

                if (EquippedLeftWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.LeftHand);
                    changed = true;
                }

                if (EquippedRightWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.RightHand);
                    changed = true;
                }
                break;

            case ArmorSlot.LeftArm:
                if (EquippedLeftArm != null)
                {
                    EquippedLeftArm = null;
                    changed = true;
                }

                if (EquippedLeftWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.LeftHand);
                    changed = true;
                }
                break;

            case ArmorSlot.RightArm:
                if (EquippedRightArm != null)
                {
                    EquippedRightArm = null;
                    changed = true;
                }

                if (EquippedRightWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.RightHand);
                    changed = true;
                }
                break;
        }

        if (!changed) return false;

        RefreshVisualsAndStats();
        RaiseArmorChanged();
        return true;
    }

    public bool TryEquipWeapon(WeaponItem weapon, WeaponSlot slot)
    {
        if (weapon == null) return false;
        if (weapon.weaponPrefab == null)
        {
            Debug.LogWarning($"{nameof(EquipmentManager)} on {name}: Weapon '{weapon.displayName}' has no prefab assigned.", this);
            return false;
        }

        if (!CanEquipWeaponInSlot(slot))
        {
            return false;
        }

        bool changed = false;

        switch (slot)
        {
            case WeaponSlot.LeftHand:
                if (EquippedLeftWeapon != weapon)
                {
                    EquippedLeftWeapon = weapon;
                    if (leftHandEquipper != null)
                    {
                        leftHandEquipper.EquipWeapon(weapon.weaponPrefab);
                    }
                    changed = true;
                }
                break;

            case WeaponSlot.RightHand:
                if (EquippedRightWeapon != weapon)
                {
                    EquippedRightWeapon = weapon;
                    if (rightHandEquipper != null)
                    {
                        rightHandEquipper.EquipWeapon(weapon.weaponPrefab);
                    }
                    changed = true;
                }
                break;
        }

        if (!changed) return false;

        RaiseWeaponsChanged();
        RaiseEquipmentChanged();
        return true;
    }

    public bool TryUnequipWeapon(WeaponSlot slot)
    {
        bool changed = false;

        switch (slot)
        {
            case WeaponSlot.LeftHand:
                if (EquippedLeftWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.LeftHand);
                    changed = true;
                }
                break;

            case WeaponSlot.RightHand:
                if (EquippedRightWeapon != null)
                {
                    InternalUnequipWeapon(WeaponSlot.RightHand);
                    changed = true;
                }
                break;
        }

        if (!changed) return false;

        RaiseWeaponsChanged();
        RaiseEquipmentChanged();
        return true;
    }

    #endregion

    #region Internal helpers

    private bool CanEquipArm()
    {
        // Arms require a torso.
        return EquippedTorso != null;
    }

    private bool CanEquipWeaponInSlot(WeaponSlot slot)
    {
        // Weapons require a torso and the matching arm.
        if (EquippedTorso == null) return false;

        switch (slot)
        {
            case WeaponSlot.LeftHand:
                return EquippedLeftArm != null;
            case WeaponSlot.RightHand:
                return EquippedRightArm != null;
            default:
                return false;
        }
    }

    private void InternalUnequipWeapon(WeaponSlot slot)
    {
        switch (slot)
        {
            case WeaponSlot.LeftHand:
                if (leftHandEquipper != null)
                {
                    leftHandEquipper.UnequipWeapon();
                }

                EquippedLeftWeapon = null;
                break;

            case WeaponSlot.RightHand:
                if (rightHandEquipper != null)
                {
                    rightHandEquipper.UnequipWeapon();
                }

                EquippedRightWeapon = null;
                break;
        }
    }

    private void RefreshVisualsAndStats()
    {
        // Update armor visuals if present.
        if (armorVisuals != null)
        {
            armorVisuals.RefreshFromEquipment();
        }

        // Recalculate health based on armor bonuses (e.g. torso +50 HP).
        if (health != null)
        {
            int bonus = 0;

            if (EquippedTorso != null)
            {
                bonus += Mathf.Max(0, EquippedTorso.maxHealthBonus);
            }

            if (EquippedLegs != null)
            {
                bonus += Mathf.Max(0, EquippedLegs.maxHealthBonus);
            }

            if (EquippedLeftArm != null)
            {
                bonus += Mathf.Max(0, EquippedLeftArm.maxHealthBonus);
            }

            if (EquippedRightArm != null)
            {
                bonus += Mathf.Max(0, EquippedRightArm.maxHealthBonus);
            }

            int newMax = Mathf.Max(1, _baseMaxHealth + bonus);

            // Keep the same health fraction when max health changes.
            health.SetMaxHealth(newMax, keepCurrentFraction: true);
        }
    }

    private void RaiseArmorChanged()
    {
        OnArmorChanged?.Invoke();
        RaiseEquipmentChanged();
    }

    private void RaiseWeaponsChanged()
    {
        OnWeaponsChanged?.Invoke();
    }

    private void RaiseEquipmentChanged()
    {
        OnEquipmentChanged?.Invoke();
    }

    #endregion
}
