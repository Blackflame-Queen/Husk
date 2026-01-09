using UnityEngine;

/// <summary>
/// Receives footstep AnimationEvents (OnFootstep) on enemy animations
/// and plays footstep sounds. Attach this to the same GameObject that
/// has the enemy Animator.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EnemyFootsteps : MonoBehaviour
{
    [Tooltip("Clips to randomly pick from for each footstep.")]
    public AudioClip[] FootstepClips;

    [Range(0f, 1f)]
    [Tooltip("Volume for enemy footstep sounds.")]
    public float Volume = 0.5f;

    /// <summary>
    /// Called from AnimationEvents named "OnFootstep" on walk/run clips.
    /// </summary>
    /// <param name="animationEvent">Animation event data from the clip.</param>
    private void OnFootstep(AnimationEvent animationEvent)
    {
        // Only play for the dominant clip to avoid double sounds in blends.
        if (animationEvent.animatorClipInfo.weight < 0.5f)
            return;

        if (FootstepClips == null || FootstepClips.Length == 0)
            return;

        int index = Random.Range(0, FootstepClips.Length);
        if (index < 0 || index >= FootstepClips.Length)
            return;

        Vector3 pos = transform.position;
        AudioSource.PlayClipAtPoint(FootstepClips[index], pos, Volume);
    }
}
