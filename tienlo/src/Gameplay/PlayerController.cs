using Godot;
using TienLo.Core;

namespace TienLo.Gameplay;

/// <summary>
/// Top-down 2D cultivator controller with 8-way movement, dash, flying sword attack,
/// and quick hotkeys for refining materials (R) and realm breakthrough (B).
/// </summary>
public partial class PlayerController : CharacterBody2D
{
    [Export] public float BaseSpeed = 200f;
    [Export] public int BaseMaxHp = 100;
    [Export] public int BaseMaxMana = 100;
    [Export] public float ManaRegenPerSec = 10f;
    [Export] public int BaseAttack = 15;
    [Export] public float AttackCooldown = 0.45f;
    [Export] public float UltimateSkillRange = 380f;
    [Export] public bool ShowRangeIndicators = true;

    public float BasicAttackRange => GetSectWeaponProfile().Range;

    [Export] public float DashSpeed = 520f;
    [Export] public float DashDuration = 0.16f;
    [Export] public float DashCooldown = 1.1f;

    [Export] public PackedScene? SwordProjectileScene;

    [Signal] public delegate void HpChangedEventHandler(int currentHp, int maxHp);
    [Signal] public delegate void ManaChangedEventHandler(int currentMana, int maxMana);
    [Signal] public delegate void RageChangedEventHandler(int currentRage, int maxRage);
    [Signal] public delegate void AutoAttackToggledEventHandler(bool enabled);
    [Signal] public delegate void ShieldStateChangedEventHandler(bool active, float cooldownRemaining);
    [Signal] public delegate void SkillCooldownsChangedEventHandler(float s1Remaining, float s2Remaining, float shieldRemaining);
    [Signal] public delegate void OutfitChangedEventHandler(string heroSpritePath);
    [Signal] public delegate void PlayerDiedEventHandler();

    public CultivationSystem? Cultivation { get; private set; }
    public InventorySystem? Inventory { get; private set; }

    public bool AutoAttackEnabled { get; private set; }
    public bool IsShieldActive => _shieldTimer > 0f;

    public int MaxHp => BaseMaxHp + PlayerBuildConfig.BonusHp + (Cultivation?.TotalBonusHp ?? 0);
    public int MaxMana => BaseMaxMana;
    public int MaxRage => 100;
    public int CurrentAttack => BaseAttack + PlayerBuildConfig.BonusAttack + (Cultivation?.TotalBonusAttack ?? 0);
    public float CurrentSpeed => BaseSpeed + PlayerBuildConfig.BonusSpeed + (Cultivation?.TotalBonusSpeed ?? 0f);
    public float EffectiveAttackCooldown => AttackCooldown * PlayerBuildConfig.AttackCooldownMultiplier;
    public int CombatPower => CurrentAttack * 12 + MaxHp * 2 + (Cultivation?.Level ?? 1) * 25;

    public int CurrentHp { get; private set; }
    public int CurrentMana { get; private set; }
    public int CurrentRage { get; private set; }

    private float _manaAccum;
    private float _attackTimer;
    private float _dashTimer;
    private float _dashCooldownTimer;
    private float _skill1CooldownTimer;
    private float _skill2CooldownTimer;
    private float _shieldTimer;
    private float _shieldCooldownTimer;
    private Vector2 _dashDirection = Vector2.Right;
    private Vector2 _lastMoveDir = Vector2.Right;
    private AnimatedSprite2D? _sprite;
    private float _attackAnimTimer;
    private float _slashFlashTimer;
    private Vector2 _lastSlashDir = Vector2.Right;
    private SpriteFrames? _sectSlashFrames;

