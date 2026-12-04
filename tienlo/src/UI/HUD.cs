using Godot;
using System.Text;
using TienLo.Core;
using TienLo.Gameplay;

namespace TienLo.UI;

/// <summary>
/// Full cultivation HUD: Avatar & Realm, 4 stat bars (HP, Mana, Rage, Tu Vi),
/// Quest/Elite progress, Minimap, toggleable Material Bag, and bottom skill buttons.
/// </summary>
public partial class HUD : CanvasLayer
{
	private TextureRect _avatarRect = null!;
	private Label _realmLabel = null!;
	private Label _nameLabel = null!;
	private Label _powerLabel = null!;

	private ProgressBar _hpBar = null!;
	private Label _hpValueLabel = null!;
	private ProgressBar _manaBar = null!;
	private Label _manaValueLabel = null!;
	private ProgressBar _rageBar = null!;
	private Label _rageValueLabel = null!;
	private ProgressBar _tuViBar = null!;
	private Label _tuViValueLabel = null!;

	private Label _eliteProgressLabel = null!;
	private Label _breakthroughHint = null!;
	private Label _mapLabel = null!;
	private Label _inventoryLabel = null!;
	private PanelContainer _inventoryPanel = null!;
	private InventoryModal _inventoryModal = null!;
	private Button _autoAttackButton = null!;
	private Button _skill1Button = null!;
	private Button _skill2Button = null!;
	private Button _shieldButton = null!;
	private Button _ultimateButton = null!;
	private Button _breakthroughButton = null!;
	private Label _toastLabel = null!;
	private PanelContainer _gameOverPanel = null!;

	private PlayerController? _player;
	private float _toastTimer;

	public override void _Ready()
	{
		_avatarRect = GetNode<TextureRect>("TopLeftCard/HBox/AvatarBox/VBox/AvatarRect");
		_realmLabel = GetNode<Label>("TopLeftCard/HBox/AvatarBox/VBox/RealmLabel");
		_nameLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/HeaderRow/NameLabel");
		_powerLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/HeaderRow/PowerLabel");

		_hpBar = GetNode<ProgressBar>("TopLeftCard/HBox/StatsVBox/HpBar");
		_hpValueLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/HpBar/HpValue");
		_manaBar = GetNode<ProgressBar>("TopLeftCard/HBox/StatsVBox/ManaBar");
		_manaValueLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/ManaBar/ManaValue");
		_rageBar = GetNode<ProgressBar>("TopLeftCard/HBox/StatsVBox/RageBar");
		_rageValueLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/RageBar/RageValue");
		_tuViBar = GetNode<ProgressBar>("TopLeftCard/HBox/StatsVBox/TuViBar");
		_tuViValueLabel = GetNode<Label>("TopLeftCard/HBox/StatsVBox/TuViBar/TuViValue");

		_eliteProgressLabel = GetNode<Label>("QuestPanel/VBox/EliteProgressLabel");
		_breakthroughHint = GetNode<Label>("QuestPanel/VBox/BreakthroughHint");
		_mapLabel = GetNode<Label>("TopRightCard/VBox/MapLabel");
		_inventoryPanel = GetNode<PanelContainer>("InventoryPanel");
		_inventoryLabel = GetNode<Label>("InventoryPanel/VBox/InventoryLabel");
		_inventoryModal = GetNode<InventoryModal>("InventoryModal");

		_autoAttackButton = GetNode<Button>("BottomRightBar/AutoAttackButton");
		_skill1Button = GetNode<Button>("BottomRightBar/Skill1Button");
		_skill2Button = GetNode<Button>("BottomRightBar/Skill2Button");
		_shieldButton = GetNode<Button>("BottomRightBar/ShieldButton");
		_ultimateButton = GetNode<Button>("BottomRightBar/UltimateButton");
		_breakthroughButton = GetNode<Button>("BottomRightBar/BreakthroughButton");
		_toastLabel = GetNode<Label>("ToastLabel");
		_gameOverPanel = GetNode<PanelContainer>("GameOverPanel");

		LoadAvatarPortrait();
		ApplyPixelUiTheme();
		WireButtons();

		_toastLabel.Visible = false;
		_gameOverPanel.Visible = false;
		_breakthroughHint.Visible = false;
		_breakthroughButton.Visible = false;
		_inventoryPanel.Visible = false;

		CallDeferred(MethodName.BindToPlayer);
	}

