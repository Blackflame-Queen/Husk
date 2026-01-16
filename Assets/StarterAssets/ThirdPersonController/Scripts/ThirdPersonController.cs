using UnityEngine;
using Cinemachine;
#if ENABLE_INPUT_SYSTEM 
using UnityEngine.InputSystem;
#endif

/* Note: animations are called via the controller for both the character and capsule using animator null checks
 */

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM 
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 2.0f;

        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 5.335f;

        [Tooltip("How fast the character turns to face movement direction")]
        [Range(0.0f, 0.3f)]
        public float RotationSmoothTime = 0.12f;

        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;

        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.50f;

        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;

        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;

        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.28f;

        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;

        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 70.0f;

        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -30.0f;

        [Tooltip("Additional degress to override the camera. Useful for fine tuning camera position when locked")]
        public float CameraAngleOverride = 30.0f;

        [Tooltip("For locking the camera position on all axis")]
        public bool LockCameraPosition = false;

        [Header("Lock-On Camera Offset")]
        [Tooltip("Optional reference to the main Cinemachine virtual camera following this character.")]
        [SerializeField] private CinemachineVirtualCamera _virtualCamera;

        [Tooltip("How much to move the camera target upward when locked on.")]
        [SerializeField] private float _lockOnCameraHeightOffset = 1.0f;

        [Tooltip("How much to increase camera distance when locked on.")]
        [SerializeField] private float _lockOnCameraDistanceIncrease = 1.5f;

        [Tooltip("Vertical offset applied to the lock-on target when aiming the camera (negative values aim a bit lower).")]
        [SerializeField] private float _lockOnTargetHeightOffset = -0.5f;
        // cinemachine
        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _animationBlend;
        private float _targetRotation = 0.0f;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;
        // lock-on / ability flags (can be toggled from separate scripts)
        public bool LockOn = false;
        public bool IsDodging = false;

        [Header("Abilities")]
        [Tooltip("If false, the controller will not apply player-driven horizontal movement. Gravity/collision still run so root-motion can drive movement cleanly during attacks/dodges.")]
        public bool MovementInputEnabled = true;

        [Header("Lock-On Locomotion")]
        [Tooltip("Damping time used when updating lock-on locomotion blend parameters so direction changes blend more smoothly.")]
        [SerializeField] private float _lockOnAnimDampTime = 0.12f;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        // animation IDs
        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;
        private int _animIDIsLockedOn;
        private int _animIDLockOnHorizontal;
        private int _animIDLockOnVertical;
        private int _animIDDodgeHorizontal;
        private int _animIDDodgeVertical;

#if ENABLE_INPUT_SYSTEM 
        private PlayerInput _playerInput;
#endif
        private Animator _animator;
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;
        private LockOnTargeting _lockOnTargeting;

        // Optional blocking component used to modify movement while blocking
        private PlayerBlock _playerBlock;

        // cached Cinemachine components for camera offset tweaks
        private Cinemachine3rdPersonFollow _thirdPersonFollow;
        private Vector3 _defaultShoulderOffset;
        private float _defaultCameraDistance;

        private const float _threshold = 0.01f;

        private bool _hasAnimator;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
                return false;
