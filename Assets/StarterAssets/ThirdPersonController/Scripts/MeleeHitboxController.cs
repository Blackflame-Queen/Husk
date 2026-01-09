using UnityEngine;

/// <summary>
/// Enables/disables one or more Hitbox components, typically driven by
/// animation events on attack animations.
/// Attach this to the player root and assign all hand/foot Hitbox
/// components used by your basic attacks.
/// </summary>
[DisallowMultipleComponent]
public class MeleeHitboxController : MonoBehaviour
{
    [Tooltip("All hitboxes to enable during the active frames of an attack.")]
    public Hitbox[] hitboxes;

    /// <summary>
    /// Called from an Animation Event at the moment the strike should become active.
    /// </summary>
    public void EnableHitboxes()
    {
        if (hitboxes == null) return;
        foreach (var hb in hitboxes)
        {
            if (hb == null) continue;
            hb.Activate();
        }
    }

    /// <summary>
    /// Called from an Animation Event when the strike should stop dealing damage.
    /// </summary>
    public void DisableHitboxes()
    {
        if (hitboxes == null) return;
        foreach (var hb in hitboxes)
        {
            if (hb == null) continue;
            hb.Deactivate();
        }
    }
}