	private void LoadAvatarPortrait()
	{
		var tex = GD.Load<Texture2D>(PlayerBuildConfig.HeroSpritePath);
		if (tex == null) return;

		int fh = tex.GetHeight();
		int fw = tex.GetWidth() / Mathf.Max(1, fh) >= 20 ? fh : Mathf.Max(1, tex.GetWidth() / 7);
		_avatarRect.Texture = new AtlasTexture
		{
			Atlas = tex,
			Region = new Rect2(0, 0, fw, fh)
		};
	}

	private void ApplyPixelUiTheme()
	{
		var frameTex = GD.Load<Texture2D>("res://assets/ui/ui-frame.png");
		var thinTex = GD.Load<Texture2D>("res://assets/ui/ui-frame-thin.png");
		var btnGold = GD.Load<Texture2D>("res://assets/ui/ui-btn-lg.png");
		var btnAlt = GD.Load<Texture2D>("res://assets/ui/ui-btn-lg-alt.png");

		if (frameTex != null)
		{
			var panelStyle = new StyleBoxTexture
			{
				Texture = frameTex,
				TextureMarginLeft = 10,
				TextureMarginTop = 10,
				TextureMarginRight = 10,
				TextureMarginBottom = 10,
				ModulateColor = new Color(0.85f, 0.78f, 1.0f, 0.96f)
			};
			foreach (string p in new[] { "TopLeftCard", "QuestPanel", "TopRightCard", "GameOverPanel" })
				GetNodeOrNull<PanelContainer>(p)?.AddThemeStyleboxOverride("panel", panelStyle);
		}

		if (thinTex != null)
		{
			var avatarStyle = new StyleBoxTexture
			{
				Texture = thinTex,
				TextureMarginLeft = 8,
				TextureMarginTop = 8,
				TextureMarginRight = 8,
				TextureMarginBottom = 8
			};
			GetNodeOrNull<PanelContainer>("TopLeftCard/HBox/AvatarBox")?.AddThemeStyleboxOverride("panel", avatarStyle);
		}

		if (btnGold != null && btnAlt != null)
		{
			var goldStyle = new StyleBoxTexture { Texture = btnGold, TextureMarginLeft = 6, TextureMarginTop = 6, TextureMarginRight = 6, TextureMarginBottom = 6 };
			var altStyle = new StyleBoxTexture { Texture = btnAlt, TextureMarginLeft = 6, TextureMarginTop = 6, TextureMarginRight = 6, TextureMarginBottom = 6 };

			foreach (Node n in GetNode("BottomLeftBar").GetChildren())
				if (n is Button b) b.AddThemeStyleboxOverride("normal", altStyle);

			foreach (Node n in GetNode("BottomRightBar").GetChildren())
			{
				if (n is not Button b) continue;
				bool isHighlight = b.Name.ToString() is "RefineButton" or "BreakthroughButton" or "AttackButton";
				b.AddThemeStyleboxOverride("normal", isHighlight ? goldStyle : altStyle);
			}
		}
	}

