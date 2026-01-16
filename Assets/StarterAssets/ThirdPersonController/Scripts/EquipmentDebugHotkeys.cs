using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Simple debug helper for testing equips without UI.
/// - T: toggle torso armor equip/unequip.
/// - Y: toggle left arm armor equip/unequip.
/// - U: toggle right arm armor equip/unequip.
/// - I: toggle left-hand weapon equip/unequip.
/// - O: toggle right-hand weapon equip/unequip.
/// Attach this to the player and assign the armor and weapon assets.
/// </summary>
public class EquipmentDebugHotkeys : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EquipmentManager equipmentManager;

    [Header("Armor Assets")]
    [SerializeField] private ArmorItem torsoArmor;
    [SerializeField] private ArmorItem leftArmArmor;
    [SerializeField] private ArmorItem rightArmArmor;

    [Header("Weapon Assets (Debug)")]
    [SerializeField] private WeaponItem leftHandWeapon;
    [SerializeField] private WeaponItem rightHandWeapon;

    private void Reset()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponent<EquipmentManager>();
        }
    }

    private void Awake()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponent<EquipmentManager>();
        }
    }

    private void Update()
    {
        if (equipmentManager == null) return;

#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool tDown = keyboard.tKey.wasPressedThisFrame;
        bool yDown = keyboard.yKey.wasPressedThisFrame;
        bool uDown = keyboard.uKey.wasPressedThisFrame;
        bool iDown = keyboard.iKey.wasPressedThisFrame;
        bool oDown = keyboard.oKey.wasPressedThisFrame;
#else
        bool tDown = Input.GetKeyDown(KeyCode.T);
        bool yDown = Input.GetKeyDown(KeyCode.Y);
        bool uDown = Input.GetKeyDown(KeyCode.U);
        bool iDown = Input.GetKeyDown(KeyCode.I);
        bool oDown = Input.GetKeyDown(KeyCode.O);
#endif

        // T: toggle torso
        if (tDown)
        {
            if (equipmentManager.EquippedTorso != null)
            {
                equipmentManager.TryUnequipArmor(ArmorSlot.Torso);
            }
            else if (torsoArmor != null)
            {
                bool ok = equipmentManager.TryEquipArmor(torsoArmor);
                if (!ok)
                {
                    Debug.Log("Failed to equip torso armor (check rules).", this);
                }
            }
        }

        // Y: toggle left arm
        if (yDown)
        {
            if (equipmentManager.EquippedLeftArm != null)
            {
                equipmentManager.TryUnequipArmor(ArmorSlot.LeftArm);
            }
            else if (leftArmArmor != null)
            {
                bool ok = equipmentManager.TryEquipArmor(leftArmArmor);
                if (!ok)
                {
                    Debug.Log("Failed to equip left arm armor (requires torso).", this);
                }
            }
        }

        // U: toggle right arm
        if (uDown)
        {
            if (equipmentManager.EquippedRightArm != null)
            {
                equipmentManager.TryUnequipArmor(ArmorSlot.RightArm);
            }
            else if (rightArmArmor != null)
            {
                bool ok = equipmentManager.TryEquipArmor(rightArmArmor);
                if (!ok)
                {
                    Debug.Log("Failed to equip right arm armor (requires torso).", this);
                }
            }
        }

        // I: toggle left-hand weapon
        if (iDown)
        {
            if (equipmentManager.EquippedLeftWeapon != null)
            {
                equipmentManager.TryUnequipWeapon(WeaponSlot.LeftHand);
            }
            else if (leftHandWeapon != null)
            {
                bool ok = equipmentManager.TryEquipWeapon(leftHandWeapon, WeaponSlot.LeftHand);
                if (!ok)
                {
                    Debug.Log("Failed to equip left-hand weapon (requires torso + left arm).", this);
                }
            }
        }

        // O: toggle right-hand weapon
        if (oDown)
        {
            if (equipmentManager.EquippedRightWeapon != null)
            {
                equipmentManager.TryUnequipWeapon(WeaponSlot.RightHand);
            }
            else if (rightHandWeapon != null)
            {
                bool ok = equipmentManager.TryEquipWeapon(rightHandWeapon, WeaponSlot.RightHand);
                if (!ok)
                {
                    Debug.Log("Failed to equip right-hand weapon (requires torso + right arm).", this);
                }
            }
        }
    }
}
