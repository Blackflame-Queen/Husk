using System.Collections.Generic;
using UnityEngine;

namespace StarterAssets
{
    /// <summary>
    /// Handles Souls-like lock-on targeting using the Enemy tag.
    /// - Toggle lock-on with the LockOn input (Q).
    /// - While locked, flick mouse left/right to switch targets.
    /// - Updates ThirdPersonController.LockOn and keeps the player facing the target.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonController))]
    [RequireComponent(typeof(StarterAssetsInputs))]
    public class LockOnTargeting : MonoBehaviour
    {
        [Header("Targeting")]
        [Tooltip("Tag used to identify enemies that can be locked on to.")]
        public string enemyTag = "Enemy";

        [Tooltip("Maximum distance at which an enemy can be targeted.")]
        public float maxLockOnDistance = 15f;

        [Tooltip("Maximum angle (in degrees) from the camera forward where targets are considered valid.")]
        public float maxLockOnAngle = 60f;

        [Header("Target Switching")] 
        [Tooltip("Horizontal look input magnitude required to count as a switch flick.")]
        public float switchFlickThreshold = 0.9f;

        [Tooltip("Cooldown between target switches, in seconds.")]
        public float switchCooldown = 0.3f;

        [Header("Facing")] 
        [Tooltip("How quickly the character rotates to face the current lock-on target.")]
        public float facingRotationSpeed = 15f;

        private ThirdPersonController _controller;
        private StarterAssetsInputs _input;
        private Transform _cameraTransform;

        private Transform _currentTarget;
        private bool _isLockedOn;

        private float _lastSwitchTime;

        public Transform CurrentTarget => _currentTarget;

        private void Awake()
        {
            _controller = GetComponent<ThirdPersonController>();
            _input = GetComponent<StarterAssetsInputs>();

            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (_input == null)
                return;

            // Ensure we always have a camera reference (handles runtime camera changes).
            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            HandleLockOnToggle();
            HandleTargetSwitching();
            HandleAutoUnlock();
            HandleFacing();
        }

        private void HandleLockOnToggle()
        {
            // Treat _input.LockOn as a one-shot trigger set by OnLockOn.
            if (_input.LockOn)
            {
                // Consume the trigger immediately so it only fires once per press.
                _input.LockOn = false;

                if (!_isLockedOn)
                {
                    // Try to acquire a new target.
                    Transform target = FindBestTarget();
                    if (target != null)
                    {
                        SetCurrentTarget(target);
                        SetLockOnState(true);
                    }
                }
                else
                {
                    // Turn off lock-on.
                    ClearCurrentTarget();
                    SetLockOnState(false);
                }
            }
        }

        private void HandleTargetSwitching()
        {
            if (!_isLockedOn || _currentTarget == null || _cameraTransform == null)
                return;

            float lookX = _input.look.x;

            if (Mathf.Abs(lookX) >= switchFlickThreshold && Time.time - _lastSwitchTime >= switchCooldown)
            {
                float direction = Mathf.Sign(lookX); // -1 = left, +1 = right

                Transform newTarget = FindAdjacentTarget(direction);
                if (newTarget != null && newTarget != _currentTarget)
                {
                    SetCurrentTarget(newTarget);
                    _lastSwitchTime = Time.time;
                }
            }
        }

        private void HandleAutoUnlock()
        {
            if (!_isLockedOn || _currentTarget == null)
                return;

            float distance = Vector3.Distance(transform.position, _currentTarget.position);
            // If we move significantly beyond the normal lock-on distance, drop the lock.
            if (distance > maxLockOnDistance * 1.2f)
            {
                ClearCurrentTarget();
                SetLockOnState(false);
            }
        }

        private void HandleFacing()
        {
            if (!_isLockedOn || _currentTarget == null)
                return;

            // During a dodge, let the dodge logic control facing instead of lock-on.
            if (_controller != null && _controller.IsDodging)
                return;

            Vector3 toTarget = _currentTarget.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                facingRotationSpeed * Time.deltaTime);
        }

        private void SetLockOnState(bool value)
        {
            _isLockedOn = value;

            if (_controller != null)
            {
                _controller.SetLockOnState(value);
            }
        }

        private void SetCurrentTarget(Transform target)
        {
            _currentTarget = target;
        }

        private void ClearCurrentTarget()
        {
            _currentTarget = null;
        }

        private Transform FindBestTarget()
        {
            if (_cameraTransform == null)
                return null;

            GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
            if (enemies.Length == 0)
                return null;

            Transform bestTarget = null;
            float bestScore = float.PositiveInfinity; // lower is better

            Vector3 camPos = _cameraTransform.position;
            Vector3 camForward = _cameraTransform.forward;

            foreach (GameObject enemy in enemies)
            {
                if (enemy == null)
                    continue;

                Transform t = enemy.transform;

                Vector3 toTarget = t.position - camPos;
                float distance = toTarget.magnitude;
                if (distance > maxLockOnDistance)
                    continue;

                Vector3 dir = toTarget / distance;
                float angle = Vector3.Angle(camForward, dir);
                if (angle > maxLockOnAngle)
                    continue;

                // Combine angle and distance into a simple score.
                float score = angle + distance * 0.1f;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = t;
                }
            }

            return bestTarget;
        }

        private Transform FindAdjacentTarget(float side)
        {
            // side: -1 = left, +1 = right relative to camera.
            if (_cameraTransform == null)
                return null;

            GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
            if (enemies.Length == 0)
                return null;

            Transform bestTarget = null;
            float bestScore = float.PositiveInfinity;

            Vector3 camPos = _cameraTransform.position;

            foreach (GameObject enemy in enemies)
            {
                if (enemy == null)
                    continue;

                Transform t = enemy.transform;
                if (t == _currentTarget)
                    continue;

                Vector3 toTarget = t.position - camPos;
                float distance = toTarget.magnitude;
                if (distance > maxLockOnDistance)
                    continue;

                Vector3 dirWorld = toTarget / distance;
                Vector3 dirLocal = _cameraTransform.InverseTransformDirection(dirWorld);

                // Require this target to be on the requested side.
                float horizontal = dirLocal.x;
                if (Mathf.Sign(horizontal) != side)
                    continue;

                // Prefer targets closer to the center horizontally and in front of the camera.
                if (dirLocal.z <= 0f)
                    continue;

                float angleFromForward = Mathf.Atan2(Mathf.Abs(horizontal), dirLocal.z) * Mathf.Rad2Deg;
                if (angleFromForward > maxLockOnAngle)
                    continue;

                float score = angleFromForward + distance * 0.1f;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = t;
                }
            }

            return bestTarget;
        }

        private void OnDrawGizmosSelected()
        {
            // Visualize the basic lock-on radius around the player in the editor.
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, maxLockOnDistance);
        }
    }
}
