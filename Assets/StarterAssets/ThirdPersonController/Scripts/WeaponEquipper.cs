using UnityEngine;

/// <summary>
/// Handles equipping/unequipping a single weapon prefab to the player's hand
/// and driving an Animator bool (e.g. HasWeapon) so the Animator can switch
/// between unarmed and weapon attack animations.
/// </summary>
[DisallowMultipleComponent]
public class WeaponEquipper : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Animator that controls this character.")]
    [SerializeField] private Animator animator;

    [Tooltip("Socket transform under the right hand bone where weapons are attached.")]
    [SerializeField] private Transform rightHandSocket;

    [Header("Animator Parameters")]
    [Tooltip("Bool parameter that is true while a weapon is equipped (e.g. HasWeapon).")]
    [SerializeField] private string weaponEquippedBoolName = "HasWeapon";

    [Header("Starting Weapon (Optional)")]
    [Tooltip("If assigned, this weapon is automatically equipped on Awake.")]
    [SerializeField] private GameObject startingWeaponPrefab;

	[Header("Hitbox Owner (Optional)")]
	[Tooltip("If set, any Hitbox components found under the equipped weapon will have their ownerRoot set to this transform (usually the player root). If left null, this.transform.root is used.")]
	[SerializeField] private Transform hitboxOwnerRoot;

    private GameObject _currentWeaponInstance;
    private int _weaponEquippedBoolHash;

    private void Reset()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        // Default owner root to this character's root transform so
        // weapon Hitboxes don't damage the player.
        if (hitboxOwnerRoot == null)
        {
            hitboxOwnerRoot = transform.root;
        }
    }

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        _weaponEquippedBoolHash = Animator.StringToHash(weaponEquippedBoolName);

        if (startingWeaponPrefab != null && rightHandSocket != null)
        {
            EquipWeapon(startingWeaponPrefab);
        }
        else
        {
            SetWeaponEquipped(false);
        }
    }

    /// <summary>
    /// Equip the given weapon prefab at the right-hand socket, replacing any current weapon.
    /// </summary>
    public void EquipWeapon(GameObject weaponPrefab)
    {
        if (weaponPrefab == null)
        {
            Debug.LogWarning($"{nameof(WeaponEquipper)} on {name}: EquipWeapon called with null prefab.", this);
            return;
        }

        if (rightHandSocket == null)
        {
            Debug.LogWarning($"{nameof(WeaponEquipper)} on {name}: Right hand socket is not assigned.", this);
            return;
        }

        // Remove any existing weapon instance.
        if (_currentWeaponInstance != null)
        {
            Destroy(_currentWeaponInstance);
            _currentWeaponInstance = null;
        }

        _currentWeaponInstance = Instantiate(weaponPrefab, rightHandSocket);
        _currentWeaponInstance.transform.localPosition = Vector3.zero;
        _currentWeaponInstance.transform.localRotation = Quaternion.identity;

        // If the weapon prefab has any Hitbox components, assign
        // their ownerRoot so they know who NOT to hit.
        var hitboxes = _currentWeaponInstance.GetComponentsInChildren<Hitbox>(true);
        foreach (var hb in hitboxes)
        {
            if (hb == null) continue;
            hb.ownerRoot = hitboxOwnerRoot;
        }

        SetWeaponEquipped(true);
    }

    /// <summary>
    /// Unequip and destroy the current weapon instance, if any.
    /// </summary>
    public void UnequipWeapon()
    {
        if (_currentWeaponInstance != null)
        {
            Destroy(_currentWeaponInstance);
            _currentWeaponInstance = null;
        }

        SetWeaponEquipped(false);
    }

    private void SetWeaponEquipped(bool equipped)
    {
        if (animator != null && _weaponEquippedBoolHash != 0)
        {
            animator.SetBool(_weaponEquippedBoolHash, equipped);
        }
    }
}
