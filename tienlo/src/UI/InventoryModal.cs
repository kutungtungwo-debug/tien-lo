using Godot;
using System.Collections.Generic;
using TienLo.Core;
using TienLo.Gameplay;

namespace TienLo.UI;

/// <summary>
/// Full Xianxia Inventory & Character Sheet modal: Left tabs, Center Character preview & stats,
/// Right 5x6 item grid with selection details and Refine (Luyện hóa) actions.
/// </summary>
public partial class InventoryModal : Control
{
    private const int GridSlots = 30;

    private Label _daoHaoLabel = null!;
    private Label _realmLabel = null!;
    private Label _powerLabel = null!;
    private Label _statsLeftLabel = null!;
    private Label _statsRightLabel = null!;
    private AnimatedSprite2D _charPreview = null!;

    private GridContainer _itemGrid = null!;
    private Label _itemDetailLabel = null!;
    private Label _slotCountLabel = null!;
    private Label _bagHeaderLabel = null!;
    private Button _refineOneBtn = null!;
    private Button _refineAllBtn = null!;

    private PlayerController? _player;
    private string _selectedItemId = string.Empty;
    private string _filter = "all"; // "all" | "herb" | "core" | "fashion"

    private readonly List<Button> _slotButtons = new();

    public override void _Ready()
    {
        _daoHaoLabel = GetNode<Label>("Window/MainHBox/CenterPanel/VBox/Header/DaoHaoLabel");
        _realmLabel = GetNode<Label>("Window/MainHBox/CenterPanel/VBox/StageRow/StageBox/RealmLabel");
        _powerLabel = GetNode<Label>("Window/MainHBox/CenterPanel/VBox/PowerRow/PowerLabel");
        _statsLeftLabel = GetNode<Label>("Window/MainHBox/CenterPanel/VBox/StatsHBox/LeftStats");
        _statsRightLabel = GetNode<Label>("Window/MainHBox/CenterPanel/VBox/StatsHBox/RightStats");
        _charPreview = GetNode<AnimatedSprite2D>("Window/MainHBox/CenterPanel/VBox/StageRow/StageBox/PreviewRoot/CharPreview");

        _itemGrid = GetNode<GridContainer>("Window/MainHBox/RightPanel/VBox/Scroll/ItemGrid");
        _bagHeaderLabel = GetNode<Label>("Window/MainHBox/RightPanel/VBox/FilterBar/BagHeader");
        _itemDetailLabel = GetNode<Label>("Window/MainHBox/RightPanel/VBox/DetailLabel");
        _slotCountLabel = GetNode<Label>("Window/MainHBox/RightPanel/VBox/BottomBar/SlotCountLabel");
        _refineOneBtn = GetNode<Button>("Window/MainHBox/RightPanel/VBox/BottomBar/RefineOneBtn");
        _refineAllBtn = GetNode<Button>("Window/MainHBox/RightPanel/VBox/BottomBar/RefineAllBtn");

        GetNode<Button>("Window/CloseBtn").Pressed += () => Visible = false;
        GetNode<Button>("Window/MainHBox/LeftTabs/TabBag").Pressed += () => SetFilter("all");
        GetNode<Button>("Window/MainHBox/LeftTabs/TabHerb").Pressed += () => SetFilter("herb");
        GetNode<Button>("Window/MainHBox/LeftTabs/TabCore").Pressed += () => SetFilter("core");
        GetNode<Button>("Window/MainHBox/LeftTabs/TabRefine").Pressed += () => _player?.TriggerRefineAll();
        GetNode<Button>("Window/MainHBox/LeftTabs/TabFashion").Pressed += () => SetFilter("fashion");

        _refineOneBtn.Pressed += OnRefineOnePressed;
        _refineAllBtn.Pressed += () => _player?.TriggerRefineAll();

        BuildEmptyGrid();
        Visible = false;
    }

    public void BindPlayer(PlayerController player)
    {
        _player = player;
        if (_player.Inventory != null)
            _player.Inventory.InventoryChanged += RefreshAll;
        if (_player.Cultivation != null)
        {
            _player.Cultivation.ExpChanged += (_, _, _) => RefreshStats();
            _player.Cultivation.RealmBreakthrough += (_, _) => RefreshStats();
        }
        _player.HpChanged += (_, _) => RefreshStats();
        RefreshAll();
    }

    public void Toggle()
    {
        Visible = !Visible;
        if (Visible)
            RefreshAll();
    }

    private void SetFilter(string filter)
    {
        _filter = filter;
        RefreshGrid();
    }

