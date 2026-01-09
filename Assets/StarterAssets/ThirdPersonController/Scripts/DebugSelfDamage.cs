using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Simple debug helper: press the '0' key to apply
/// self-inflicted damage to the attached Health.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public class DebugSelfDamage : MonoBehaviour
{
    [Header("Debug Damage Settings")]
    [Tooltip("Amount of damage to apply when pressing the '0' key.")]
    [Min(1)]
    [SerializeField] private int damageAmount = 25;

    private Health _health;

    private void Awake()
    {
        _health = GetComponent<Health>();
        if (_health == null)
        {
            Debug.LogWarning($"{nameof(DebugSelfDamage)} on {name} requires a Health component.");
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (_health == null) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.digit0Key.wasPressedThisFrame)
        {
            _health.TakeDamage(damageAmount);
        }
#endif
    }
}
