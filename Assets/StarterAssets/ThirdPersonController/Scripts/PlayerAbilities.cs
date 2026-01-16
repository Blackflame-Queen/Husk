using UnityEngine;

namespace StarterAssets
{
	/// <summary>
	/// Handles dodge and 3-hit light attack combo, Dark Souls style.
	/// - Dodge (Space): locks the player into the dodge animation and ignores other actions
	///   until the dodge finishes.
	/// - Light attack combo (Left Mouse): up to 3 chained attacks using Attack/NextAttack
	///   Animator triggers.
	///
	/// This script assumes:
	/// - Animator has a bool parameter named by <see cref="dodgeParameterName"/> (default "Dodge").
	/// - Animator has triggers named by <see cref="attackTriggerName"/> (default "Attack") and
	///   <see cref="nextAttackTriggerName"/> (default "NextAttack").
	/// - Animator has states named in the inspector for dodge and the three attack clips.
	/// - Root motion is enabled on the dodge and attack clips. CharacterControllerRootMotion
	///   will apply Animator.deltaPosition for those clips.
	///
	/// Attach this to the same GameObject as ThirdPersonController & Animator.
	/// </summary>
	[DisallowMultipleComponent]
	[RequireComponent(typeof(Animator))]
	public class PlayerAbilities : MonoBehaviour
	{
		[Header("References")]
		[Tooltip("Animator driving the character.")]
		[SerializeField] private Animator animator;

		[Tooltip("Optional: StarterAssetsInputs used for basic movement & combat input.")]
		[SerializeField] private StarterAssetsInputs starterInputs;

		[Tooltip("Optional: ThirdPersonController, used for grounded checks when starting a dodge.")]
		[SerializeField] private ThirdPersonController thirdPersonController;

		[Header("Animator Parameters")]
		[Tooltip("Bool parameter that enables the Dodge state.")]
		[SerializeField] private string dodgeParameterName = "Dodge";

		[Tooltip("Trigger that plays the dedicated Backstep animation when not moving.")]
		[SerializeField] private string backstepTriggerName = "Backstep";

		[Tooltip("Trigger for the first light attack.")]
		[SerializeField] private string attackTriggerName = "Attack";

		[Tooltip("Trigger used by the Animator transitions to go from Attack -> Attack 1 -> Attack 2.")]
		[SerializeField] private string nextAttackTriggerName = "NextAttack";

		[Header("Animator State Names (Layer 0)")]
		[Tooltip("Name of the dodge state.")]
		[SerializeField] private string dodgeStateName = "Dodge";

		[Tooltip("Name of the dedicated backward step state.")]
		[SerializeField] private string backstepStateName = "Backstep";

		[Tooltip("Name of the locked-on dodge state (e.g. 8-direction blend tree).")]
		[SerializeField] private string lockOnDodgeStateName = "LockOnDodge";

		[Tooltip("Optional second dodge state used for smoother chained dodges while not locked on.")]
		[SerializeField] private string dodge1StateName = "Dodge 1";

		[Header("Lock-On Dodge Blend Tree Parameters")]
		[Tooltip("Animator float parameter driving the horizontal axis of the LockOnDodge 2D blend tree.")]
		[SerializeField] private string lockOnDodgeHorizontalParam = "DodgeHorizontal";

		[Tooltip("Animator float parameter driving the vertical axis of the LockOnDodge 2D blend tree.")]
		[SerializeField] private string lockOnDodgeVerticalParam = "DodgeVertical";

		[Tooltip("Name of the first light attack state.")]
		[SerializeField] private string attack0StateName = "Attack";

		[Tooltip("Name of the second light attack state.")]
		[SerializeField] private string attack1StateName = "Attack 1";

		[Tooltip("Name of the third light attack state.")]
		[SerializeField] private string attack2StateName = "Attack 2";

		[Header("Weapon Attack State Names (Layer 0)")]
		[Tooltip("Name of the first weapon light attack state.")]
		[SerializeField] private string weaponAttack0StateName = "WepAttack";

