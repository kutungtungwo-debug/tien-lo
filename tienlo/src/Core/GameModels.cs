using System.Text.Json.Serialization;

namespace TienLo.Core;

public sealed class RealmData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("maxLevel")]
    public int MaxLevel { get; set; }

    [JsonPropertyName("tuViRequired")]
    public int TuViRequired { get; set; }

    [JsonPropertyName("hpBonus")]
    public int HpBonus { get; set; }

    [JsonPropertyName("attackBonus")]
    public int AttackBonus { get; set; }

    [JsonPropertyName("speedBonus")]
    public float SpeedBonus { get; set; }
}

public sealed class ItemData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("tuViGain")]
    public int TuViGain { get; set; }

    [JsonPropertyName("rarity")]
    public string Rarity { get; set; } = "common";
}

public sealed class EnemyData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("maxHp")]
    public int MaxHp { get; set; }

    [JsonPropertyName("speed")]
    public float Speed { get; set; }

    [JsonPropertyName("damage")]
    public int Damage { get; set; }

    [JsonPropertyName("attackRange")]
    public float AttackRange { get; set; }

    [JsonPropertyName("detectRange")]
    public float DetectRange { get; set; }

    [JsonPropertyName("expReward")]
    public int ExpReward { get; set; }

    [JsonPropertyName("dropItemId")]
    public string DropItemId { get; set; } = string.Empty;

    [JsonPropertyName("dropChance")]
    public float DropChance { get; set; }

    [JsonPropertyName("isRanged")]
    public bool IsRanged { get; set; }

    [JsonPropertyName("isBoss")]
    public bool IsBoss { get; set; }
}

/// <summary>
/// Hero skin definition loaded from assets/data/heroes.json.
/// </summary>
public sealed class HeroData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("gender")]
    public string Gender { get; set; } = "nam";

    [JsonPropertyName("file")]
    public string File { get; set; } = string.Empty;
}

/// <summary>
/// Stores the player's chosen character name, sect, and cultivation path from CharacterSelect.
/// </summary>
public static class PlayerBuildConfig
{
    public static string DaoHao { get; set; } = "Lâm Phong";
    public static string Gender { get; set; } = "nam";
    public static string HeroName { get; set; } = "Tiên Đạo #01";
    public static string HeroSpritePath { get; set; } = "res://assets/sprites/heroes/hero-tp-01.png";
    public static int SectIndex { get; set; }
    public static string SectName { get; set; } = "Thanh Vân Kiếm Tông";
    public static string PathName { get; set; } = "Kiếm Tu";

    public static string WeaponIconPath => SectIndex switch
    {
        1 => "res://assets/ui/gear-thiet-thuong.png",
        2 => "res://assets/ui/gear-ba-tieu-phien.png",
        _ => "res://assets/ui/gear-thanh-van-kiem.png",
    };

    public static int BonusHp { get; set; }
    public static int BonusAttack { get; set; }
    public static float BonusSpeed { get; set; }
    public static float AttackCooldownMultiplier { get; set; } = 1.0f;
    public static int BonusPierce { get; set; }
    public static float TuViGainMultiplier { get; set; } = 1.0f;
    public static SaveData? PendingLoadSave { get; set; }

    public static (string S1Name, string S1Icon, string S1Vfx, string S2Name, string S2Icon, string S2Vfx, string UltName, string UltVfx) GetSectSkills()
    {
        return SectIndex switch
        {
            1 => (
                "Lôi Đình [1]", "res://assets/ui/icon-bolt.png", "res://assets/sprites/skills/vfx-loi-dinh.png",
                "Hàn Băng [2]", "res://assets/ui/icon-ice.png", "res://assets/sprites/skills/vfx-han-bang-vuc.png",
                "Thiên Kiếp [Q]", "res://assets/sprites/skills/vfx-loi-dinh.png"
            ),
            2 => (
                "Hỏa Long [1]", "res://assets/ui/icon-fire.png", "res://assets/sprites/skills/vfx-hoa-long.png",
                "Hồi Xuân [2]", "res://assets/ui/icon-heal.png", "res://assets/sprites/skills/vfx-liet-hoa-tran.png",
                "Viêm Dương [Q]", "res://assets/sprites/skills/vfx-hoa-cau.png"
            ),
            _ => (
                "Kiếm Khí [1]", "res://assets/ui/icon-slash.png", "res://assets/sprites/skills/vfx-kiem-khi.png",
                "Cuồng Phong [2]", "res://assets/ui/icon-wind.png", "res://assets/sprites/skills/vfx-cuong-phong.png",
                "Vạn Kiếm [Q]", "res://assets/sprites/skills/vfx-kim-quang-tram.png"
            ),
        };
    }
}
