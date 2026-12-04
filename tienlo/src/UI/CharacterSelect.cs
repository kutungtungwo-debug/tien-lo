using Godot;
using System.Collections.Generic;
using TienLo.Core;

namespace TienLo.UI;

/// <summary>
/// Opening character creation screen: 3 Sects (10 unique characters each, 1 exclusive cultivation path each)
/// with an entrance showcase animation whenever switching characters or sects.
/// </summary>
public partial class CharacterSelect : Control
{
	private LineEdit _nameInput = null!;
	private Label _sectDescLabel = null!;
	private Label _pathHeaderLabel = null!;
	private Label _pathDescLabel = null!;
	private Label _summaryLabel = null!;
	private Label _heroLabel = null!;
	private AnimatedSprite2D _previewSprite = null!;

	private Button[] _sectButtons = new Button[3];
	private Button[] _pathButtons = new Button[3];
	private Button _maleBtn = null!;
	private Button _femaleBtn = null!;

	private int _selectedHero;
	private int _selectedSect;
	private int _selectedPath;
	private string _selectedGender = "nam";
	private readonly List<HeroData>[] _genderHeroes = { new(), new() }; // 0: nam, 1: nu
	private readonly List<SpriteFrames> _entranceVfxList = new();
	private Tween? _entranceTween;
	private AnimatedSprite2D? _auraRing;
	private AnimatedSprite2D? _burstAura;

	private static readonly (string Name, string PathName, string Desc, string PathDesc, Color AuraTint)[] Sects =
	{
		(
			"Thanh Vân Kiếm Tông",
			"Kiếm Tu",
			"Danh môn chính phái chuyên tu Ngự Kiếm.\n+5 Công, Tốc bắn +15%, Phi Kiếm xuyên +1.",
			"Thể loại độc quyền: KIẾM TU\nPhi Kiếm xuyên thêm +1 mục tiêu, tốc độ ra chiêu nhanh.",
			new Color(0.88f, 0.96f, 1.0f)
		),
		(
			"Huyền Băng Cung",
			"Lôi Tu",
			"Cung điện băng tuyết lôi đình.\n+30 Sinh lực tối đa, +15% Tốc chạy, +4 Công.",
			"Thể loại độc quyền: LÔI TU\nCường hóa sát thương bạo phát của Phi Kiếm & Thân pháp.",
			new Color(0.78f, 0.92f, 1.0f)
		),
		(
			"Viêm Dương Cốc",
			"Đan Tu",
			"Thánh địa luyện đan và thể phách.\n+50 Sinh lực tối đa, +3 Công, Luyện hóa +25% Tu Vi.",
			"Thể loại độc quyền: ĐAN TU\nHấp thụ Linh Thảo & Yêu Đan nhận thêm +25% Tu Vi.",
			new Color(1.0f, 0.88f, 0.78f)
		),
	};

	public override void _Ready()
	{
		_nameInput = GetNode<LineEdit>("LeftPanel/VBox/NameInput");
		_sectDescLabel = GetNode<Label>("LeftPanel/VBox/SectDesc");
		_pathHeaderLabel = GetNode<Label>("RightPanel/VBox/PathHeader");
		_pathDescLabel = GetNode<Label>("RightPanel/VBox/PathDesc");
		_summaryLabel = GetNode<Label>("RightPanel/VBox/SummaryLabel");
		_heroLabel = GetNode<Label>("HeroPickerBar/HeroLabel");
		_previewSprite = GetNode<AnimatedSprite2D>("PreviewAnchor/CharacterPreview");

		_previewSprite.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
		_previewSprite.AnimationFinished += OnPreviewAnimationFinished;

		SetupAuraEffects();
		ApplyPixelUiTheme();
		PartitionHeroesByGender();

		for (int i = 0; i < 3; i++)
		{
			int idx = i;
			_sectButtons[i] = GetNode<Button>($"LeftPanel/VBox/SectBtn{i}");
			_sectButtons[i].Pressed += () => SelectSect(idx);

			_pathButtons[i] = GetNode<Button>($"RightPanel/VBox/PathBtn{i}");
			_pathButtons[i].Disabled = true; // Locked to the chosen sect's exclusive path
		}

		_pathHeaderLabel.Text = "2. Thể Loại Tu Luyện (Theo Tông):";

		_maleBtn = GetNode<Button>("HeroPickerBar/PrevHeroBtn");
		_femaleBtn = GetNode<Button>("HeroPickerBar/NextHeroBtn");
		_maleBtn.Text = "Nhân vật: Nam";
		_femaleBtn.Text = "Nhân vật: Nữ";
		_maleBtn.Pressed += () => SelectGender("nam");
		_femaleBtn.Pressed += () => SelectGender("nu");
		GetNode<Button>("StartButton").Pressed += OnStartPressed;

		var continueBtn = GetNodeOrNull<Button>("ContinueButton");
		if (continueBtn != null)
		{
			continueBtn.Visible = SaveSystem.HasSave();
			continueBtn.Pressed += OnContinuePressed;
		}

		SelectSect(0);
		SelectGender("nam");
	}

