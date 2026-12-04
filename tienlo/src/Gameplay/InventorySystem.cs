using Godot;
using System.Collections.Generic;
using TienLo.Core;

namespace TienLo.Gameplay;

/// <summary>
/// Stores collected cultivation materials (herbs, monster cores) and refines them into Tu Vi.
/// </summary>
public partial class InventorySystem : Node
{
    [Signal] public delegate void InventoryChangedEventHandler();

    private readonly Dictionary<string, int> _items = new();

    public IReadOnlyDictionary<string, int> Items => _items;

    public void AddItem(string itemId, int count = 1)
    {
        if (string.IsNullOrEmpty(itemId) || count <= 0) return;

        _items[itemId] = _items.GetValueOrDefault(itemId) + count;
        EmitSignal(SignalName.InventoryChanged);
    }

    public int GetCount(string itemId) => _items.GetValueOrDefault(itemId);

    public bool RefineMaterialForTuVi(string itemId, CultivationSystem cultivation, int count = 1)
    {
        if (cultivation == null || count <= 0) return false;
        if (GetCount(itemId) < count) return false;
        if (DataLoader.Instance == null || !DataLoader.Instance.Items.TryGetValue(itemId, out var itemData))
            return false;

        _items[itemId] -= count;
        if (_items[itemId] <= 0)
            _items.Remove(itemId);

        int gained = Mathf.RoundToInt(itemData.TuViGain * count * PlayerBuildConfig.TuViGainMultiplier);
        cultivation.AddTuVi(gained);
        EmitSignal(SignalName.InventoryChanged);
        GD.Print($"[Inventory] Luyện hóa {count}x {itemData.Name} (+{gained} Tu Vi)");
        return true;
    }

    /// <summary>
    /// Refines all available materials in the bag at once (handy for a quick hotkey).
    /// </summary>
    public int RefineAll(CultivationSystem cultivation)
    {
        if (cultivation == null) return 0;

        int totalGained = 0;
        var keys = new List<string>(_items.Keys);
        foreach (string itemId in keys)
        {
            int qty = _items[itemId];
            if (DataLoader.Instance != null && DataLoader.Instance.Items.TryGetValue(itemId, out var itemData))
            {
                totalGained += Mathf.RoundToInt(itemData.TuViGain * qty * PlayerBuildConfig.TuViGainMultiplier);
                _items.Remove(itemId);
            }
        }

        if (totalGained > 0)
        {
            cultivation.AddTuVi(totalGained);
            EmitSignal(SignalName.InventoryChanged);
            GD.Print($"[Inventory] Luyện hóa toàn bộ vật liệu: +{totalGained} Tu Vi");
        }

        return totalGained;
    }
}
