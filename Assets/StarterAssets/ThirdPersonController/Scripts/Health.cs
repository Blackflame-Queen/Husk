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
    /// Apply damage to this object.
    /// Ignores non-positive damage and further hits after death.
    /// </summary>
    /// <param name="amount">Damage amount (must be &gt; 0).</param>
    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (amount <= 0) return;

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