	private void PartitionHeroesByGender()
	{
		var all = DataLoader.Instance?.Heroes ?? new List<HeroData>();
		if (all.Count == 0)
		{
			all = new List<HeroData>
			{
				new() { Id = "hero-tp-01", Name = "Trang Phục #01", Gender = "nam", File = "res://assets/sprites/heroes/hero-tp-01.png" },
				new() { Id = "hero-tp-02", Name = "Trang Phục #02", Gender = "nu", File = "res://assets/sprites/heroes/hero-tp-02.png" }
			};
		}

		_genderHeroes[0].Clear();
		_genderHeroes[1].Clear();

		foreach (var h in all)
		{
			if (h.Gender == "nu") _genderHeroes[1].Add(h);
			else _genderHeroes[0].Add(h);
		}
	}

	private void SelectGender(string gender)
	{
		_selectedGender = gender;
		_maleBtn.Modulate = gender == "nam" ? new Color(0.55f, 0.95f, 1f) : Colors.White;
		_femaleBtn.Modulate = gender == "nu" ? new Color(1f, 0.72f, 0.9f) : Colors.White;
		SelectHero(0);
	}

	private void SelectSect(int index)
	{
		_selectedSect = index;
		_selectedPath = index; // Each sect cultivates its own unique style

		for (int i = 0; i < 3; i++)
		{
			_sectButtons[i].Modulate = i == index ? new Color(1f, 0.92f, 0.55f) : Colors.White;
			_pathButtons[i].Modulate = i == index ? new Color(0.55f, 0.95f, 1f) : new Color(0.55f, 0.55f, 0.6f);
		}

		_sectDescLabel.Text = Sects[index].Desc;
		_pathDescLabel.Text = Sects[index].PathDesc;

		PlayEntranceShowcase();
		UpdateSummary();
	}

	private void SelectHero(int index)
	{
		var pool = _selectedGender == "nu" ? _genderHeroes[1] : _genderHeroes[0];
		if (pool.Count == 0) return;

		_selectedHero = ((index % pool.Count) + pool.Count) % pool.Count;

		var hero = pool[_selectedHero];
		_heroLabel.Text = _selectedGender == "nu" ? "Nữ Tu Sĩ (Đổi đồ ở Túi)" : "Nam Tu Sĩ (Đổi đồ ở Túi)";
		_previewSprite.SpriteFrames = SpriteSheetHelper.BuildTeacherHeroSpriteFrames(hero.File);

		PlayEntranceShowcase();
		UpdateSummary();
	}

