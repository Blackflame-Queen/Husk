using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Drives an Animator float parameter from a NavMeshAgent's current speed
/// so idle/walk/run blends work correctly for enemies, with optional damping
/// to smooth the transition instead of snapping.
///
/// Add this to an enemy root that has both an Animator and a NavMeshAgent.
/// In the Animator, use the configured parameter (e.g. "Speed") to control
/// an idle/walk/run blend tree or transitions.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMovementAnimator : MonoBehaviour
{
    [Header("Animator Parameter")]
    [Tooltip("Float parameter name that controls idle/walk/run blending (e.g. 'Speed').")]
    [SerializeField] private string speedParamName = "Speed";

    [Header("Smoothing")]
    [Tooltip("How quickly the Speed parameter blends toward the NavMeshAgent speed.")]
    [SerializeField] private float speedDampTime = 0.1f;

    private Animator _animator;
    private NavMeshAgent _agent;
    private int _speedParamHash;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _agent = GetComponent<NavMeshAgent>();
        _speedParamHash = Animator.StringToHash(speedParamName);
    }

    private void Update()
    {
        if (_animator == null || _agent == null) return;

        // Use agent's planar speed (ignore vertical).
        Vector3 velocity = _agent.velocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;

        // Feed into Animator with damping for smooth idle<->walk.
        _animator.SetFloat(_speedParamHash, speed, speedDampTime, Time.deltaTime);
    }
}
