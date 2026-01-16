using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple inventory component that stores Item references.
/// Does not handle UI; higher-level systems drive what gets equipped.
/// </summary>
[DisallowMultipleComponent]
public class Inventory : MonoBehaviour
{
    [Header("Starting Items")]
    [Tooltip("Items the player begins the game with.")]
    public List<Item> startingItems = new List<Item>();

    private readonly List<Item> _items = new List<Item>();

    /// <summary>
    /// Read-only view of current inventory contents.
    /// </summary>
    public IReadOnlyList<Item> Items => _items;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        _items.Clear();

        if (startingItems != null)
        {
            foreach (var item in startingItems)
            {
                if (item != null)
                {
                    _items.Add(item);
                }
            }
        }
    }

    public bool ContainsItem(Item item)
    {
        if (item == null) return false;
        return _items.Contains(item);
    }

    public void AddItem(Item item)
    {
        if (item == null) return;
        _items.Add(item);
        OnInventoryChanged?.Invoke();
    }

    public bool RemoveItem(Item item)
    {
        if (item == null) return false;
        bool removed = _items.Remove(item);
        if (removed)
        {
            OnInventoryChanged?.Invoke();
        }
        return removed;
    }

    /// <summary>
    /// Enumerate all items of a specific subclass type.
    /// </summary>
    public IEnumerable<T> GetItemsOfType<T>() where T : Item
    {
        foreach (var item in _items)
        {
            if (item is T typed)
            {
                yield return typed;
            }
        }
    }
}