	private void ApplyPixelUiTheme()
	{
		var frameTex = GD.Load<Texture2D>("res://assets/ui/ui-frame.png");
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
				ModulateColor = new Color(0.85f, 0.78f, 1.0f, 0.94f)
			};
			GetNodeOrNull<PanelContainer>("LeftPanel")?.AddThemeStyleboxOverride("panel", panelStyle);
			GetNodeOrNull<PanelContainer>("RightPanel")?.AddThemeStyleboxOverride("panel", panelStyle);
		}

		if (btnGold != null && btnAlt != null)
		{
			var goldStyle = new StyleBoxTexture { Texture = btnGold, TextureMarginLeft = 6, TextureMarginTop = 6, TextureMarginRight = 6, TextureMarginBottom = 6 };
			var altStyle = new StyleBoxTexture { Texture = btnAlt, TextureMarginLeft = 6, TextureMarginTop = 6, TextureMarginRight = 6, TextureMarginBottom = 6 };

			GetNodeOrNull<Button>("StartButton")?.AddThemeStyleboxOverride("normal", goldStyle);
			GetNodeOrNull<Button>("ContinueButton")?.AddThemeStyleboxOverride("normal", altStyle);
			foreach (var b in _sectButtons)
				b?.AddThemeStyleboxOverride("normal", altStyle);
		}
	}

	private void SetupAuraEffects()
	{
		var anchor = GetNode<Node2D>("PreviewAnchor");

		_auraRing = new AnimatedSprite2D
		{
			Name = "AuraRing",
			Position = new Vector2(0f, 18f),
			Scale = new Vector2(1.05f, 0.72f),
			ZIndex = -1,
			SpriteFrames = SpriteSheetHelper.BuildPixelFxSpriteFrames(
				"res://assets/vfx/arcane/portal/portal.json",
				"res://assets/vfx/arcane/portal/portal.png",
				"default", true, 22.0),
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		anchor.AddChild(_auraRing);
		anchor.MoveChild(_auraRing, 0);
		_auraRing.Play("default");

		string[] vfxPaths =
		{
			"res://assets/vfx/holy/holy-pillar/holy-pillar",
			"res://assets/vfx/arcane/mana-burst/mana-burst",
			"res://assets/vfx/lightning/lightning-strike/lightning-strike",
			"res://assets/vfx/fire/fire-ring/fire-ring",
			"res://assets/vfx/nature/healing-bloom/healing-bloom",
			"res://assets/vfx/spawn/spawn-portal/spawn-portal",
		};

		_entranceVfxList.Clear();
		foreach (string p in vfxPaths)
			_entranceVfxList.Add(SpriteSheetHelper.BuildPixelFxSpriteFrames($"{p}.json", $"{p}.png", "default", false, 32.0));

		_burstAura = new AnimatedSprite2D
		{
			Name = "BurstAura",
			Position = new Vector2(0f, -12f),
			Scale = new Vector2(1.5f, 1.5f),
			ZIndex = 2,
			Visible = false,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		_burstAura.AnimationFinished += () => _burstAura.Visible = false;
		anchor.AddChild(_burstAura);
	}

	private void PlayEntranceShowcase()
	{
		_entranceTween?.Kill();

		Color sectColor = _selectedSect switch
		{
			0 => new Color(0.45f, 0.92f, 1.0f),
			1 => new Color(0.68f, 0.58f, 1.0f),
			_ => new Color(1.0f, 0.68f, 0.30f),
		};

		if (_auraRing != null)
			_auraRing.Modulate = new Color(sectColor.R, sectColor.G, sectColor.B, 0.85f);

		int styleIdx = (_selectedSect * 2 + _selectedHero) % 6;

		if (_burstAura != null && _entranceVfxList.Count > 0)
		{
			_burstAura.SpriteFrames = _entranceVfxList[styleIdx % _entranceVfxList.Count];
			_burstAura.Visible = true;
			_burstAura.Modulate = sectColor;
			_burstAura.Frame = 0;
			_burstAura.Play("default");
		}

		// Varied entrance movement per character
		Vector2 startPos = styleIdx switch
		{
			0 => new Vector2(0f, -70f),   // Sky drop (Giáng lâm từ trên trời)
			1 => new Vector2(0f, 0f),     // Blink burst from center (Thuấn di tại chỗ)
			2 => new Vector2(0f, -45f),   // Lightning strike drop (Thiên lôi)
			3 => new Vector2(64f, -10f),  // Dash in from right (Lướt từ phải)
			4 => new Vector2(-64f, -10f), // Walk in from left (Bước từ trái)
			_ => new Vector2(0f, 24f),    // Rise from portal (Trồi lên từ trận pháp)
		};

		Vector2 startScale = styleIdx == 1 ? new Vector2(0.4f, 0.4f) : new Vector2(1.3f, 1.3f);
		Vector2 finalScale = new(2.0f, 2.0f); // Crisp 2x scale on the altar

		_previewSprite.Position = startPos;
		_previewSprite.Scale = startScale;
		_previewSprite.Modulate = new Color(1.7f, 1.7f, 1.7f);
		_previewSprite.FlipH = styleIdx == 3;
		_previewSprite.Play(styleIdx is 3 or 4 ? "walk" : "dash");

		_entranceTween = CreateTween();
		_entranceTween.SetParallel(true);
		_entranceTween.TweenProperty(_previewSprite, "position", Vector2.Zero, 0.30f)
			.SetTrans(Tween.TransitionType.Back)
			.SetEase(Tween.EaseType.Out);
		_entranceTween.TweenProperty(_previewSprite, "scale", finalScale, 0.30f)
			.SetTrans(Tween.TransitionType.Back)
			.SetEase(Tween.EaseType.Out);
		_entranceTween.TweenProperty(_previewSprite, "modulate", Sects[_selectedSect].AuraTint, 0.35f);
		_entranceTween.Chain().TweenCallback(Callable.From(() =>
		{
			_previewSprite.FlipH = false;
			_previewSprite.Play("attack");
		}));
	}

	private void OnPreviewAnimationFinished()
	{
		if (_previewSprite.Animation == "attack")
			_previewSprite.Play("idle");
	}

	private void UpdateSummary()
	{
		string genderText = _selectedGender == "nu" ? "Nữ Tu Sĩ" : "Nam Tu Sĩ";
		_summaryLabel.Text =
			$"Nhân vật: {genderText}\n" +
			$"Tông môn: {Sects[_selectedSect].Name}\n" +
			$"Thể loại: {Sects[_selectedSect].PathName}";
	}

	private void OnStartPressed()
	{
		string daoHao = _nameInput.Text.Trim();
		PlayerBuildConfig.DaoHao = string.IsNullOrEmpty(daoHao) ? "Lâm Phong" : daoHao;
		PlayerBuildConfig.Gender = _selectedGender;

		var pool = _selectedGender == "nu" ? _genderHeroes[1] : _genderHeroes[0];
		if (pool.Count > 0)
		{
			PlayerBuildConfig.HeroName = pool[_selectedHero].Name;
			PlayerBuildConfig.HeroSpritePath = pool[_selectedHero].File;
		}

		PlayerBuildConfig.SectIndex = _selectedSect;
		PlayerBuildConfig.SectName = Sects[_selectedSect].Name;
		PlayerBuildConfig.PathName = Sects[_selectedSect].PathName;

		PlayerBuildConfig.BonusHp = 0;
		PlayerBuildConfig.BonusAttack = 0;
		PlayerBuildConfig.BonusSpeed = 0f;
		PlayerBuildConfig.AttackCooldownMultiplier = 1.0f;
		PlayerBuildConfig.BonusPierce = 0;
		PlayerBuildConfig.TuViGainMultiplier = 1.0f;
		PlayerBuildConfig.PendingLoadSave = null;

		switch (_selectedSect)
		{
			case 0: // Thanh Vân Kiếm Tông -> Kiếm Tu
				PlayerBuildConfig.BonusAttack += 5;
				PlayerBuildConfig.AttackCooldownMultiplier = 0.85f;
				PlayerBuildConfig.BonusPierce += 1;
				break;
			case 1: // Huyền Băng Cung -> Lôi Tu
				PlayerBuildConfig.BonusHp += 30;
				PlayerBuildConfig.BonusSpeed += 30f;
				PlayerBuildConfig.BonusAttack += 4;
				break;
			case 2: // Viêm Dương Cốc -> Đan Tu
				PlayerBuildConfig.BonusHp += 50;
				PlayerBuildConfig.BonusAttack += 3;
				PlayerBuildConfig.TuViGainMultiplier = 1.25f;
				break;
		}

		PilotTelemetry.TrackGameStart(PlayerBuildConfig.HeroName, PlayerBuildConfig.SectName, 1);
		GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
	}

	private void OnContinuePressed()
	{
		var save = SaveSystem.LoadGame();
		if (save == null) return;

		PlayerBuildConfig.DaoHao = save.DaoHao;
		PlayerBuildConfig.HeroName = save.HeroName;
		PlayerBuildConfig.HeroSpritePath = save.HeroSpritePath;
		PlayerBuildConfig.SectName = save.SectName;
		PlayerBuildConfig.PathName = save.PathName;
		PlayerBuildConfig.PendingLoadSave = save;

		PilotTelemetry.TrackGameStart(PlayerBuildConfig.HeroName, PlayerBuildConfig.SectName, 1);
		GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
	}
}