		[Tooltip("Name of the second weapon light attack state.")]
		[SerializeField] private string weaponAttack1StateName = "WepAttack 1";

		[Tooltip("Name of the third weapon light attack state.")]
		[SerializeField] private string weaponAttack2StateName = "WepAttack 2";

		[Tooltip("Animator layer index used for these states (usually 0).")]
		[SerializeField] private int animatorLayerIndex = 0;

		[Header("Heavy & Running Attacks")]
		[Tooltip("Trigger used for a stationary heavy attack when holding sprint without move input.")]
		[SerializeField] private string heavyAttackTriggerName = "HeavyAttack";

		[Tooltip("Animator state name for the heavy attack.")]
		[SerializeField] private string heavyAttackStateName = "HeavyAttack";

		[Tooltip("Trigger used for a running attack when sprinting with move input.")]
		[SerializeField] private string runningAttackTriggerName = "RunAttack";

		[Tooltip("Animator state name for the running attack.")]
		[SerializeField] private string runningAttackStateName = "RunAttack";

		[Tooltip("Movement input magnitude above this counts as 'running' for running attacks.")]
		[SerializeField] private float runningAttackInputThreshold = 0.3f;

		[Header("Combo Settings")]
		[Tooltip("Normalized time (0-1) in the current attack clip after which a queued input will trigger the NextAttack transition.")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float comboTransitionNormalizedTime = 0.6f;

		[Header("Weapon Combo Settings")]
		[Tooltip("Normalized time (0-1) after WepAttack when a queued input will trigger the WepAttack -> WepAttack 1 transition. Should be slightly before the Animator exit time (e.g. 0.45).")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float weaponComboTransition0NormalizedTime = 0.4f;

		[Tooltip("Normalized time (0-1) after WepAttack 1 when a queued input will trigger the WepAttack 1 -> WepAttack 2 transition. Should be slightly before the Animator exit time (e.g. 0.55).")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float weaponComboTransition1NormalizedTime = 0.5f;

		[Header("Dodge Chain Settings")]
		[Tooltip("Normalized time (0-1) in the current dodge clip after which a queued dodge input will trigger the NextDodge transition.")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float dodgeComboTransitionNormalizedTime = 0.7f;

		[Tooltip("Earliest normalized time (0-1) in the dodge clip when a second dodge input is allowed to be queued. Inputs before this are ignored so you can't buffer at the very start.")]
		[Range(0.0f, 0.95f)]
		[SerializeField] private float dodgeComboMinPressNormalizedTime = 0.7f;

		[Tooltip("Trigger used by the Animator transitions to go from Dodge -> Dodge 1 (and back) for chained dodges.")]
		[SerializeField] private string nextDodgeTriggerName = "NextDodge";

		[Tooltip("If true, only allow dodge while grounded. If you later add aerial states you can turn this off.")]
		[SerializeField] private bool requireGroundedForDodge = true;

		[Header("Attack Steering")]
		[Tooltip("If true, allow a small amount of yaw steering during attack animations based on move input.")]
		[SerializeField] private bool allowAttackSteering = true;

		[Tooltip("Maximum degrees per second the character can rotate while steering an attack.")]
		[SerializeField] private float attackSteeringTurnSpeed = 540f;

		[Tooltip("Normalized time (0-1) after the start of an attack when steering becomes allowed.")]
		[Range(0.0f, 1.0f)]
		[SerializeField] private float attackSteeringStartNormalizedTime = 0.1f;

		[Tooltip("Normalized time (0-1) in the attack after which steering is no longer applied.")]
		[Range(0.0f, 1.0f)]
		[SerializeField] private float attackSteeringEndNormalizedTime = 0.5f;

		[Header("Backstep Settings")]
		[Tooltip("Movement input magnitude below this counts as 'not moving' for backstep.")]
		[SerializeField] private float backstepInputDeadZone = 0.1f;

		[Tooltip("Normalized time (0-1) in the backstep clip after which a queued attack will cancel into the first attack.")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float backstepAttackCancelNormalizedTime = 0.6f;

		[Tooltip("Normalized time (0-1) in the backstep clip after which a queued dodge will cancel into a normal dodge.")]
		[Range(0.1f, 0.95f)]
		[SerializeField] private float backstepDodgeCancelNormalizedTime = 0.6f;

		// Animator hashes for efficiency
		private int _dodgeBoolHash;
		private int _dodgeStateHash;
		private int _lockOnDodgeStateHash;
		private int _dodge1StateHash;
		private int _backstepTriggerHash;
		private int _backstepStateHash;
		private int _attackTriggerHash;
		private int _nextAttackTriggerHash;
		private int _heavyAttackTriggerHash;
		private int _runningAttackTriggerHash;
		private int _nextDodgeTriggerHash;
		private int _lockOnDodgeHorizontalHash;
		private int _lockOnDodgeVerticalHash;

		// Combo input buffering
		private bool _comboQueued;
		private bool _attackQueuedDuringDodge;
		private bool _dodgeComboQueued;
		private bool _wasInLockOnDodgeLastFrame;
		private Vector2 _latchedLockOnDodgeDirection;
		private bool _backstepDodgeQueued;
		private bool _backstepDodgeConsumedThisBackstep;
		private bool _queuedDodgeAfterBackstep;

		// Cache last-frame state information so we can detect when we leave an ability state
		private bool _wasInDodgeLastFrame;
		private bool _wasInAttackStateLastFrame;
		private bool _wasInBackstepLastFrame;

		// Tracks whether any ability (dodge or attack) is currently active.
		private bool _abilityActive;

		/// <summary>
		/// True while a dodge or attack animation is actively playing.
		/// ThirdPersonController uses this to temporarily disable scripted
		/// locomotion so root motion can take over.
		/// </summary>
		public bool IsAbilityActive => _abilityActive;

		// We treat combat inputs as one-frame events coming from
		// StarterAssetsInputs, so no extra state is required here.

		private void Reset()
		{
			animator = GetComponent<Animator>();
			if (starterInputs == null)
			{
				starterInputs = GetComponent<StarterAssetsInputs>();
			}

			if (thirdPersonController == null)
			{
				thirdPersonController = GetComponent<ThirdPersonController>();
			}
		}

		private void Awake()
		{
			if (animator == null)
			{
				animator = GetComponent<Animator>();
			}

			if (starterInputs == null)
			{
				starterInputs = GetComponent<StarterAssetsInputs>();
			}

			if (thirdPersonController == null)
			{
				thirdPersonController = GetComponent<ThirdPersonController>();
			}

			_dodgeBoolHash = Animator.StringToHash(dodgeParameterName);
			_dodgeStateHash = Animator.StringToHash(dodgeStateName);
			_lockOnDodgeStateHash = Animator.StringToHash(lockOnDodgeStateName);
			_dodge1StateHash = Animator.StringToHash(dodge1StateName);
			_backstepTriggerHash = Animator.StringToHash(backstepTriggerName);
			_backstepStateHash = Animator.StringToHash(backstepStateName);
			_attackTriggerHash = Animator.StringToHash(attackTriggerName);
			_nextAttackTriggerHash = Animator.StringToHash(nextAttackTriggerName);
			_heavyAttackTriggerHash = Animator.StringToHash(heavyAttackTriggerName);
			_runningAttackTriggerHash = Animator.StringToHash(runningAttackTriggerName);
			_nextDodgeTriggerHash = Animator.StringToHash(nextDodgeTriggerName);
			_lockOnDodgeHorizontalHash = Animator.StringToHash(lockOnDodgeHorizontalParam);
			_lockOnDodgeVerticalHash = Animator.StringToHash(lockOnDodgeVerticalParam);
		}

		private void Update()
		{
			if (animator == null) return;

			// Enable root motion only while abilities are active so the
			// dodge and attack clips can drive horizontal movement.
			// ThirdPersonController handles normal locomotion when this
			// is false.
			animator.applyRootMotion = _abilityActive;

			// Treat StarterAssetsInputs.dodge / .lightAttack as one-frame
			// events: if they're true this frame, we consume them and
			// immediately clear them so the next press will be seen again.
			bool dodgePressed = starterInputs != null && starterInputs.dodge;
			bool attackPressed = starterInputs != null && starterInputs.lightAttack;

			// Read current animator state on the main layer.
			AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(animatorLayerIndex);
			bool inDefaultDodge = stateInfo.shortNameHash == _dodgeStateHash;
			bool inLockOnDodge = stateInfo.shortNameHash == _lockOnDodgeStateHash;
			bool inDodge1 = stateInfo.shortNameHash == _dodge1StateHash;
			bool inBackstep = stateInfo.shortNameHash == _backstepStateHash;
			bool inAnyDodge = inDefaultDodge || inLockOnDodge || inDodge1 || inBackstep;

			// Unarmed attack states
			bool inUnarmedAttack0 = stateInfo.IsName(attack0StateName);
			bool inUnarmedAttack1 = stateInfo.IsName(attack1StateName);
			bool inUnarmedAttack2 = stateInfo.IsName(attack2StateName);

			// Weapon attack states (optional)
			bool inWeaponAttack0 = !string.IsNullOrEmpty(weaponAttack0StateName) && stateInfo.IsName(weaponAttack0StateName);
			bool inWeaponAttack1 = !string.IsNullOrEmpty(weaponAttack1StateName) && stateInfo.IsName(weaponAttack1StateName);
			bool inWeaponAttack2 = !string.IsNullOrEmpty(weaponAttack2StateName) && stateInfo.IsName(weaponAttack2StateName);

			// Heavy / running attack states (optional)
			bool inHeavyAttack = !string.IsNullOrEmpty(heavyAttackStateName) && stateInfo.IsName(heavyAttackStateName);
			bool inRunningAttack = !string.IsNullOrEmpty(runningAttackStateName) && stateInfo.IsName(runningAttackStateName);

			// Any attack state (used for ability gating / steering)
			bool inAnyAttack =
				inUnarmedAttack0 || inUnarmedAttack1 || inUnarmedAttack2 ||
				inWeaponAttack0 || inWeaponAttack1 || inWeaponAttack2 ||
				inHeavyAttack || inRunningAttack;
			_abilityActive = inAnyDodge || inAnyAttack;

			// When we first enter the Backstep state, reset its per-step
			// dodge cancel bookkeeping so we only consume one dodge request
			// per backstep.
			if (inBackstep && !_wasInBackstepLastFrame)
			{
				_backstepDodgeQueued = false;
				_backstepDodgeConsumedThisBackstep = false;
				_queuedDodgeAfterBackstep = false;
			}

			// When we fully exit Backstep, if the player had queued a dodge
			// during the cancel window, immediately start a normal dodge.
			// This avoids crossfading directly out of Backstep (which was
			// causing the dodge animation to get stuck restarting).
			if (_wasInBackstepLastFrame && !inBackstep)
			{
				if (_queuedDodgeAfterBackstep && CanStartDodge())
				{
					_queuedDodgeAfterBackstep = false;
					_backstepDodgeQueued = false;
					_backstepDodgeConsumedThisBackstep = true;
					StartDodge();
				}
				else
				{
					_queuedDodgeAfterBackstep = false;
					_backstepDodgeQueued = false;
					_backstepDodgeConsumedThisBackstep = false;
				}
			}

			// When we first enter the lock-on dodge state, latch the
			// current move input and write it to the LockOnDodge
			// blend tree parameters so they stay fixed for the entire
			// dodge, regardless of how input changes mid-animation.
			if (inLockOnDodge && !_wasInLockOnDodgeLastFrame)
			{
				Vector2 inputDir = starterInputs != null ? starterInputs.move : Vector2.zero;
				if (inputDir.sqrMagnitude < 0.01f)
				{
					// Default to backward dodge if no input.
					inputDir = new Vector2(0f, -1f);
				}
				else
				{
					// Normalize and quantize to 8 fixed directions so the
					// blend tree picks a single clean directional clip
					inputDir.Normalize();
					float angle = Mathf.Atan2(inputDir.x, inputDir.y) * Mathf.Rad2Deg;
					float snappedAngle = Mathf.Round(angle / 45f) * 45f; // 8-way
					float rad = snappedAngle * Mathf.Deg2Rad;
					inputDir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
				}

				_latchedLockOnDodgeDirection = inputDir;
				animator.SetFloat(_lockOnDodgeHorizontalHash, _latchedLockOnDodgeDirection.x);
				animator.SetFloat(_lockOnDodgeVerticalHash, _latchedLockOnDodgeDirection.y);
			}

			// While any ability is active, we want to ignore movement/jump/sprint input
			// so locomotion is fully driven by root motion.
			if (_abilityActive && starterInputs != null)
			{
				starterInputs.jump = false;
			}

			// If we press attack during a dodge (normal or lock-on),
			// remember it so we can start the attack immediately once
			// the dodge finishes.
			if (inAnyDodge && attackPressed)
			{
				_attackQueuedDuringDodge = true;
			}

			// Handle starting new abilities only if we are not currently in an ability state.
			if (!_abilityActive)
			{
				// If we just exited a dodge and had an attack queued,
				// fire the first attack immediately.
				if (_wasInDodgeLastFrame && _attackQueuedDuringDodge)
				{
					_attackQueuedDuringDodge = false;
					StartFirstAttack();
				}
				else
				{
				HandleAbilityStartInput(dodgePressed, attackPressed);
				}
			}
			else
			{
				// While in an attack state we still accept queued combo inputs,
				// but we do not start a fresh attack or dodge.
				if (inAnyAttack)
				{
					HandleComboInput(attackPressed);
					TryConsumeComboQueue(stateInfo,
						inUnarmedAttack0, inUnarmedAttack1, inUnarmedAttack2,
						inWeaponAttack0, inWeaponAttack1, inWeaponAttack2);
					ApplyAttackSteering(stateInfo);
				}

				// While in a non-lock-on dodge, allow chaining into
				// Dodge 1 / back into Dodge using NextDodge.
				bool isLockedOn = thirdPersonController != null && thirdPersonController.LockOn;
				bool inChainDodgeState = (inDefaultDodge || inDodge1) && !inLockOnDodge;
				if (inChainDodgeState && !isLockedOn)
				{
					HandleDodgeComboInput(dodgePressed, stateInfo);
					TryConsumeDodgeComboQueue(stateInfo, inDefaultDodge, inDodge1);
				}

				// Allow a queued attack or dodge to cancel out of backstep
				// directly into the first attack or a normal dodge, without
				// a long pause in idle.
				if (inBackstep)
				{
					HandleBackstepCancelInput(dodgePressed, attackPressed, stateInfo);
				}
			}

			// Clear combo queue & lock state when we fully leave all attack states.
			if (_wasInAttackStateLastFrame && !inAnyAttack)
			{
				_comboQueued = false;
				// Also let the controller reset its internal speed so that
				// sprinting immediately after an attack doesn't momentarily
				// reuse stale velocity values from the pre-attack movement.
				if (thirdPersonController != null)
				{
					thirdPersonController.ResetHorizontalSpeedAfterAbility();
				}
			}

			_wasInDodgeLastFrame = inAnyDodge;
			_wasInAttackStateLastFrame = inAnyAttack;
			_wasInLockOnDodgeLastFrame = inLockOnDodge;
			_wasInBackstepLastFrame = inBackstep;

			// Inform the ThirdPersonController so it can disable
			// scripted locomotion & rotation while abilities are active.
			if (thirdPersonController != null)
			{
				bool anyAbilityState = inAnyDodge || inAnyAttack;
				thirdPersonController.MovementInputEnabled = !anyAbilityState;
				thirdPersonController.IsDodging = inAnyDodge;
			}

			// Clear one-frame combat inputs so the next press is
			// recognized cleanly.
			if (starterInputs != null)
			{
				starterInputs.dodge = false;
				starterInputs.lightAttack = false;
			}
		}

		/// <summary>
		/// Reads raw input for starting dodge or the first light attack.
		/// Called only when no dodge/attack animation is currently playing.
		/// </summary>
		private void HandleAbilityStartInput(bool dodgePressed, bool attackPressed)
		{
			if (dodgePressed && CanStartDodge())
			{
				// Decide between dedicated backstep vs. normal dodge.
				bool isLockedOn = thirdPersonController != null && thirdPersonController.LockOn;
				Vector2 moveInput = starterInputs != null ? starterInputs.move : Vector2.zero;
				bool isMoving = moveInput.sqrMagnitude > backstepInputDeadZone * backstepInputDeadZone;
				if (!isLockedOn && !isMoving && _backstepTriggerHash != 0)
				{
					StartBackstep();
				}
				else
				{
					StartDodge();
				}
				return;
			}

			if (attackPressed)
			{
				// Decide between running attack, heavy attack, and normal light attack.
				bool sprintHeld = starterInputs != null && starterInputs.sprint;
				Vector2 moveInput = starterInputs != null ? starterInputs.move : Vector2.zero;
				bool isMovingForRunningAttack = moveInput.sqrMagnitude > runningAttackInputThreshold * runningAttackInputThreshold;

				if (sprintHeld)
				{
					if (isMovingForRunningAttack)
					{
						// Movement + Shift + Left Click => running attack
						StartRunningAttack();
					}
					else
					{
						// Shift + Left Click without movement => heavy attack
						StartHeavyAttack();
					}
				}
				else
				{
					// Normal light attack combo (no sprint held)
					StartFirstAttack();
				}
			}
		}

		private bool CanStartDodge()
		{
			if (!requireGroundedForDodge)
			{
				return true;
			}

			// If we have a reference to ThirdPersonController, respect its grounded state.
			if (thirdPersonController != null)
			{
				return thirdPersonController.Grounded;
			}

			// Fallback: allow dodge if we can't check grounded.
			return true;
		}

		private void StartDodge()
		{
			// Immediately mark ability active so ThirdPersonController stops
			// driving horizontal movement this frame.
			_abilityActive = true;
			bool isLockedOn = thirdPersonController != null && thirdPersonController.LockOn;

			// Explicitly cross-fade into the appropriate dodge state so that
			// while locked-on we always use the LockOnDodge blend tree.
			if (isLockedOn)
			{
				// Force the lock-on dodge state.
				animator.CrossFadeInFixedTime(lockOnDodgeStateName, 0.05f, animatorLayerIndex);
			}
			else
			{
				// Non-lock-on: start from the default dodge state.
				animator.CrossFadeInFixedTime(dodgeStateName, 0.05f, animatorLayerIndex);
			}

			// Clear any pending combo input so dodge always has priority.
			_comboQueued = false;
		}

		private void StartBackstep()
		{
			// Treat backstep as an ability so root motion and movement gating apply.
			_abilityActive = true;

			if (_backstepTriggerHash != 0)
			{
				animator.ResetTrigger(_nextDodgeTriggerHash);
				animator.SetTrigger(_backstepTriggerHash);
			}

			// Clear any pending combo input so evasive actions have priority.
			_comboQueued = false;
		}

		private void StartFirstAttack()
		{
			// Immediately mark ability active so ThirdPersonController stops
			// driving horizontal movement this frame.
			_abilityActive = true;

			// Start the combo chain from the first attack state.
			animator.ResetTrigger(_nextAttackTriggerHash);
			animator.SetTrigger(_attackTriggerHash);
			_comboQueued = false;
		}

		private void StartHeavyAttack()
		{
			// Heavy attack: single, stronger attack, uses its own animation.
			_abilityActive = true;

			if (_heavyAttackTriggerHash != 0)
			{
				animator.ResetTrigger(_nextAttackTriggerHash);
				animator.SetTrigger(_heavyAttackTriggerHash);
			}

			_comboQueued = false;
		}

		private void StartRunningAttack()
		{
			// Running attack: attack while sprinting with move input.
			_abilityActive = true;

			if (_runningAttackTriggerHash != 0)
			{
				animator.ResetTrigger(_nextAttackTriggerHash);
				animator.SetTrigger(_runningAttackTriggerHash);
			}

			_comboQueued = false;
		}

		/// <summary>
		/// Allows limited yaw steering during an attack based on movement input,
		/// similar to how many Souls-like games let you "correct" your facing
		/// part-way through a swing.
		/// </summary>
		private void ApplyAttackSteering(AnimatorStateInfo stateInfo)
		{
			if (!allowAttackSteering) return;
			if (starterInputs == null) return;
			if (Camera.main == null) return;

			Vector2 moveInput = starterInputs.move;
			if (moveInput.sqrMagnitude < 0.01f) return;

			// Use fractional part so we stay in 0-1 even if the
			// Animator's normalizedTime has advanced past 1.
			float normalizedTime = stateInfo.normalizedTime - Mathf.Floor(stateInfo.normalizedTime);
			if (normalizedTime < attackSteeringStartNormalizedTime ||
			    normalizedTime > attackSteeringEndNormalizedTime)
			{
				return;
			}

			// Determine desired facing direction based on camera-relative move input.
			Vector3 inputDirection = new Vector3(moveInput.x, 0f, moveInput.y);
			if (inputDirection.sqrMagnitude < 0.0001f) return;

			inputDirection.Normalize();

			// Match ThirdPersonController's behavior: rotate towards the
			// camera-relative move direction.
			float cameraYaw = Camera.main.transform.eulerAngles.y;
			float desiredYaw = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + cameraYaw;
			float currentYaw = transform.eulerAngles.y;
			float maxStep = attackSteeringTurnSpeed * Time.deltaTime;

			float newYaw = Mathf.MoveTowardsAngle(currentYaw, desiredYaw, maxStep);
			transform.rotation = Quaternion.Euler(0f, newYaw, 0f);
		}

		/// <summary>
		/// While in an attack animation, watch for additional left-clicks
		/// and queue them for the next transition window.
		/// </summary>
		private void HandleComboInput(bool attackPressed)
		{
			if (attackPressed)
			{
				_comboQueued = true;
			}
		}

		/// <summary>
		/// While in a dodge animation, watch for additional dodge presses
		/// and queue them for the chained dodge transition.
		/// </summary>
		private void HandleDodgeComboInput(bool dodgePressed, AnimatorStateInfo stateInfo)
		{
			if (!dodgePressed) return;

			// Only allow queuing a second dodge if the input happens
			// near the end of the current dodge animation. Early
			// presses (right as the dodge starts) are ignored.
			float normalizedTime = stateInfo.normalizedTime - Mathf.Floor(stateInfo.normalizedTime);
			if (normalizedTime < dodgeComboMinPressNormalizedTime) return;

			_dodgeComboQueued = true;
		}

		/// <summary>
		/// While in the Backstep state, allow queued attacks or dodges to
		/// cancel out of the backstep directly into the first attack or a
		/// normal dodge once the clip has reached its cancel windows.
		/// </summary>
		private void HandleBackstepCancelInput(bool dodgePressed, bool attackPressed, AnimatorStateInfo stateInfo)
		{
			// Capture intent while we're still in the backstep state.
			if (attackPressed)
			{
				_attackQueuedDuringDodge = true;
			}
			// Only queue one dodge request per backstep so we can't
			// repeatedly restart the dodge animation while the player
			// holds the dodge key.
			if (dodgePressed && !_backstepDodgeConsumedThisBackstep)
			{
				_backstepDodgeQueued = true;
			}

			// Use fractional part so we stay in 0-1 even if normalizedTime > 1.
			float normalizedTime = stateInfo.normalizedTime - Mathf.Floor(stateInfo.normalizedTime);

			// Highest priority: cancel into attack if requested and window reached.
			if (_attackQueuedDuringDodge && normalizedTime >= backstepAttackCancelNormalizedTime)
			{
				_attackQueuedDuringDodge = false;
				// Request an attack using the normal trigger so the Animator
				// can decide whether to play unarmed Attack or WepAttack based
				// on HasWeapon / other transition logic, instead of forcing the
				// unarmed Attack state here.
				animator.ResetTrigger(_nextAttackTriggerHash);
				animator.SetTrigger(_attackTriggerHash);
				_comboQueued = false;
				return;
			}

			// Otherwise, if a dodge was requested and we've reached the
			// cancel window, immediately start a normal dodge so the
			// latter portion of the backstep is interrupted. This makes
			// backstep -> dodge feel responsive and allows tuning via
			// backstepDodgeCancelNormalizedTime.
			if (_backstepDodgeQueued && !_backstepDodgeConsumedThisBackstep && normalizedTime >= backstepDodgeCancelNormalizedTime)
			{
				_backstepDodgeQueued = false;
				_backstepDodgeConsumedThisBackstep = true;
				_queuedDodgeAfterBackstep = false;
				if (CanStartDodge())
				{
					StartDodge();
				}
			}
		}

		/// <summary>
		/// Consumes queued combo input once we pass the configured
		/// normalized time in the current attack state.
		/// </summary>
		private void TryConsumeComboQueue(
			AnimatorStateInfo stateInfo,
			bool inUnarmedAttack0,
			bool inUnarmedAttack1,
			bool inUnarmedAttack2,
			bool inWeaponAttack0,
			bool inWeaponAttack1,
			bool inWeaponAttack2)
		{
			if (!_comboQueued) return;

			// Only trigger a combo step if we're fully in this state
			// (not in transition) and past the timing threshold.
			if (animator.IsInTransition(animatorLayerIndex)) return;
			float normalizedTime = stateInfo.normalizedTime - Mathf.Floor(stateInfo.normalizedTime);

			// Unarmed combo: use shared threshold for Attack -> Attack 1 and Attack 1 -> Attack 2.
			if (inUnarmedAttack0 || inUnarmedAttack1)
			{
				if (normalizedTime < comboTransitionNormalizedTime) return;

				// Attack -> Attack 1, or Attack 1 -> Attack 2
				animator.SetTrigger(_nextAttackTriggerHash);
				_comboQueued = false;
				return;
			}

			// Weapon combo: use per-step thresholds so we line up with
			// the requested exit times (0.45, 0.55) while still giving
			// the player a small input window beforehand.
			if (inWeaponAttack0)
			{
				if (normalizedTime < weaponComboTransition0NormalizedTime) return;

				// WepAttack -> WepAttack 1
				animator.SetTrigger(_nextAttackTriggerHash);
				_comboQueued = false;
				return;
			}

			if (inWeaponAttack1)
			{
				if (normalizedTime < weaponComboTransition1NormalizedTime) return;

				// WepAttack 1 -> WepAttack 2
				animator.SetTrigger(_nextAttackTriggerHash);
				_comboQueued = false;
				return;
			}

			// Final attacks (Attack 2 / WepAttack 2): consume the queued
			// input so we don't carry it into the next chain.
			if (inUnarmedAttack2 || inWeaponAttack2)
			{
				_comboQueued = false;
			}
		}

		/// <summary>
		/// Consumes queued dodge input once we pass the configured
		/// normalized time in the current dodge state, then fires the
		/// NextDodge trigger so the Animator can transition between
		/// Dodge and Dodge 1.
		/// </summary>
		private void TryConsumeDodgeComboQueue(AnimatorStateInfo stateInfo, bool inDodge0, bool inDodge1)
		{
			if (!_dodgeComboQueued) return;
			if (_nextDodgeTriggerHash == 0) return;

			// Only trigger a chained dodge if we're fully in this state
			// (not in transition) and past the timing threshold.
			if (animator.IsInTransition(animatorLayerIndex)) return;
			float normalizedTime = stateInfo.normalizedTime - Mathf.Floor(stateInfo.normalizedTime);
			if (normalizedTime < dodgeComboTransitionNormalizedTime) return;

			if (inDodge0 || inDodge1)
			{
				animator.SetTrigger(_nextDodgeTriggerHash);
				_dodgeComboQueued = false;
			}
		}
	}
}
