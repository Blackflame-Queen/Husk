using UnityEngine;

/// <summary>
/// Bridges Animator root motion to a CharacterController by applying Animator.deltaPosition
/// (and optionally Animator.deltaRotation) via CharacterController.Move().
/// 
/// Attach this to the same GameObject that has the Animator and CharacterController (usually the player root).
/// Root motion must be enabled on the Animator (animator.applyRootMotion = true) for this to do anything.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(CharacterController))]
public class CharacterControllerRootMotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private CharacterController characterController;

    [Header("Options")]
    [Tooltip("If false, root motion will not affect vertical movement (Y). Typically you want gravity/jumps to control Y.")]
    public bool applyVerticalRootMotion = false;

    [Tooltip("If true, applies Animator.deltaRotation to the transform.")]
    public bool applyRotation = true;

    private void Reset()
    {
        animator = GetComponent<Animator>();
        characterController = GetComponent<CharacterController>();
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
    }

    private void OnAnimatorMove()
    {
        if (animator == null || characterController == null) return;
        if (!animator.applyRootMotion) return;

        Vector3 delta = animator.deltaPosition;
        if (!applyVerticalRootMotion) delta.y = 0f;

        // Apply movement with collision.
        characterController.Move(delta);

        if (applyRotation)
        {
            transform.rotation *= animator.deltaRotation;
        }
    }
}