#endif
            }
        }


        private void Awake()
        {
            // get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }
        }

        private void Start()
        {
            _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;

            _hasAnimator = TryGetComponent(out _animator);
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
            _lockOnTargeting = GetComponent<LockOnTargeting>();
            _playerBlock = GetComponent<PlayerBlock>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
            Debug.LogError("Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            AssignAnimationIDs();

            // Try to find a Cinemachine virtual camera if none assigned
            if (_virtualCamera == null)
            {
                _virtualCamera = FindAnyObjectByType<CinemachineVirtualCamera>();
            }

            if (_virtualCamera != null)
            {
                _thirdPersonFollow = _virtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
                if (_thirdPersonFollow != null)
                {
                    _defaultShoulderOffset = _thirdPersonFollow.ShoulderOffset;
                    _defaultCameraDistance = _thirdPersonFollow.CameraDistance;
                }
            }

            // reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        private void Update()
        {
            _hasAnimator = TryGetComponent(out _animator);

            JumpAndGravity();
            GroundedCheck();
            Move();
        }

        private void LateUpdate()
        {
            CameraRotation();
        }

        /// <summary>
        /// Called from ability scripts (e.g. PlayerAbilities) when an attack
        /// or dodge animation fully finishes. Resets horizontal speed and
        /// animation blend so sprinting immediately after an attack does not
        /// momentarily reuse stale high-speed values.
        /// </summary>
        public void ResetHorizontalSpeedAfterAbility()
        {
            _speed = 0f;
            _animationBlend = 0f;
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
            _animIDIsLockedOn = Animator.StringToHash("IsLockedOn");
            _animIDLockOnHorizontal = Animator.StringToHash("LockOnHorizontal");
            _animIDLockOnVertical = Animator.StringToHash("LockOnVertical");
            _animIDDodgeHorizontal = Animator.StringToHash("DodgeHorizontal");
            _animIDDodgeVertical = Animator.StringToHash("DodgeVertical");
        }

        private void GroundedCheck()
        {
            // set sphere position, with offset
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset,
                transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers,
                QueryTriggerInteraction.Ignore);

            // update animator if using character
            if (_hasAnimator)
            {
                SetBoolIfExists(_animIDGrounded, Grounded);
            }
        }

        private void CameraRotation()
        {
            bool hasTarget =
                LockOn &&
                _lockOnTargeting != null &&
                _lockOnTargeting.CurrentTarget != null &&
                !LockCameraPosition;

            if (hasTarget)
            {
                // When locked on, aim camera at the current target
                Vector3 pivotPos = CinemachineCameraTarget.transform.position;
                Vector3 targetPos = _lockOnTargeting.CurrentTarget.position + new Vector3(0f, _lockOnTargetHeightOffset, 0f);

                Vector3 toTarget = targetPos - pivotPos;
                float distance = toTarget.magnitude;
                if (distance > 0.0001f)
                {
                    // For very close distances, gradually flatten the vertical
                    // component so the camera doesn't tilt into an extreme
                    // top-down view.
                    const float closeBlendDistance = 2.0f;
                    if (distance < closeBlendDistance)
                    {
                        float t = distance / closeBlendDistance; // 0..1
                        float originalY = toTarget.y;
                        toTarget.y = Mathf.Lerp(0f, originalY, t);
                    }

                    Vector3 direction = toTarget.normalized;

                    // Yaw from horizontal direction
                    Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
                    if (flatDir.sqrMagnitude > 0.0001f)
                    {
                        _cinemachineTargetYaw =
                            Mathf.Atan2(flatDir.x, flatDir.z) * Mathf.Rad2Deg;
                    }

                    // Pitch from vertical component
                    float clampedY = Mathf.Clamp(direction.y, -1f, 1f);
                    float pitch = Mathf.Asin(clampedY) * Mathf.Rad2Deg;
                    _cinemachineTargetPitch = pitch;
                }
            }
            else
            {
                // Normal free look when not locked on
                if (_input.look.sqrMagnitude >= _threshold && !LockCameraPosition)
                {
                    //Don't multiply mouse input by Time.deltaTime;
                    float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

                    _cinemachineTargetYaw += _input.look.x * deltaTimeMultiplier;
                    _cinemachineTargetPitch += _input.look.y * deltaTimeMultiplier;
                }
            }

            // clamp our rotations so our values are limited 360 degrees
            _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

            // Cinemachine will follow this target
            CinemachineCameraTarget.transform.rotation = Quaternion.Euler(_cinemachineTargetPitch + CameraAngleOverride,
                _cinemachineTargetYaw, 0.0f);
        }

        /// <summary>
        /// Centralized way to toggle lock-on state so we can also adjust
        /// Cinemachine camera offsets when entering/exiting lock-on.
        /// Called by LockOnTargeting.
        /// </summary>
        public void SetLockOnState(bool value)
        {
            LockOn = value;

            if (_thirdPersonFollow == null)
            {
                return;
            }

            if (value)
            {
                // Move the camera slightly back and up to better frame
                // both the player and the locked target.
                _thirdPersonFollow.ShoulderOffset = _defaultShoulderOffset + new Vector3(0f, _lockOnCameraHeightOffset, 0f);
                _thirdPersonFollow.CameraDistance = _defaultCameraDistance + _lockOnCameraDistanceIncrease;
            }
            else
            {
                // Restore default offsets when leaving lock-on.
                _thirdPersonFollow.ShoulderOffset = _defaultShoulderOffset;
                _thirdPersonFollow.CameraDistance = _defaultCameraDistance;
            }
        }

        private void Move()
        {
            // If an ability (dodge/attack) wants animation root-motion to drive, do not apply horizontal movement here.
            // Still apply vertical motion so gravity + CharacterController collision keep behaving normally.
            if (!MovementInputEnabled || IsDodging)
            {
                _controller.Move(new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

                if (_hasAnimator)
                {
                    _animator.SetFloat(_animIDSpeed, 0f);
                    _animator.SetFloat(_animIDMotionSpeed, 0f);

                    // Even while abilities are active we still want the
                    // Animator to know whether we're locked on and what
                    // the current lock-on input direction is so dodge
                    // blend trees can use it.
                    _animator.SetBool(_animIDIsLockedOn, LockOn);

                    // Do not touch DodgeHorizontal/DodgeVertical here; they
                    // are set once by PlayerAbilities when a lock-on dodge
                    // starts so the blend tree direction stays fixed.
                }
                return;
            }

            // set target speed based on move speed, sprint speed and if sprint is pressed
            float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;

            // a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

            // note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is no input, set the target speed to 0
            if (_input.move == Vector2.zero) targetSpeed = 0.0f;

            // While blocking, disable horizontal movement but keep rotation.
            bool isBlocking = _playerBlock != null && _playerBlock.IsBlocking;
            if (isBlocking)
            {
                targetSpeed = 0.0f;
            }

            // a reference to the players current horizontal velocity
            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            // accelerate or decelerate to target speed
            if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                // creates curved result rather than a linear one giving a more organic speed change
                // note T in Lerp is clamped, so we don't need to clamp our speed
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude,
                    Time.deltaTime * SpeedChangeRate);

                // round speed to 3 decimal places
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            // normalise input direction
            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            // when not locked on, rotate toward movement direction as before
            if (!LockOn)
            {
                if (_input.move != Vector2.zero)
                {
                    _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg +
                                      _mainCamera.transform.eulerAngles.y;
                    float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity,
                        RotationSmoothTime);

                    // rotate to face input direction relative to camera position
                    transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
                }
            }

            Vector3 targetDirection;
            if (LockOn)
            {
                // while locked-on we want strafing: move relative to camera but do not rotate the character
                Vector3 camForward = Vector3.Scale(_mainCamera.transform.forward, new Vector3(1, 0, 1)).normalized;
                Vector3 camRight = _mainCamera.transform.right;
                targetDirection = (camForward * inputDirection.z + camRight * inputDirection.x).normalized;
            }
            else
            {
                targetDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;
            }

            // move the player
            _controller.Move(targetDirection.normalized * (_speed * Time.deltaTime) +
                             new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

            // update animator if using character
            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend);
                _animator.SetFloat(_animIDMotionSpeed, inputMagnitude);

                // drive lock-on locomotion parameters when locked
                _animator.SetBool(_animIDIsLockedOn, LockOn);

                if (LockOn)
                {
                    // Smoothly blend lock-on locomotion direction so
                    // strafing/side-steps don't snap between animations.
                    _animator.SetFloat(_animIDLockOnHorizontal, _input.move.x, _lockOnAnimDampTime, Time.deltaTime);
                    _animator.SetFloat(_animIDLockOnVertical, _input.move.y, _lockOnAnimDampTime, Time.deltaTime);
                }
                else
                {
                    _animator.SetFloat(_animIDLockOnHorizontal, 0f);
                    _animator.SetFloat(_animIDLockOnVertical, 0f);
                }
            }
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                // reset the fall timeout timer
                _fallTimeoutDelta = FallTimeout;

                // update animator if using character
                if (_hasAnimator)
                {
                    SetBoolIfExists(_animIDJump, false);
                    SetBoolIfExists(_animIDFreeFall, false);
                }

                // stop our velocity dropping infinitely when grounded
                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                // Jump
                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    // the square root of H * -2 * G = how much velocity needed to reach desired height
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);

                    // update animator if using character
                    if (_hasAnimator)
                    {
                        SetBoolIfExists(_animIDJump, true);
                    }
                }

                // jump timeout
                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                // reset the jump timeout timer
                _jumpTimeoutDelta = JumpTimeout;

                // fall timeout
                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }
                else
                {
                    // update animator if using character
                    if (_hasAnimator)
                    {
                        SetBoolIfExists(_animIDFreeFall, true);
                    }
                }

                // if we are not grounded, do not jump
                _input.jump = false;
            }

            // apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
            if (_verticalVelocity < _terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        // LatchDodgeDirection was previously used to store locked-on
        // dodge direction; this is now handled entirely in
        // PlayerAbilities so this method is no longer needed.

        /// <summary>
        /// Safely sets a bool Animator parameter only if it exists on the
        /// current controller, avoiding "parameter hash does not exist"
        /// warnings when parameters are renamed or removed.
        /// </summary>
        private void SetBoolIfExists(int paramHash, bool value)
        {
            if (_animator == null) return;

            // Linear search is fine here given the small number of
            // parameters typically used.
            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == paramHash && p.type == AnimatorControllerParameterType.Bool)
                {
                    _animator.SetBool(paramHash, value);
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            // when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
            Gizmos.DrawSphere(
                new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z),
                GroundedRadius);
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (FootstepAudioClips.Length > 0)
                {
                    var index = Random.Range(0, FootstepAudioClips.Length);
                    AudioSource.PlayClipAtPoint(FootstepAudioClips[index], transform.TransformPoint(_controller.center), FootstepAudioVolume);
                }
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(_controller.center), FootstepAudioVolume);
            }
        }
    }
}