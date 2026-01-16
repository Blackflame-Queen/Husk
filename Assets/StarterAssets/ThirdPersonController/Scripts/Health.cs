using UnityEngine;

/// <summary>
/// Simple, reusable health component for player and enemies.
///
/// - Tracks MaxHealth / CurrentHealth.
/// - Logs damage and death to the console for now.
/// - Optional Animator hooks for future Hurt/Death animations.
///
/// This is intentionally minimal but robust enough to reuse
/// for your player and later enemies.
/// </summary>
[DisallowMultipleComponent]
public class Health : MonoBehaviour
{
    [Header("Health Settings")]
    [Min(1)] public int MaxHealth = 50;
    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    // Optional: external systems (like EquipmentManager) can treat this as the
    // unmodified baseline max health that armor bonuses are added on top of.
    // If left at 0, Awake() will initialize it from MaxHealth.
    [Tooltip("Baseline max health before any runtime bonuses (e.g. armor). If 0, initialized from MaxHealth on Awake.")]
    public int BaseMaxHealth = 0;

    [Header("Death Behaviour")]
    [Tooltip("If true, this GameObject is destroyed when health reaches zero.")]
    public bool DestroyOnDeath = false;

    [Tooltip("Delay (seconds) before destroying after death, if DestroyOnDeath is true.")]
    public float DestroyDelay = 2f;

    [Header("Optional Animator Integration")]
    [Tooltip("Animator to drive optional Hurt/Death animations. Leave null if unused.")]
    [SerializeField] private Animator animator;

    [Tooltip("Trigger name for a hurt animation (optional). Leave empty to skip.")]
    [SerializeField] private string hurtTriggerName = "Hurt";

    [Tooltip("Trigger name for a death animation (optional). Leave empty to skip.")]
    [SerializeField] private string deathTriggerName = "Death";

    [Header("Optional Ragdoll Integration")]
    [Tooltip("If assigned, this will be used for ragdoll death instead of a Death animation.")]
    [SerializeField] private RagdollOnDeath ragdollOnDeath;

    [Header("Optional Fade / Despawn Integration")]
    [Tooltip("If assigned and DestroyOnDeath is true, this will fade out and destroy the object instead of using Destroy(gameObject, DestroyDelay) directly.")]
    [SerializeField] private DeathFadeOut deathFadeOut;

    private int _hurtTriggerHash;
    private int _deathTriggerHash;

    private void Reset()
    {
        // Try to auto-fill the animator when the component is added.
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (ragdollOnDeath == null)
        {
            ragdollOnDeath = GetComponent<RagdollOnDeath>();
        }

        if (deathFadeOut == null)
        {
            deathFadeOut = GetComponent<DeathFadeOut>();
        }
    }

    private void Awake()
    {
        // Initialize baseline max health first so external systems can adjust
        // MaxHealth later while still knowing the starting value.
        if (BaseMaxHealth <= 0)
        {
            BaseMaxHealth = Mathf.Max(1, MaxHealth);
        }

        MaxHealth = Mathf.Max(1, MaxHealth);
        CurrentHealth = Mathf.Max(1, MaxHealth);
        IsDead = false;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (ragdollOnDeath == null)
        {
            ragdollOnDeath = GetComponent<RagdollOnDeath>();
        }

        if (deathFadeOut == null)
        {
            deathFadeOut = GetComponent<DeathFadeOut>();
        }

        if (!string.IsNullOrEmpty(hurtTriggerName))
        {
            _hurtTriggerHash = Animator.StringToHash(hurtTriggerName);
        }
        if (!string.IsNullOrEmpty(deathTriggerName))
        {
            _deathTriggerHash = Animator.StringToHash(deathTriggerName);
        }
    }

    /// <summary>
    /// Adjusts MaxHealth, optionally preserving the current health fraction.
    /// Used by equipment/armor systems when applying or removing bonuses.
    /// </summary>
    /// <param name="newMax">New maximum health value (will be clamped to at least 1).</param>
    /// <param name="keepCurrentFraction">
    /// If true, CurrentHealth is scaled to keep approximately the same fraction
    /// of the new MaxHealth. If false, CurrentHealth is simply clamped to newMax.
    /// </param>
    public void SetMaxHealth(int newMax, bool keepCurrentFraction)
    {
        newMax = Mathf.Max(1, newMax);

        if (keepCurrentFraction && MaxHealth > 0)
        {
            float fraction = (float)CurrentHealth / MaxHealth;
            MaxHealth = newMax;
            CurrentHealth = Mathf.Clamp(Mathf.RoundToInt(MaxHealth * fraction), 1, MaxHealth);
        }
        else
        {
            MaxHealth = newMax;
            CurrentHealth = Mathf.Clamp(CurrentHealth, 1, MaxHealth);
        }
    }

    /// <summary>
    /// Apply damage to this object.
    /// Ignores non-positive damage and further hits after death.
    /// </summary>
    /// <param name="amount">Damage amount (must be &gt; 0).</param>
    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (amount <= 0) return;

        // Allow an optional blocking/mitigation component on the same GameObject
        // to adjust incoming damage before it is applied.
        var block = GetComponent<PlayerBlock>();
        if (block != null)
        {
            amount = block.ModifyIncomingDamage(amount);
            if (amount <= 0)
            {
                return;
            }
        }

        int previous = CurrentHealth;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);

        Debug.Log($"{gameObject.name} took {amount} damage ({CurrentHealth}/{MaxHealth})");

        // Optional hurt animation, only if we actually lost health
        if (CurrentHealth < previous && animator != null && _hurtTriggerHash != 0)
        {
            animator.SetTrigger(_hurtTriggerHash);
        }

        if (CurrentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Restore health up to MaxHealth. Does nothing if already dead.
    /// </summary>
    public void Heal(int amount)
    {
        if (IsDead) return;
        if (amount <= 0) return;

        int previous = CurrentHealth;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        Debug.Log($"{gameObject.name} healed {CurrentHealth - previous} ({CurrentHealth}/{MaxHealth})");
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        Debug.Log($"{gameObject.name} died.");

        // Prefer ragdoll death if a RagdollOnDeath is assigned.
        if (ragdollOnDeath != null)
        {
            ragdollOnDeath.EnableRagdoll();
        }
        // Otherwise fall back to an optional death animation.
        else if (animator != null && _deathTriggerHash != 0)
        {
            animator.SetTrigger(_deathTriggerHash);
        }

        if (DestroyOnDeath)
        {
			// If we have a fade-out helper, use that instead of a
			// simple timed Destroy so the corpse can visually fade.
			if (deathFadeOut != null)
			{
				deathFadeOut.FadeAndDestroy(DestroyDelay);
			}
			else
			{
				Destroy(gameObject, DestroyDelay);
			}
        }
    }
}