    public override void _Ready()
    {
        AddToGroup("player");

        var nameTag = GetNodeOrNull<Label>("NameTag");
        if (nameTag != null)
            nameTag.Text = PlayerBuildConfig.DaoHao;

        _sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (_sprite != null)
        {
            _sprite.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
            _sprite.SpriteFrames = SpriteSheetHelper.BuildTeacherHeroSpriteFrames(PlayerBuildConfig.HeroSpritePath);
            _sprite.Scale = new Vector2(1.0f, 1.0f);
            _sprite.Play("idle");
        }

        Cultivation = GetNodeOrNull<CultivationSystem>("CultivationSystem");
        if (Cultivation == null)
        {
            Cultivation = new CultivationSystem { Name = "CultivationSystem" };
            AddChild(Cultivation);
        }

        Inventory = GetNodeOrNull<InventorySystem>("InventorySystem");
        if (Inventory == null)
        {
            Inventory = new InventorySystem { Name = "InventorySystem" };
            AddChild(Inventory);
        }

        Cultivation.RealmBreakthrough += OnRealmBreakthrough;
        CurrentHp = MaxHp;
        CurrentMana = MaxMana;
        CurrentRage = 0;
        EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        EmitSignal(SignalName.RageChanged, CurrentRage, MaxRage);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CurrentHp <= 0)
        {
            Velocity = Vector2.Zero;
            if (_sprite != null && _sprite.Animation != "dead")
                _sprite.Play("dead");
            return;
        }

