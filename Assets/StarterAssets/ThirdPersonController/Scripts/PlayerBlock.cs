using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
/// <summary>
/// Handles blocking for the player.
/// - Only allows blocking if torso and left arm armor are equipped.
/// - Uses right mouse button as the block input.
/// - While blocking, reduces incoming damage via Health.TakeDamage.
/// - Left-hand weapons can contribute extra block via WeaponItem.blockBonusPercent.
/// </summary>
[DisallowMultipleComponent]
public class PlayerBlock : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EquipmentManager equipmentManager;
    [SerializeField] private Animator animator;

    [Header("Blocking Settings")]
    [Tooltip("Base fraction of damage reduced while blocking, even with no weapon equipped (0 = no block, 0.5 = half damage).")]
    [Range(0f, 1f)] public float baseBlockPercent = 0.3f;

    [Tooltip("Name of the Animator bool that is true while blocking (e.g. 'IsBlocking'). Leave empty to skip animator updates.")]
    [SerializeField] private string blockingBoolName = "IsBlocking";

    private int _blockingBoolHash;

    public bool IsBlocking { get; private set; }

    private void Reset()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponent<EquipmentManager>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Awake()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponent<EquipmentManager>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (!string.IsNullOrEmpty(blockingBoolName))
        {
            _blockingBoolHash = Animator.StringToHash(blockingBoolName);
        }
    }

    private void Update()
    {
        // Simple: use right mouse button for block.
    #if ENABLE_INPUT_SYSTEM
        bool blockInput = Mouse.current != null && Mouse.current.rightButton.isPressed;
    #else
        bool blockInput = Input.GetMouseButton(1);
    #endif

        bool canBlock = CanBlock();
        bool shouldBlock = blockInput && canBlock;

        if (shouldBlock != IsBlocking)
        {
            IsBlocking = shouldBlock;
            UpdateAnimator();
        }
    }

    private bool CanBlock()
    {
        if (equipmentManager == null)
        {
            return false;
        }

        // Require torso + left arm armor equipped to be able to block at all.
        if (equipmentManager.EquippedTorso == null)
        {
            return false;
        }

        if (equipmentManager.EquippedLeftArm == null)
        {
            return false;
        }

        return true;
    }

    private void UpdateAnimator()
    {
        if (animator != null && _blockingBoolHash != 0)
        {
            animator.SetBool(_blockingBoolHash, IsBlocking);
        }
    }

    /// <summary>
    /// Called by Health.TakeDamage before applying damage.
    /// Returns a possibly reduced damage amount based on current block state.
    /// </summary>
    public int ModifyIncomingDamage(int damage)
    {
        if (damage <= 0) return damage;
        if (!IsBlocking) return damage;
        if (equipmentManager == null) return damage;

        // Base block percentage.
        float totalBlockPercent = Mathf.Clamp01(baseBlockPercent);

        // If a left-hand weapon is equipped, add its bonus.
        if (equipmentManager.EquippedLeftWeapon != null)
        {
            totalBlockPercent += Mathf.Max(0f, equipmentManager.EquippedLeftWeapon.blockBonusPercent);
        }

        totalBlockPercent = Mathf.Clamp01(totalBlockPercent);

        float multiplier = 1f - totalBlockPercent;
        int reduced = Mathf.RoundToInt(damage * multiplier);
        return Mathf.Max(0, reduced);
    }
}
