using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple component that switches a humanoid character from animated mode
/// (Animator + CharacterController/NavMeshAgent) to physics ragdoll on death.
///
/// - Add this to the root of your character prefab (same object as Health).
/// - Use Unity's Ragdoll Wizard once so the bones have Rigidbody + Collider + joints.
/// - Call EnableRagdoll() from your Health/AI scripts when the character dies.
/// </summary>
[DisallowMultipleComponent]
public class RagdollOnDeath : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Animator that normally drives the character.")]
    [SerializeField] private Animator animator;

    [Tooltip("Optional CharacterController used for normal movement (player).")]
    [SerializeField] private CharacterController characterController;

    [Tooltip("Optional NavMeshAgent used for AI movement (enemies).")]
    [SerializeField] private UnityEngine.AI.NavMeshAgent navMeshAgent;

    [Header("Startup Mode")]
    [Tooltip("If true, start in animated mode and only switch to ragdoll on death.")]
    [SerializeField] private bool startAsAnimated = true;

    [Header("Layer Change On Death")]
    [Tooltip("If true, all child objects will be moved to the corpse layer when ragdoll is enabled, so you can disable collision with the player but keep collision with the level.")]
    [SerializeField] private bool changeLayerOnRagdoll = false;

    [Tooltip("Name of the physics layer to apply to this character when ragdolled (for example 'Corpse'). Configure your Layer Collision Matrix so this layer does not collide with the Player layer.")]
    [SerializeField] private string corpseLayerName = "Corpse";

    private readonly List<Rigidbody> _ragdollBodies = new List<Rigidbody>();
    private bool _isRagdoll;
    private readonly List<Transform> _cachedTransforms = new List<Transform>();
    private readonly List<int> _originalLayers = new List<int>();
    private int _corpseLayer = -1;
    private bool _corpseLayerValid;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }

        if (navMeshAgent == null)
        {
            navMeshAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        }

        // Collect all Rigidbody components created by the Ragdoll Wizard.
        _ragdollBodies.Clear();
        var bodies = GetComponentsInChildren<Rigidbody>();
        _ragdollBodies.AddRange(bodies);

        // Cache all transforms and their original layers so we can
        // move the whole character to a "corpse" layer on death and
        // restore the original layers if needed.
        _cachedTransforms.Clear();
        _originalLayers.Clear();
        var transforms = GetComponentsInChildren<Transform>(true);
        foreach (var t in transforms)
        {
            _cachedTransforms.Add(t);
            _originalLayers.Add(t.gameObject.layer);
        }

        if (changeLayerOnRagdoll)
        {
            _corpseLayer = LayerMask.NameToLayer(corpseLayerName);
            if (_corpseLayer == -1)
            {
                Debug.LogWarning($"RagdollOnDeath on {name}: corpseLayerName '{corpseLayerName}' is not a valid layer. Layer change on ragdoll will be skipped.", this);
            }
            else
            {
                _corpseLayerValid = true;
            }
        }

        if (startAsAnimated)
        {
            SetAnimatedMode();
        }
        else
        {
            SetRagdollMode();
        }
    }

    private void SetAnimatedMode()
    {
        _isRagdoll = false;

        foreach (var rb in _ragdollBodies)
        {
            rb.isKinematic = true;
        }

        // Restore original layers when returning to animated mode
        // (mainly useful if you ever reuse this component for
        // re-animating a ragdolled character).
        if (changeLayerOnRagdoll && _cachedTransforms.Count == _originalLayers.Count)
        {
            for (int i = 0; i < _cachedTransforms.Count; i++)
            {
                _cachedTransforms[i].gameObject.layer = _originalLayers[i];
            }
        }

        if (characterController != null)
        {
            characterController.enabled = true;
        }

        if (navMeshAgent != null)
        {
            navMeshAgent.enabled = true;
        }

        if (animator != null)
        {
            animator.enabled = true;
        }
    }

    private void SetRagdollMode()
    {
        _isRagdoll = true;

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        if (navMeshAgent != null)
        {
            navMeshAgent.enabled = false;
        }

        if (animator != null)
        {
            animator.enabled = false;
        }

        foreach (var rb in _ragdollBodies)
        {
            rb.isKinematic = false;
        }

        // Move the whole character to a dedicated corpse layer so you
        // can turn off collision with the player but keep collision
        // with level geometry via the Physics layer collision matrix.
        if (changeLayerOnRagdoll && _corpseLayerValid)
        {
            for (int i = 0; i < _cachedTransforms.Count; i++)
            {
                _cachedTransforms[i].gameObject.layer = _corpseLayer;
            }
        }
    }

    /// <summary>
    /// Switch to ragdoll without any extra force. Good default for most deaths.
    /// </summary>
    public void EnableRagdoll()
    {
        if (_isRagdoll) return;
        SetRagdollMode();
    }

    /// <summary>
    /// Switch to ragdoll and apply an impulse around a hit point.
    /// You can call this from your damage code if you know hit direction/point.
    /// </summary>
    public void EnableRagdollWithImpulse(Vector3 impulse, Vector3 hitPoint)
    {
        if (_isRagdoll) return;
        SetRagdollMode();

        // Apply the impulse to the rigidbody closest to the hit point.
        Rigidbody closest = null;
        float bestSqrDist = float.MaxValue;

        foreach (var rb in _ragdollBodies)
        {
            float sqrDist = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                closest = rb;
            }
        }

        if (closest != null)
        {
            closest.AddForce(impulse, ForceMode.Impulse);
        }
    }

    /// <summary>
    /// Convenience wrapper so you can call this from an animation event
    /// at the end of a Death animation.
    /// </summary>
    public void EnableRagdollFromAnimation()
    {
        EnableRagdoll();
    }
}