        float dt = (float)delta;
        UpdateTimers(dt);
        HandleMovement(dt);
        HandleCombat();
        HandleCultivationHotkeys();
    }

    private void UpdateTimers(float dt)
    {
        if (_attackTimer > 0f) _attackTimer -= dt;
        if (_attackAnimTimer > 0f) _attackAnimTimer -= dt;
        if (_slashFlashTimer > 0f) _slashFlashTimer -= dt;
        if (_dashCooldownTimer > 0f) _dashCooldownTimer -= dt;
        if (_dashTimer > 0f) _dashTimer -= dt;
        if (_shieldTimer > 0f)
        {
            _shieldTimer -= dt;
            if (_shieldTimer <= 0f)
                EmitSignal(SignalName.ShieldStateChanged, false, _shieldCooldownTimer);
        }
        if (_skill1CooldownTimer > 0f) _skill1CooldownTimer = Mathf.Max(0f, _skill1CooldownTimer - dt);
        if (_skill2CooldownTimer > 0f) _skill2CooldownTimer = Mathf.Max(0f, _skill2CooldownTimer - dt);
        if (_shieldCooldownTimer > 0f) _shieldCooldownTimer = Mathf.Max(0f, _shieldCooldownTimer - dt);

        EmitSignal(SignalName.SkillCooldownsChanged, _skill1CooldownTimer, _skill2CooldownTimer, _shieldCooldownTimer);

        if (CurrentMana < MaxMana)
        {
            _manaAccum += ManaRegenPerSec * dt;
            if (_manaAccum >= 1f)
            {
                int add = (int)_manaAccum;
                _manaAccum -= add;
                CurrentMana = Mathf.Min(MaxMana, CurrentMana + add);
                EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
            }
        }
    }

    private void HandleMovement(float dt)
    {
        if (_dashTimer > 0f)
        {
            Velocity = _dashDirection * DashSpeed;
            MoveAndSlide();
            UpdateAnimation(_dashDirection);
            QueueRedraw();
            return;
        }

        Vector2 input = ReadMoveInput();
        if (input != Vector2.Zero)
            _lastMoveDir = input;

        if ((Input.IsKeyPressed(Key.Space) || Input.IsKeyPressed(Key.Shift)) && _dashCooldownTimer <= 0f)
        {
            TriggerDash();
            return;
        }

        Velocity = input * CurrentSpeed;
        MoveAndSlide();
        UpdateAnimation(input);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!ShowRangeIndicators) return;

        var profile = GetSectWeaponProfile();

        // Basic melee attack range ring (matches each sect's weapon reach)
        DrawArc(Vector2.Zero, profile.Range, 0f, Mathf.Tau, 48, new Color(profile.Tint.R, profile.Tint.G, profile.Tint.B, 0.22f), 1.5f);

        // Flash the exact attack cone/sector when swinging
        if (_slashFlashTimer > 0f)
        {
            float baseAngle = _lastSlashDir.Angle();
            float halfRad = Mathf.DegToRad(profile.HalfArcDeg);
            DrawArc(Vector2.Zero, profile.Range, baseAngle - halfRad, baseAngle + halfRad, 20, new Color(profile.Tint.R, profile.Tint.G, profile.Tint.B, 0.75f), 2.5f);
        }

        // Ultimate skill range ring (bright gold when Rage is 100%)
        Color ultColor = CurrentRage >= MaxRage
            ? new Color(1.0f, 0.85f, 0.25f, 0.45f)
            : new Color(1.0f, 0.85f, 0.25f, 0.08f);
        DrawArc(Vector2.Zero, UltimateSkillRange, 0f, Mathf.Tau, 56, ultColor, 1.5f);

        // Protective shield aura when active
        if (IsShieldActive)
        {
            DrawCircle(Vector2.Zero, 26f, new Color(0.25f, 0.85f, 1.0f, 0.18f));
            DrawArc(Vector2.Zero, 26f, 0f, Mathf.Tau, 32, new Color(0.45f, 0.95f, 1.0f, 0.85f), 2.2f);
        }
    }

    private void UpdateAnimation(Vector2 input)
    {
        if (_sprite == null || _sprite.SpriteFrames == null) return;

        if (Mathf.Abs(input.X) > 0.05f)
            _sprite.FlipH = input.X < 0f;

        if (_dashTimer > 0f && _sprite.SpriteFrames.HasAnimation("dash"))
        {
            if (_sprite.Animation != "dash") _sprite.Play("dash");
            return;
        }

        if (_attackAnimTimer > 0f)
        {
            if (_sprite.Animation != "attack") _sprite.Play("attack");
            return;
        }

        string anim = input.LengthSquared() > 0f ? "walk" : "idle";
        if (_sprite.Animation != anim) _sprite.Play(anim);
    }

    private static Vector2 ReadMoveInput()
    {
        float x = 0f;
        float y = 0f;

        if (Input.IsKeyPressed(Key.A) || Input.IsActionPressed("ui_left")) x -= 1f;
        if (Input.IsKeyPressed(Key.D) || Input.IsActionPressed("ui_right")) x += 1f;
        if (Input.IsKeyPressed(Key.W) || Input.IsActionPressed("ui_up")) y -= 1f;
        if (Input.IsKeyPressed(Key.S) || Input.IsActionPressed("ui_down")) y += 1f;

        Vector2 dir = new(x, y);
        return dir.LengthSquared() > 0f ? dir.Normalized() : Vector2.Zero;
    }

    private void HandleCombat()
    {
        if (Input.IsKeyPressed(Key.Key1))
            TriggerSkill1();

        if (Input.IsKeyPressed(Key.Key2))
            TriggerSkill2();

        if (Input.IsKeyPressed(Key.Q))
            TriggerUltimate();

        if (Input.IsKeyPressed(Key.E))
            TriggerShield();

        if (_attackTimer > 0f) return;

        if (Input.IsKeyPressed(Key.J))
        {
            TriggerBasicAttack();
            return;
        }

        if (Input.IsMouseButtonPressed(MouseButton.Left))
        {
            TriggerBasicAttack((GetGlobalMousePosition() - GlobalPosition).Normalized());
            return;
        }

        if (AutoAttackEnabled)
        {
            Node2D? target = FindNearestEnemy(BasicAttackRange);
            if (target != null)
                TriggerBasicAttack((target.GlobalPosition - GlobalPosition).Normalized());
        }
    }

    public bool TriggerBasicAttack(Vector2? explicitDir = null)
    {
        if (_attackTimer > 0f || CurrentHp <= 0) return false;

        var profile = GetSectWeaponProfile();
        Vector2 aimDir = explicitDir ?? Vector2.Zero;
        if (aimDir == Vector2.Zero)
        {
            var nearest = FindNearestEnemy(profile.Range + 20f);
            aimDir = nearest != null ? (nearest.GlobalPosition - GlobalPosition).Normalized() : _lastMoveDir;
        }
        if (aimDir == Vector2.Zero) aimDir = Vector2.Right;

        _attackTimer = EffectiveAttackCooldown;
        _attackAnimTimer = 0.25f;
        _slashFlashTimer = 0.16f;
        _lastSlashDir = aimDir;

        if (_sprite != null) _sprite.FlipH = aimDir.X < 0f;

        SpawnSlashVfx(aimDir, profile);
        DealMeleeSectorDamage(aimDir, profile);
        return true;
    }

    private (float Range, float HalfArcDeg, string SlashPath, int Frames, Color Tint, float Scale) GetSectWeaponProfile()
    {
        return PlayerBuildConfig.SectIndex switch
        {
            1 => (165f, 34f, "res://assets/sprites/fx-slash-thuong.png", 4, new Color(0.78f, 0.72f, 1.0f), 2.3f), // Huyền Băng Cung: Thương
            2 => (140f, 75f, "res://assets/sprites/fx-slash-quat.png",   3, new Color(1.0f, 0.72f, 0.35f), 2.5f), // Viêm Dương Cốc: Quạt
            _ => (125f, 55f, "res://assets/sprites/fx-slash-kiem.png",   3, new Color(0.65f, 0.95f, 1.0f), 2.4f), // Thanh Vân Kiếm Tông: Kiếm
        };
    }

    private void SpawnSlashVfx(
        Vector2 aimDir,
        (float Range, float HalfArcDeg, string SlashPath, int Frames, Color Tint, float Scale) profile)
    {
        _sectSlashFrames ??= SpriteSheetHelper.BuildFixedCountStripSpriteFrames(
            profile.SlashPath, profile.Frames, "default", 20.0, false);

        var vfx = new AnimatedSprite2D
        {
            GlobalPosition = GlobalPosition + aimDir * (profile.Range * 0.48f),
            Rotation = aimDir.Angle(),
            Scale = new Vector2(profile.Scale, profile.Scale),
            Modulate = profile.Tint,
            SpriteFrames = _sectSlashFrames,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            ZIndex = 6
        };
        GetTree().CurrentScene.AddChild(vfx);
        vfx.Play("default");
        vfx.AnimationFinished += () => vfx.QueueFree();
    }

    private void DealMeleeSectorDamage(
        Vector2 aimDir,
        (float Range, float HalfArcDeg, string SlashPath, int Frames, Color Tint, float Scale) profile)
    {
        float maxAngleRad = Mathf.DegToRad(profile.HalfArcDeg);
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not EnemyFSM enemy || !IsInstanceValid(enemy)) continue;

            Vector2 toEnemy = enemy.GlobalPosition - GlobalPosition;
            float dist = toEnemy.Length();
            if (dist > profile.Range + 16f) continue;

            float angleDiff = dist < 12f ? 0f : Mathf.Abs(aimDir.AngleTo(toEnemy.Normalized()));
            if (angleDiff <= maxAngleRad)
            {
                enemy.TakeDamage(CurrentAttack);
                AddRage(12);
            }
        }
    }

    public void ToggleAutoAttack()
    {
        AutoAttackEnabled = !AutoAttackEnabled;
        EmitSignal(SignalName.AutoAttackToggled, AutoAttackEnabled);
    }

    public bool TriggerSkill1()
    {
        if (_skill1CooldownTimer > 0f || CurrentMana < 15 || CurrentHp <= 0) return false;

        CurrentMana -= 15;
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        _skill1CooldownTimer = 3.0f;
        _attackAnimTimer = 0.25f;

        var skills = PlayerBuildConfig.GetSectSkills();
        var target = FindNearestEnemy(260f);
        Vector2 aimDir = target != null
            ? (target.GlobalPosition - GlobalPosition).Normalized()
            : _lastMoveDir;
        if (aimDir == Vector2.Zero) aimDir = Vector2.Right;
        if (_sprite != null) _sprite.FlipH = aimDir.X < 0f;

        Vector2 hitCenter = PlayerBuildConfig.SectIndex == 1 && target != null
            ? target.GlobalPosition
            : GlobalPosition + aimDir * 110f;

        SpawnSkillVfx(skills.S1Vfx, hitCenter, PlayerBuildConfig.SectIndex == 1 ? 0f : aimDir.Angle(), 1.25f);
        DealAoeDamage(hitCenter, 125f, Mathf.RoundToInt(CurrentAttack * 2.1f), 18);
        return true;
    }

    public bool TriggerSkill2()
    {
        if (_skill2CooldownTimer > 0f || CurrentMana < 25 || CurrentHp <= 0) return false;

        CurrentMana -= 25;
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        _skill2CooldownTimer = 6.0f;
        _attackAnimTimer = 0.3f;

        var skills = PlayerBuildConfig.GetSectSkills();
        SpawnSkillVfx(skills.S2Vfx, GlobalPosition, 0f, 1.5f);
        DealAoeDamage(GlobalPosition, 175f, Mathf.RoundToInt(CurrentAttack * 2.0f), 20);

        if (PlayerBuildConfig.SectIndex == 2)
        {
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + Mathf.Max(20, MaxHp / 4));
            EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
        }
        return true;
    }

    public bool TriggerShield()
    {
        if (_shieldCooldownTimer > 0f || CurrentMana < 20) return false;

        CurrentMana -= 20;
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        _shieldTimer = 4.0f;
        _shieldCooldownTimer = 8.0f;
        EmitSignal(SignalName.ShieldStateChanged, true, _shieldCooldownTimer);
        SpawnSkillVfx("res://assets/sprites/skills/vfx-kim-cuong-the.png", GlobalPosition, 0f, 1.0f);
        GD.Print("[Player] Kích hoạt Hộ Thuẫn!");
        return true;
    }

    private void SpawnSkillVfx(string texPath, Vector2 worldPos, float rotation, float baseScale)
    {
        var tex = GD.Load<Texture2D>(texPath);
        if (tex == null) return;

        var vfx = new Sprite2D
        {
            Texture = tex,
            GlobalPosition = worldPos,
            Rotation = rotation,
            Scale = new Vector2(baseScale * 0.5f, baseScale * 0.5f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            ZIndex = 8
        };
        GetTree().CurrentScene.AddChild(vfx);

        var tween = vfx.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(vfx, "scale", new Vector2(baseScale * 1.25f, baseScale * 1.25f), 0.32f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(vfx, "modulate:a", 0f, 0.42f);
        tween.Chain().TweenCallback(Callable.From(() => vfx.QueueFree()));
    }

    private void DealAoeDamage(Vector2 center, float radius, int damage, int rageGain)
    {
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not EnemyFSM enemy || !IsInstanceValid(enemy)) continue;
            if (enemy.GlobalPosition.DistanceTo(center) <= radius)
            {
                enemy.TakeDamage(damage);
                AddRage(rageGain);
            }
        }
    }

    private Node2D? FindNearestEnemy(float maxDist)
    {
        Node2D? best = null;
        float bestDist = maxDist;
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || !IsInstanceValid(enemy)) continue;
            float d = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (d <= bestDist)
            {
                bestDist = d;
                best = enemy;
            }
        }
        return best;
    }

    public bool TriggerDash()
    {
        if (_dashCooldownTimer > 0f || CurrentMana < 15) return false;

        CurrentMana -= 15;
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        _dashDirection = _lastMoveDir;
        _dashTimer = DashDuration;
        _dashCooldownTimer = DashCooldown;
        return true;
    }

    public bool TriggerUltimate()
    {
        if (CurrentRage < MaxRage || SwordProjectileScene == null) return false;

        CurrentRage = 0;
        EmitSignal(SignalName.RageChanged, CurrentRage, MaxRage);

        var skills = PlayerBuildConfig.GetSectSkills();
        SpawnSkillVfx(skills.UltVfx, GlobalPosition, 0f, 1.8f);

        const int count = 12;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.Tau / count;
            Vector2 dir = new(Mathf.Cos(angle), Mathf.Sin(angle));
            var sword = SwordProjectileScene.Instantiate<SwordProjectile>();
            sword.GlobalPosition = GlobalPosition + dir * 22f;
            sword.Direction = dir;
            sword.Damage = CurrentAttack * 2;
            sword.PierceLeft = 3;
            sword.MaxRange = UltimateSkillRange;
            GetTree().CurrentScene.AddChild(sword);
        }
        GD.Print("[Player] Tuyệt kỹ: Vạn Kiếm Quy Tông!");
        return true;
    }

    public void AddRage(int amount)
    {
        if (amount <= 0 || CurrentRage >= MaxRage) return;
        CurrentRage = Mathf.Min(MaxRage, CurrentRage + amount);
        EmitSignal(SignalName.RageChanged, CurrentRage, MaxRage);
    }

    public void TriggerRefineAll()
    {
        if (Inventory != null && Cultivation != null)
            Inventory.RefineAll(Cultivation);

        // Meditate also restores 25% HP & Mana
        CurrentHp = Mathf.Min(MaxHp, CurrentHp + Mathf.Max(15, MaxHp / 4));
        CurrentMana = Mathf.Min(MaxMana, CurrentMana + 30);
        EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
    }

    public void TriggerBreakthrough()
    {
        if (Cultivation != null && Cultivation.CanBreakthrough)
            Cultivation.TryBreakthrough();
    }

    public void ChangeOutfit(string heroName, string heroSpritePath)
    {
        PlayerBuildConfig.HeroName = heroName;
        PlayerBuildConfig.HeroSpritePath = heroSpritePath;
        if (_sprite != null)
        {
            _sprite.SpriteFrames = SpriteSheetHelper.BuildTeacherHeroSpriteFrames(heroSpritePath);
            _sprite.Play("idle");
        }
        EmitSignal(SignalName.OutfitChanged, heroSpritePath);
    }

    private void FireFlyingSword(Vector2 aimDir)
    {
        if (SwordProjectileScene == null) return;

        var sword = SwordProjectileScene.Instantiate<SwordProjectile>();
        if (aimDir == Vector2.Zero) aimDir = _lastMoveDir;

        sword.GlobalPosition = GlobalPosition + aimDir * 20f;
        sword.Direction = aimDir;
        sword.Damage = CurrentAttack;
        sword.PierceLeft = 1 + PlayerBuildConfig.BonusPierce;
        sword.MaxRange = BasicAttackRange;

        GetTree().CurrentScene.AddChild(sword);
        if (_sprite != null) _sprite.FlipH = aimDir.X < 0f;
        _attackAnimTimer = 0.25f;
    }

    private void HandleCultivationHotkeys()
    {
        if (Input.IsKeyPressed(Key.R) && Inventory != null && Cultivation != null)
            Inventory.RefineAll(Cultivation);

        if (Input.IsKeyPressed(Key.B) && Cultivation != null && Cultivation.CanBreakthrough)
            Cultivation.TryBreakthrough();
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || CurrentHp <= 0 || _dashTimer > 0f) return;

        int finalDamage = IsShieldActive ? Mathf.Max(1, Mathf.RoundToInt(amount * 0.4f)) : amount;
        CurrentHp = Mathf.Max(0, CurrentHp - finalDamage);
        EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);

        if (CurrentHp <= 0)
        {
            GD.Print("[Player] Đạo hữu đã ngã xuống!");
            PilotTelemetry.TrackPlayerDeath(
                PlayerBuildConfig.HeroName,
                PlayerBuildConfig.SectName,
                MapManager.Instance?.CurrentFloor ?? 1);
            EmitSignal(SignalName.PlayerDied);
        }
    }

    private void OnRealmBreakthrough(string newRealmName, int realmIndex)
    {
        PilotTelemetry.TrackBreakthrough(
            PlayerBuildConfig.HeroName,
            PlayerBuildConfig.SectName,
            realmIndex,
            MapManager.Instance?.CurrentFloor ?? 1);
        CurrentHp = MaxHp;
        CurrentMana = MaxMana;
        EmitSignal(SignalName.HpChanged, CurrentHp, MaxHp);
        EmitSignal(SignalName.ManaChanged, CurrentMana, MaxMana);
        SpawnBreakthroughPillar();
    }

    private void SpawnBreakthroughPillar()
    {
        var frames = SpriteSheetHelper.BuildPixelFxSpriteFrames(
            "res://assets/vfx/holy/holy-pillar/holy-pillar.json",
            "res://assets/vfx/holy/holy-pillar/holy-pillar.png",
            "default", false, 30.0);

        var vfx = new AnimatedSprite2D
        {
            GlobalPosition = GlobalPosition + new Vector2(0, -24f),
            SpriteFrames = frames,
            Scale = new Vector2(1.1f, 1.1f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            ZIndex = 10
        };
        GetTree().CurrentScene.AddChild(vfx);
        vfx.Play("default");
        vfx.AnimationFinished += () => vfx.QueueFree();
    }
}