    private void BuildEmptyGrid()
    {
        _slotButtons.Clear();
        foreach (Node child in _itemGrid.GetChildren())
            child.QueueFree();

        var frameTex = GD.Load<Texture2D>("res://assets/ui/ui-frame-thin.png");
        StyleBox slotStyle = frameTex != null
            ? new StyleBoxTexture
            {
                Texture = frameTex,
                TextureMarginLeft = 6,
                TextureMarginTop = 6,
                TextureMarginRight = 6,
                TextureMarginBottom = 6,
                ModulateColor = new Color(0.75f, 0.7f, 0.95f, 1f)
            }
            : new StyleBoxFlat
            {
                BgColor = new Color(0.11f, 0.09f, 0.19f, 0.95f),
                BorderColor = new Color(0.35f, 0.28f, 0.52f, 1f),
                BorderWidthLeft = 2,
                BorderWidthTop = 2,
                BorderWidthRight = 2,
                BorderWidthBottom = 2
            };

        for (int i = 0; i < GridSlots; i++)
        {
            var btn = new Button
            {
                CustomMinimumSize = new Vector2(58, 58),
                FocusMode = FocusModeEnum.None,
                IconAlignment = HorizontalAlignment.Center,
                ExpandIcon = true
            };
            btn.AddThemeStyleboxOverride("normal", slotStyle);
            btn.AddThemeStyleboxOverride("hover", slotStyle);
            btn.AddThemeStyleboxOverride("pressed", slotStyle);

            var qtyLbl = new Label
            {
                Name = "Qty",
                AnchorsPreset = (int)LayoutPreset.BottomRight,
                OffsetLeft = -40,
                OffsetTop = -20,
                OffsetRight = -4,
                OffsetBottom = -2,
                HorizontalAlignment = HorizontalAlignment.Right,
                Text = ""
            };
            qtyLbl.AddThemeFontSizeOverride("font_size", 11);
            qtyLbl.AddThemeColorOverride("font_color", new Color(1f, 0.9f, 0.45f));
            btn.AddChild(qtyLbl);

            _itemGrid.AddChild(btn);
            _slotButtons.Add(btn);
        }
    }

    public void RefreshAll()
    {
        RefreshCharacterPreview();
        RefreshStats();
        RefreshGrid();
    }

    private void RefreshCharacterPreview()
    {
        _daoHaoLabel.Text = $"{PlayerBuildConfig.DaoHao} · {PlayerBuildConfig.SectName}";
        _charPreview.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _charPreview.Scale = new Vector2(2.0f, 2.0f);
        _charPreview.SpriteFrames = SpriteSheetHelper.BuildTeacherHeroSpriteFrames(PlayerBuildConfig.HeroSpritePath);
        _charPreview.Play("idle");

        var weaponIcon = GetNodeOrNull<TextureRect>("Window/MainHBox/CenterPanel/VBox/StageRow/LeftEquipCol/SlotWeapon/Icon");
        if (weaponIcon != null)
            weaponIcon.Texture = GD.Load<Texture2D>(PlayerBuildConfig.WeaponIconPath);
    }

    private void RefreshStats()
    {
        if (_player == null) return;

        string realmName = _player.Cultivation?.CurrentRealm.Name ?? "Phàm Nhân";
        int level = _player.Cultivation?.Level ?? 1;
        _realmLabel.Text = $"{realmName} · Cấp {level}";
        _powerLabel.Text = $"Lực Chiến: {_player.CombatPower}";

        _statsLeftLabel.Text =
            $"Sinh lực: {_player.CurrentHp}/{_player.MaxHp}\n" +
            $"Công kích: {_player.CurrentAttack}\n" +
            $"Tốc độ: {(int)_player.CurrentSpeed}";

        _statsRightLabel.Text =
            $"Thể loại: {PlayerBuildConfig.PathName}\n" +
            $"Xuyên thấu: {1 + PlayerBuildConfig.BonusPierce}\n" +
            $"Luyện hóa: {Mathf.RoundToInt(PlayerBuildConfig.TuViGainMultiplier * 100)}%";
    }

