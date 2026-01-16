using UnityEngine;

/// <summary>
/// Turns the modular body-part meshes on/off based on what armor is equipped.
/// Ensures arms are never visible without a torso.
/// </summary>
[DisallowMultipleComponent]
public class ArmorVisualController : MonoBehaviour
{
    [Header("Renderers")]
    [Tooltip("Renderer for the legs mesh.")]
    public Renderer legsRenderer;

    [Tooltip("Renderer for the torso/chest mesh.")]
    public Renderer torsoRenderer;

    [Tooltip("Renderer for the left arm mesh.")]
    public Renderer leftArmRenderer;

    [Tooltip("Renderer for the right arm mesh.")]
    public Renderer rightArmRenderer;

    [Header("References")]
    [SerializeField] private EquipmentManager equipmentManager;

    private void Reset()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponentInParent<EquipmentManager>();
        }
    }

    private void Awake()
    {
        if (equipmentManager == null)
        {
            equipmentManager = GetComponentInParent<EquipmentManager>();
        }

        if (equipmentManager != null)
        {
            equipmentManager.OnArmorChanged += RefreshFromEquipment;
        }

        // Initialize once in case equipment is already set up.
        RefreshFromEquipment();
    }

    private void OnDestroy()
    {
        if (equipmentManager != null)
        {
            equipmentManager.OnArmorChanged -= RefreshFromEquipment;
        }
    }

    /// <summary>
    /// Called by EquipmentManager when armor changes.
    /// </summary>
    public void RefreshFromEquipment()
    {
        if (equipmentManager == null)
        {
            // Fallback: if no equipment manager, just leave renderers as they are.
            return;
        }

        bool hasLegs = equipmentManager.EquippedLegs != null;
        bool hasTorso = equipmentManager.EquippedTorso != null;
        bool hasLeftArm = hasTorso && equipmentManager.EquippedLeftArm != null;
        bool hasRightArm = hasTorso && equipmentManager.EquippedRightArm != null;

        SetRendererEnabled(legsRenderer, hasLegs);
        SetRendererEnabled(torsoRenderer, hasTorso);
        SetRendererEnabled(leftArmRenderer, hasLeftArm);
        SetRendererEnabled(rightArmRenderer, hasRightArm);
    }

    private static void SetRendererEnabled(Renderer renderer, bool enabled)
    {
        if (renderer != null)
        {
            renderer.enabled = enabled;
        }
    }
}
