using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger-based hitbox for melee attacks.
/// Attach this to small trigger colliders on the player's fists/feet.
/// Damage is applied to any object with a Health component on a hittable layer
/// while the hitbox is active.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class Hitbox : MonoBehaviour
{
    [Header("Damage")]
    [Min(1)]
    public int damage = 10;

    [Tooltip("Layers that can be damaged by this hitbox (e.g. Enemy).")]
    public LayerMask hittableLayers;

    [Tooltip("Root transform that owns this hitbox (usually the player root). Used to avoid hitting self.")]
    public Transform ownerRoot;

    [Header("Debug")]
    [Tooltip("If true, logs when this hitbox deals damage.")]
    public bool logHits = false;

    private Collider _collider;

    // True only during the active frames of an attack.
    private bool _active;

    // Track what we've already hit during the current activation so we don't
    // apply damage multiple times in one swing.
    private readonly HashSet<Health> _alreadyHit = new HashSet<Health>();

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        _collider.isTrigger = true;
    }

    /// <summary>
    /// Called (usually from an Animation Event via MeleeHitboxController)
    /// to start dealing damage when this hitbox overlaps enemies.
    /// </summary>
    public void Activate()
    {
        // Start a new active window. We intentionally do NOT clear
        // _alreadyHit here so that multiple Activate calls without an
        // intervening Deactivate won't allow extra hits on the same
        // target during what feels like a single swing.
        _active = true;
    }

    /// <summary>
    /// Stop dealing damage; overlaps no longer apply hits.
    /// </summary>
    public void Deactivate()
    {
        // End the active window and clear hit history so the next
        // attack (next activation) can damage targets again.
        _active = false;
        _alreadyHit.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_active) return;

        // Filter by layer first.
        if ((hittableLayers.value & (1 << other.gameObject.layer)) == 0)
            return;

        // Avoid hitting our own hierarchy.
        if (ownerRoot != null && other.transform.root == ownerRoot)
            return;

        // Find a Health component on the hit object or its parents.
        Health health = other.GetComponentInParent<Health>();
        if (health == null) return;

        if (_alreadyHit.Contains(health)) return;

        _alreadyHit.Add(health);
        health.TakeDamage(damage);

        if (logHits)
        {
            Debug.Log($"Hitbox {name} hit {health.name} for {damage} damage", this);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_collider == null)
        {
            _collider = GetComponent<Collider>();
        }

        if (_collider == null) return;

        Gizmos.color = _active ? new Color(1f, 0f, 0f, 0.4f) : new Color(1f, 0.5f, 0f, 0.15f);

        // Draw a simple approximation for common collider types in the Scene view.
        if (_collider is SphereCollider sphere)
        {
            Gizmos.DrawWireSphere(sphere.transform.TransformPoint(sphere.center), sphere.radius * Mathf.Max(sphere.transform.lossyScale.x, sphere.transform.lossyScale.y, sphere.transform.lossyScale.z));
        }
        else if (_collider is CapsuleCollider capsule)
        {
            Gizmos.matrix = capsule.transform.localToWorldMatrix;
            Gizmos.DrawWireSphere(capsule.center + Vector3.up * (capsule.height * 0.5f - capsule.radius), capsule.radius);
            Gizmos.DrawWireSphere(capsule.center - Vector3.up * (capsule.height * 0.5f - capsule.radius), capsule.radius);
        }
        else if (_collider is BoxCollider box)
        {
            Gizmos.matrix = box.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
#endif
}