    private void RefreshGrid()
    {
        if (_filter == "fashion")
        {
            RefreshFashionGrid();
            return;
        }

        _bagHeaderLabel.Text = "Túi Vật Liệu (Bộ 1)";
        _refineOneBtn.Visible = true;
        _refineAllBtn.Visible = true;

        if (_player?.Inventory == null) return;

        var filtered = new List<KeyValuePair<string, int>>();
        foreach (var kv in _player.Inventory.Items)
        {
            if (_filter == "herb" && !kv.Key.Contains("linh_thao")) continue;
            if (_filter == "core" && !kv.Key.Contains("yeu_dan") && kv.Key != "boss_core") continue;
            filtered.Add(kv);
        }

        _slotCountLabel.Text = $"{filtered.Count}/{GridSlots}";

        var herbTex = GD.Load<Texture2D>("res://assets/sprites/pickup-linh-thao.png");
        var coreTex = GD.Load<Texture2D>("res://assets/sprites/pickup-hoa-tinh-thach.png");

        for (int i = 0; i < _slotButtons.Count; i++)
        {
            Button btn = _slotButtons[i];
            Label qtyLbl = btn.GetNode<Label>("Qty");

            // Clear old connections by creating a clean lambda via metadata
            if (i < filtered.Count)
            {
                string itemId = filtered[i].Key;
                int qty = filtered[i].Value;

                btn.Icon = itemId.Contains("linh_thao") ? herbTex : coreTex;
                qtyLbl.Text = $"x{qty}";
                btn.Disabled = false;
                btn.SetMeta("item_id", itemId);
                btn.SetMeta("fashion_idx", -1);
                WireSlotClick(btn);
            }
            else
            {
                btn.Icon = null;
                qtyLbl.Text = "";
                btn.Disabled = true;
                btn.SetMeta("item_id", "");
                btn.SetMeta("fashion_idx", -1);
            }
        }

        UpdateSelectionDetail();
    }

    private void RefreshFashionGrid()
    {
        _bagHeaderLabel.Text = "Thời Trang (24 Bộ Trang Phục)";
        _refineOneBtn.Visible = false;
        _refineAllBtn.Visible = false;

        var heroes = DataLoader.Instance?.Heroes ?? new List<HeroData>();
        _slotCountLabel.Text = $"{heroes.Count}/{GridSlots}";

        for (int i = 0; i < _slotButtons.Count; i++)
        {
            Button btn = _slotButtons[i];
            Label qtyLbl = btn.GetNode<Label>("Qty");

            if (i < heroes.Count)
            {
                var h = heroes[i];
                var tex = GD.Load<Texture2D>(h.File);
                if (tex != null)
                {
                    int fh = tex.GetHeight();
                    btn.Icon = new AtlasTexture { Atlas = tex, Region = new Rect2(0, 0, fh, fh) };
                }
                qtyLbl.Text = h.File == PlayerBuildConfig.HeroSpritePath ? "Đang mặc" : "";
                btn.Disabled = false;
                btn.SetMeta("item_id", "");
                btn.SetMeta("fashion_idx", i);
                WireSlotClick(btn);
            }
            else
            {
                btn.Icon = null;
                qtyLbl.Text = "";
                btn.Disabled = true;
                btn.SetMeta("fashion_idx", -1);
            }
        }

        _itemDetailLabel.Text = $"Đang mặc: {PlayerBuildConfig.HeroName}. Bấm vào ô bất kỳ để thay trang phục ngay!";
    }

    private void WireSlotClick(Button btn)
    {
        if (btn.HasMeta("wired")) return;
        btn.SetMeta("wired", true);
        btn.Pressed += () =>
        {
            int fashionIdx = btn.HasMeta("fashion_idx") ? btn.GetMeta("fashion_idx").AsInt32() : -1;
            if (fashionIdx >= 0 && DataLoader.Instance != null && fashionIdx < DataLoader.Instance.Heroes.Count)
            {
                var h = DataLoader.Instance.Heroes[fashionIdx];
                _player?.ChangeOutfit(h.Name, h.File);
                RefreshCharacterPreview();
                RefreshFashionGrid();
                return;
            }

            string id = btn.GetMeta("item_id").AsString();
            if (!string.IsNullOrEmpty(id))
            {
                _selectedItemId = id;
                UpdateSelectionDetail();
            }
        };
    }

    private void UpdateSelectionDetail()
    {
        if (string.IsNullOrEmpty(_selectedItemId) ||
            _player?.Inventory == null ||
            _player.Inventory.GetCount(_selectedItemId) <= 0)
        {
            _selectedItemId = string.Empty;
            _itemDetailLabel.Text = "Chọn một vật liệu trong túi để xem chi tiết và luyện hóa.";
            _refineOneBtn.Disabled = true;
            return;
        }

        _refineOneBtn.Disabled = false;
        if (DataLoader.Instance != null && DataLoader.Instance.Items.TryGetValue(_selectedItemId, out var data))
        {
            int gain = Mathf.RoundToInt(data.TuViGain * PlayerBuildConfig.TuViGainMultiplier);
            _itemDetailLabel.Text = $"{data.Name} (x{_player.Inventory.GetCount(_selectedItemId)}): {data.Description} [+{gain} Tu Vi]";
        }
        else
        {
            _itemDetailLabel.Text = _selectedItemId;
        }
    }

    private void OnRefineOnePressed()
    {
        if (_player?.Inventory == null || _player.Cultivation == null) return;
        if (string.IsNullOrEmpty(_selectedItemId)) return;

        _player.Inventory.RefineMaterialForTuVi(_selectedItemId, _player.Cultivation, 1);
    }
}
