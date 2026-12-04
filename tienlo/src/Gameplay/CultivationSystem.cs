using Godot;
using System;
using TienLo.Core;

namespace TienLo.Gameplay;

/// <summary>
/// Manages player EXP/Level progression and Cultivation (Tu Vi) / Realm breakthroughs.
/// </summary>
public partial class CultivationSystem : Node
{
    [Signal] public delegate void ExpChangedEventHandler(int currentExp, int expToNextLevel, int level);
    [Signal] public delegate void TuViChangedEventHandler(int currentTuVi, int requiredTuVi);
    [Signal] public delegate void RealmBreakthroughEventHandler(string newRealmName, int realmIndex);

    public int Level { get; private set; } = 1;
    public int Exp { get; private set; }
    public int ExpToNextLevel => 50 + (Level - 1) * 35;

    public int CurrentRealmIndex { get; private set; }
    public int TuVi { get; private set; }

    public RealmData CurrentRealm
    {
        get
        {
            var realms = DataLoader.Instance?.Realms;
            if (realms != null && CurrentRealmIndex < realms.Count)
                return realms[CurrentRealmIndex];

            return new RealmData
            {
                Id = "pham_nhan",
                Name = "Phàm Nhân",
                MaxLevel = 5,
                TuViRequired = 100
            };
        }
    }

    public bool CanBreakthrough
    {
        get
        {
            var realms = DataLoader.Instance?.Realms;
            if (realms == null || CurrentRealmIndex >= realms.Count - 1)
                return false;

            return TuVi >= CurrentRealm.TuViRequired;
        }
    }

    public int TotalBonusHp => CurrentRealm.HpBonus + (Level - 1) * 10;
    public int TotalBonusAttack => CurrentRealm.AttackBonus + (Level - 1) * 2;
    public float TotalBonusSpeed => CurrentRealm.SpeedBonus;

    public void AddExp(int amount)
    {
        if (amount <= 0) return;

        int maxLevel = CurrentRealm.MaxLevel;
        if (Level >= maxLevel)
        {
            // Cap EXP at realm limit until breakthrough
            Exp = Math.Min(Exp + amount, ExpToNextLevel);
            EmitSignal(SignalName.ExpChanged, Exp, ExpToNextLevel, Level);
            return;
        }

        Exp += amount;
        while (Exp >= ExpToNextLevel && Level < maxLevel)
        {
            Exp -= ExpToNextLevel;
            Level++;
            GD.Print($"[Cultivation] Lên cấp {Level}!");
        }

        EmitSignal(SignalName.ExpChanged, Exp, ExpToNextLevel, Level);
    }

    public void AddTuVi(int amount)
    {
        if (amount <= 0) return;
        TuVi += amount;
        EmitSignal(SignalName.TuViChanged, TuVi, CurrentRealm.TuViRequired);
    }

    public bool TryBreakthrough()
    {
        if (!CanBreakthrough) return false;

        TuVi -= CurrentRealm.TuViRequired;
        CurrentRealmIndex++;

        GD.Print($"[Cultivation] Đột phá thành công! Cảnh giới mới: {CurrentRealm.Name}");
        EmitSignal(SignalName.RealmBreakthrough, CurrentRealm.Name, CurrentRealmIndex);
        EmitSignal(SignalName.TuViChanged, TuVi, CurrentRealm.TuViRequired);
        EmitSignal(SignalName.ExpChanged, Exp, ExpToNextLevel, Level);
        return true;
    }

    public void LoadState(int level, int exp, int realmIndex, int tuVi)
    {
        Level = Math.Max(1, level);
        Exp = Math.Max(0, exp);
        CurrentRealmIndex = Math.Max(0, realmIndex);
        TuVi = Math.Max(0, tuVi);
        EmitSignal(SignalName.ExpChanged, Exp, ExpToNextLevel, Level);
        EmitSignal(SignalName.TuViChanged, TuVi, CurrentRealm.TuViRequired);
    }
}