	private void WireButtons()
	{
		var bagBtn = GetNode<Button>("BottomLeftBar/BagButton");
		var saveBtn = GetNode<Button>("BottomLeftBar/SaveButton");
		var menuBtn = GetNode<Button>("BottomLeftBar/MenuButton");
		var refineBtn = GetNode<Button>("BottomRightBar/RefineButton");
		var dashBtn = GetNode<Button>("BottomRightBar/DashButton");
		var attackBtn = GetNode<Button>("BottomRightBar/AttackButton");

		foreach (var b in new[] { bagBtn, saveBtn, menuBtn, refineBtn, dashBtn, attackBtn, _skill1Button, _skill2Button, _autoAttackButton, _shieldButton, _ultimateButton, _breakthroughButton })
			b.FocusMode = Control.FocusModeEnum.None;

		var skills = PlayerBuildConfig.GetSectSkills();
		_skill1Button.Text = skills.S1Name;
		_skill1Button.Icon = GD.Load<Texture2D>(skills.S1Icon);
		_skill2Button.Text = skills.S2Name;
		_skill2Button.Icon = GD.Load<Texture2D>(skills.S2Icon);
		_shieldButton.Icon = GD.Load<Texture2D>("res://assets/ui/icon-shield.png");
		_ultimateButton.Icon = GD.Load<Texture2D>("res://assets/ui/icon-buff.png");

		bagBtn.Pressed += () => _inventoryModal.Toggle();
		saveBtn.Pressed += () =>
		{
			if (_player != null)
			{
				SaveSystem.SaveGame(_player, MapManager.Instance?.CurrentFloor ?? 1);
				ShowToast("Đã lưu tiến trình tu luyện!", 1.8f);
			}
		};
		menuBtn.Pressed += () => GetTree().ChangeSceneToFile("res://scenes/CharacterSelect.tscn");
		refineBtn.Pressed += () => _player?.TriggerRefineAll();
		dashBtn.Pressed += () => _player?.TriggerDash();
		attackBtn.Pressed += () => _player?.TriggerBasicAttack();
		_skill1Button.Pressed += () => _player?.TriggerSkill1();
		_skill2Button.Pressed += () => _player?.TriggerSkill2();
		_autoAttackButton.Pressed += () => _player?.ToggleAutoAttack();
		_shieldButton.Pressed += () => _player?.TriggerShield();

		_ultimateButton.Pressed += () => _player?.TriggerUltimate();
		_breakthroughButton.Pressed += () => _player?.TriggerBreakthrough();

		GetNode<Button>("GameOverPanel/VBox/RetryButton").Pressed += () =>
			GetTree().ReloadCurrentScene();
	}

	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.I)
				_inventoryModal.Toggle();
		}
	}

	public override void _Process(double delta)
	{
		if (_toastTimer > 0f)
		{
			_toastTimer -= (float)delta;
			if (_toastTimer <= 0f)
				_toastLabel.Visible = false;
		}
	}

	private void BindToPlayer()
	{
		_player = GetTree().GetFirstNodeInGroup("player") as PlayerController;
		if (_player == null) return;

		_player.HpChanged += OnHpChanged;
		_player.ManaChanged += OnManaChanged;
		_player.RageChanged += OnRageChanged;
		_player.AutoAttackToggled += (on) => _autoAttackButton.Text = on ? "Tự đánh: BẬT" : "Tự đánh: Tắt";
		_player.ShieldStateChanged += (active, _) => _shieldButton.Text = active ? "Hộ Thuẫn (Bật)" : "Hộ Thuẫn [E]";
		_player.SkillCooldownsChanged += OnSkillCooldownsChanged;
		_player.OutfitChanged += (_) => LoadAvatarPortrait();
		_player.PlayerDied += OnPlayerDied;

		_nameLabel.Text = $"{PlayerBuildConfig.DaoHao} ({PlayerBuildConfig.PathName})";
		_inventoryModal.BindPlayer(_player);
		UpdateCombatPower();

		if (_player.Cultivation != null)
		{
			_player.Cultivation.ExpChanged += OnExpChanged;
			_player.Cultivation.TuViChanged += OnTuViChanged;
			_player.Cultivation.RealmBreakthrough += OnRealmBreakthrough;

			_realmLabel.Text = _player.Cultivation.CurrentRealm.Name;
			OnTuViChanged(_player.Cultivation.TuVi, _player.Cultivation.CurrentRealm.TuViRequired);
		}

		if (_player.Inventory != null)
		{
			_player.Inventory.InventoryChanged += OnInventoryChanged;
			OnInventoryChanged();
		}

		OnHpChanged(_player.CurrentHp, _player.MaxHp);
		OnManaChanged(_player.CurrentMana, _player.MaxMana);
		OnRageChanged(_player.CurrentRage, _player.MaxRage);

		if (MapManager.Instance != null)
		{
			MapManager.Instance.MapChanged += OnMapChanged;
			MapManager.Instance.KillProgressChanged += OnKillProgressChanged;
			MapManager.Instance.EliteSpawned += OnEliteSpawned;

			if (!string.IsNullOrEmpty(MapManager.Instance.CurrentMapName))
				OnMapChanged(MapManager.Instance.CurrentMapName);
		}
	}

	private void UpdateCombatPower()
	{
		if (_player != null)
			_powerLabel.Text = $"Lực chiến: {_player.CombatPower}";
	}

	private void OnHpChanged(int currentHp, int maxHp)
	{
		_hpBar.MaxValue = maxHp;
		_hpBar.Value = currentHp;
		_hpValueLabel.Text = $"Sinh lực {currentHp}/{maxHp}";
	}

	private void OnManaChanged(int currentMana, int maxMana)
	{
		_manaBar.MaxValue = maxMana;
		_manaBar.Value = currentMana;
		_manaValueLabel.Text = $"Linh lực {currentMana}/{maxMana}";
	}

	private void OnRageChanged(int currentRage, int maxRage)
	{
		_rageBar.MaxValue = maxRage;
		_rageBar.Value = currentRage;
		int pct = Mathf.RoundToInt(currentRage * 100f / Mathf.Max(1, maxRage));
		_rageValueLabel.Text = $"Nộ {pct}%";
		_ultimateButton.Disabled = currentRage < maxRage;
		var skills = PlayerBuildConfig.GetSectSkills();
		_ultimateButton.Text = currentRage >= maxRage ? $"{skills.UltName}!" : $"{skills.UltName} ({pct}%)";
	}

	private void OnSkillCooldownsChanged(float s1, float s2, float shield)
	{
		var skills = PlayerBuildConfig.GetSectSkills();
		_skill1Button.Disabled = s1 > 0f;
		_skill1Button.Text = s1 > 0f ? $"{s1:0.0}s" : skills.S1Name;

		_skill2Button.Disabled = s2 > 0f;
		_skill2Button.Text = s2 > 0f ? $"{s2:0.0}s" : skills.S2Name;

		if (!(_player?.IsShieldActive ?? false))
		{
			_shieldButton.Disabled = shield > 0f;
			_shieldButton.Text = shield > 0f ? $"{shield:0.0}s" : "Hộ Thuẫn [E]";
		}
	}

	private void OnExpChanged(int currentExp, int expToNext, int level)
	{
		UpdateCombatPower();
	}

	private void OnTuViChanged(int currentTuVi, int requiredTuVi)
	{
		_tuViBar.MaxValue = requiredTuVi;
		_tuViBar.Value = currentTuVi;
		float pct = Mathf.Min(100f, currentTuVi * 100f / Mathf.Max(1, requiredTuVi));
		_tuViValueLabel.Text = $"Linh khí {pct:0.0}% ({currentTuVi}/{requiredTuVi})";

		bool canBreak = _player?.Cultivation?.CanBreakthrough ?? false;
		_breakthroughHint.Visible = canBreak;
		_breakthroughButton.Visible = canBreak;
	}

	private void OnRealmBreakthrough(string newRealmName, int realmIndex)
	{
		_realmLabel.Text = newRealmName;
		_breakthroughHint.Visible = false;
		_breakthroughButton.Visible = false;
		UpdateCombatPower();
		ShowToast($"ĐỘT PHÁ THÀNH CÔNG: {newRealmName.ToUpper()}!");
	}

	private void OnMapChanged(string mapName)
	{
		_mapLabel.Text = mapName;
		ShowToast($"Tiến vào: {mapName}", 2.0f);
	}

	private void OnKillProgressChanged(int currentKillsInCycle, int killsPerElite)
	{
		_eliteProgressLabel.Text = $"Diệt quái thường: {currentKillsInCycle}/{killsPerElite} (gọi Tinh Anh)";
	}

	private void OnEliteSpawned()
	{
		ShowToast("CẢNH BÁO: YÊU THÚ TINH ANH XUẤT HIỆN!", 3.0f);
	}

	private void OnInventoryChanged()
	{
		if (_player?.Inventory == null) return;

		var items = _player.Inventory.Items;
		if (items.Count == 0)
		{
			_inventoryLabel.Text = "(Trống)\nĐánh quái hoặc hái Linh Thảo để thu thập.";
			return;
		}

		var sb = new StringBuilder();
		foreach (var kv in items)
		{
			string displayName = kv.Key;
			int tuVi = 0;
			if (DataLoader.Instance != null && DataLoader.Instance.Items.TryGetValue(kv.Key, out var data))
			{
				displayName = data.Name;
				tuVi = data.TuViGain;
			}
			sb.AppendLine($"• {displayName} x{kv.Value} (+{tuVi} Tu Vi)");
		}
		sb.Append("\nNhấn [R] hoặc nút Đả Tọa để luyện hóa.");
		_inventoryLabel.Text = sb.ToString();
	}

	private void OnPlayerDied()
	{
		_gameOverPanel.Visible = true;
	}

	private void ShowToast(string message, float duration = 2.5f)
	{
		_toastLabel.Text = message;
		_toastLabel.Visible = true;
		_toastTimer = duration;
	}
}
