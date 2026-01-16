using UnityEngine;

/// <summary>
/// Base item definition for inventory/equipment.
/// </summary>
public abstract class Item : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique ID for saves or lookups. Not enforced here but recommended.")]
    public string itemId;

    [Tooltip("Display name shown in UI.")]
    public string displayName;

    [Tooltip("Optional icon for UI.")]
    public Sprite icon;

    [TextArea]
    [Tooltip("Optional description for tooltips.")]
    public string description;

    [Header("Stacking")]
    [Tooltip("If true, multiple copies of this item can stack in a single inventory slot.")]
    public bool stackable = false;
}
