using UnityEngine;

/// <summary>
/// Simple enemy idle/walk behaviour that drives the Starter Assets
/// Idle Walk Run blend tree via the "Speed" parameter:
/// - Idle: Speed = 0
/// - Walk: Speed = 2
/// - Run (reserved for later): Speed = 5
///
/// Loop:
///   Idle for a random time, then walk in a random direction,
///   idle again, and repeat.
/// </summary>
[RequireComponent(typeof(Health), typeof(Animator))]
public class EnemyAI : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("How fast the enemy walks while wandering.")]
    public float WalkSpeed = 2f;

    [Tooltip("How quickly the enemy turns to face its movement direction (deg/sec).")]
    public float TurnSpeed = 360f;

    [Tooltip("Maximum distance from the spawn point the enemy is allowed to wander.")]
    public float WanderRadius = 5f;

    [Header("Idle/Walk Timing")]
    [Tooltip("Minimum idle time before starting to walk again.")]
    public float MinIdleTime = 1f;

    [Tooltip("Maximum idle time before starting to walk again.")]
    public float MaxIdleTime = 3f;

    [Tooltip("Minimum time spent walking in one direction.")]
    public float MinWalkTime = 1.5f;

    [Tooltip("Maximum time spent walking in one direction.")]
    public float MaxWalkTime = 3f;

    private enum State { Idle, Walk }
    private State _state = State.Idle;
    private float _stateTimer;
    private Vector3 _walkDirection;
    private Vector3 _spawnPosition;
    private Vector3 _targetPosition;

    private Animator _animator;
    private Health _health;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _health = GetComponent<Health>();
        _spawnPosition = transform.position;
    }

    private void Start()
    {
        EnterIdleState();
    }

    private void Update()
    {
        // Stop all behaviour once dead so death animation can play.
        if (_health != null && _health.IsDead)
        {
            if (_animator != null)
            {
                _animator.SetFloat(SpeedHash, 0f);
            }
            return;
        }

        _stateTimer -= Time.deltaTime;

        switch (_state)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.Walk:
                UpdateWalk();
                break;
        }
    }

    private void EnterIdleState()
    {
        _state = State.Idle;
        _stateTimer = Random.Range(MinIdleTime, MaxIdleTime);

        if (_animator != null)
        {
            // 0 selects Idle in the Idle Walk Run blend tree.
            _animator.SetFloat(SpeedHash, 0f);
        }
    }

    private void UpdateIdle()
    {
        if (_stateTimer <= 0f)
        {
            EnterWalkState();
        }
    }

    private void EnterWalkState()
    {
        _state = State.Walk;
        _stateTimer = Random.Range(MinWalkTime, MaxWalkTime);

        // Pick a random target point inside the wander radius.
        Vector2 offset2D = Random.insideUnitCircle * WanderRadius;
        _targetPosition = _spawnPosition + new Vector3(offset2D.x, 0f, offset2D.y);

        // Initial facing direction.
        Vector3 toTarget = _targetPosition - transform.position;
        toTarget.y = 0f;
        _walkDirection = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : transform.forward;

        if (_animator != null)
        {
            // 2 selects the walk portion of the Idle Walk Run blend tree.
            _animator.SetFloat(SpeedHash, 2f);
        }
    }

    private void UpdateWalk()
    {
        // Move toward the current target position.
        Vector3 toTarget = _targetPosition - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance > 0.05f)
        {
            _walkDirection = toTarget.normalized;
            float stepDistance = WalkSpeed * Time.deltaTime;
            stepDistance = Mathf.Min(stepDistance, distance); // Don't overshoot.

            transform.position += _walkDirection * stepDistance;

            // Rotate smoothly to face movement direction.
            Quaternion targetRot = Quaternion.LookRotation(_walkDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRot,
                TurnSpeed * Time.deltaTime);
        }

        // If we've reached the target or the walk timer expired, go back to idle.
        if (_stateTimer <= 0f || distance <= 0.05f)
        {
            EnterIdleState();
        }
    }
}