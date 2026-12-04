using Godot;
using TienLo.Core;

namespace TienLo.Gameplay;

/// <summary>
/// Finite State Machine (Idle -> Patrol -> Chase -> Attack -> Dead) for melee & ranged monsters.
/// </summary>
public partial class EnemyFSM : CharacterBody2D
{
    public enum EnemyState { Idle, Patrol, Chase, Attack, Dead }

    [Export] public string EnemyId = "yeu_soi";
    [Export] public PackedScene? LootDropScene;
    [Export] public PackedScene? EnemyProjectileScene;

    [Export] public int MaxHp = 45;
    [Export] public float Speed = 115f;
    [Export] public int Damage = 10;
    [Export] public float AttackRange = 68f;
    [Export] public float DetectRange = 300f;
    [Export] public float AttackCooldown = 1.2f;
    [Export] public float AttackWindup = 0.35f;
    [Export] public bool IsRanged;

    public bool IsElite { get; private set; }
    public int FloorLevel { get; private set; } = 1;
    public EnemyState CurrentState { get; private set; } = EnemyState.Idle;
    public int CurrentHp { get; private set; }

    private int _expReward = 20;
    private string _dropItemId = "yeu_dan_1";
    private float _dropChance = 0.45f;
    private Color _baseColor = Colors.White;

    private Vector2 _spawnPosition;
    private Vector2 _patrolTarget;
    private float _stateTimer;
    private float _attackTimer;
    private float _windupTimer;
    private bool _isWindingUp;
    private Vector2 _aimDir = Vector2.Right;
    private float _flashTimer;
    private float _attackAnimTimer;
    private Node2D? _player;
    private AnimatedSprite2D? _sprite;
    private string _facing = "down";
    private bool _isSnakeSprite;

    public void ConfigureSpawn(string enemyId, int floorLevel, bool isElite)
    {
        EnemyId = enemyId;
        FloorLevel = Mathf.Max(1, floorLevel);
        IsElite = isElite;
    }

    public override void _Ready()
    {
        AddToGroup("enemies");
        EnemyProjectileScene ??= GD.Load<PackedScene>("res://scenes/EnemyProjectile.tscn");
        _spawnPosition = GlobalPosition;
        LoadStatsFromJson();
        ApplyFloorAndEliteScaling();
        SetupSprite();
        CurrentHp = MaxHp;
        PickNewPatrolPoint();
    }

    private void LoadStatsFromJson()
    {
        if (DataLoader.Instance != null && DataLoader.Instance.Enemies.TryGetValue(EnemyId, out var data))
        {
            MaxHp = data.MaxHp;
            Speed = data.Speed;
            Damage = data.Damage;
            AttackRange = data.AttackRange;
            DetectRange = data.DetectRange;
            IsRanged = data.IsRanged;
            _expReward = data.ExpReward;
            _dropItemId = data.DropItemId;
            _dropChance = data.DropChance;
        }
    }

    private void ApplyFloorAndEliteScaling()
    {
        float hpScale = 1f + (FloorLevel - 1) * 0.15f;
        float dmgScale = 1f + (FloorLevel - 1) * 0.10f;

        MaxHp = Mathf.RoundToInt(MaxHp * hpScale);
        Damage = Mathf.RoundToInt(Damage * dmgScale);

        if (IsElite)
        {
            Scale = new Vector2(1.0f, 1.0f);
            MaxHp *= 3;
            Damage = Mathf.RoundToInt(Damage * 1.5f);
            Speed *= 1.1f;
            DetectRange = Mathf.Max(DetectRange, 450f);
            _expReward *= 3;
            _dropItemId = FloorLevel >= 2 ? "yeu_dan_2" : "yeu_dan_1";
            _dropChance = 1.0f;
            _baseColor = new Color(1.0f, 0.88f, 0.55f);
            Modulate = _baseColor;
        }
    }

    private void SetupSprite()
    {
        _sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (_sprite == null) return;

        string path = IsElite
            ? "res://assets/sprites/qm-hoa-lang-vuong.png"
            : EnemyId switch
            {
                "doc_xa" => "res://assets/sprites/qm-doc-dang.png",
                "hac_quy" => "res://assets/sprites/qm-hac-phong-ma-quan.png",
                _ => "res://assets/sprites/qm-hoa-lang.png",
            };

        _sprite.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        _sprite.SpriteFrames = SpriteSheetHelper.BuildTeacherMonsterSpriteFrames(path);
        _sprite.Scale = IsElite
            ? new Vector2(0.95f, 0.95f)
            : (EnemyId == "hac_quy" ? new Vector2(0.75f, 0.75f) : new Vector2(1.1f, 1.1f));
        _sprite.Play("idle");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CurrentState == EnemyState.Dead) return;

        float dt = (float)delta;
        UpdateTimers(dt);
        EnsurePlayerReference();

        float distToPlayer = _player != null
            ? GlobalPosition.DistanceTo(_player.GlobalPosition)
            : float.MaxValue;

        switch (CurrentState)
        {
            case EnemyState.Idle:
                Velocity = Vector2.Zero;
                if (distToPlayer <= DetectRange)
                    CurrentState = EnemyState.Chase;
                else if (_stateTimer <= 0f)
                {
                    PickNewPatrolPoint();
                    CurrentState = EnemyState.Patrol;
                }
                break;

            case EnemyState.Patrol:
                if (distToPlayer <= DetectRange)
                {
                    CurrentState = EnemyState.Chase;
                    break;
                }
                MoveToward(_patrolTarget, Speed * 0.6f);
                if (GlobalPosition.DistanceTo(_patrolTarget) < 12f)
                {
                    _stateTimer = 1.2f;
                    CurrentState = EnemyState.Idle;
                }
                break;

            case EnemyState.Chase:
                if (_player == null || distToPlayer > DetectRange * 1.4f)
                {
                    CurrentState = EnemyState.Idle;
                    _stateTimer = 1.0f;
                    break;
                }
                if (distToPlayer <= AttackRange)
                {
                    CurrentState = EnemyState.Attack;
                    break;
                }
                MoveToward(_player.GlobalPosition, Speed);
                break;

            case EnemyState.Attack:
                Velocity = Vector2.Zero;
                if (!_isWindingUp)
                {
                    if (_player == null || distToPlayer > AttackRange * 1.15f)
                    {
                        CurrentState = EnemyState.Chase;
                        break;
                    }
                    if (_attackTimer <= 0f)
                    {
                        _isWindingUp = true;
                        _windupTimer = AttackWindup;
                        _aimDir = (_player.GlobalPosition - GlobalPosition).Normalized();
                    }
                }
                else
                {
                    _windupTimer -= dt;
                    if (_windupTimer <= 0f)
                    {
                        _isWindingUp = false;
                        _attackTimer = AttackCooldown;
                        ExecuteAttack(distToPlayer);
                    }
                }
                break;
        }

        MoveAndSlide();
        UpdateAnimation();
        QueueRedraw();
    }

    private void ExecuteAttack(float distToPlayer)
    {
        _attackAnimTimer = 0.35f;
        if (IsRanged)
        {
            if (EnemyProjectileScene == null) return;
            var proj = EnemyProjectileScene.Instantiate<EnemyProjectile>();
            proj.GlobalPosition = GlobalPosition + _aimDir * 16f;
            proj.Direction = _aimDir;
            proj.Damage = Damage;
            proj.MaxRange = AttackRange + 50f;
            GetTree().CurrentScene.AddChild(proj);
        }
        else if (_player is PlayerController playerCtrl && distToPlayer <= AttackRange + 14f)
        {
            playerCtrl.TakeDamage(Damage);
        }
    }

    public override void _Draw()
    {
        if (CurrentState == EnemyState.Dead) return;

        // Subtle range ring when chasing or attacking
        if (CurrentState is EnemyState.Chase or EnemyState.Attack)
            DrawArc(Vector2.Zero, AttackRange, 0f, Mathf.Tau, 32, new Color(1f, 0.35f, 0.25f, 0.18f), 1.5f);

        // Enemy HP bar above head (shown when damaged or Elite)
        if (CurrentHp < MaxHp || IsElite)
        {
            float barW = IsElite ? 52f : 36f;
            float barH = 5f;
            Vector2 barPos = new(-barW * 0.5f, -34f);
            float ratio = Mathf.Clamp((float)CurrentHp / Mathf.Max(1, MaxHp), 0f, 1f);
            DrawRect(new Rect2(barPos, new Vector2(barW, barH)), new Color(0.1f, 0.1f, 0.12f, 0.85f));
            DrawRect(new Rect2(barPos, new Vector2(barW * ratio, barH)),
                IsElite ? new Color(1.0f, 0.78f, 0.2f) : new Color(0.9f, 0.22f, 0.22f));
        }

        // Telegraph warning during attack wind-up
        if (_isWindingUp)
        {
            float progress = 1f - Mathf.Clamp(_windupTimer / Mathf.Max(0.01f, AttackWindup), 0f, 1f);
            if (IsRanged)
            {
                DrawLine(Vector2.Zero, _aimDir * AttackRange, new Color(1f, 0.25f, 0.2f, 0.45f + progress * 0.4f), 2.5f);
            }
            else
            {
                DrawCircle(Vector2.Zero, AttackRange * progress, new Color(1f, 0.2f, 0.2f, 0.20f));
                DrawArc(Vector2.Zero, AttackRange, 0f, Mathf.Tau, 32, new Color(1f, 0.2f, 0.2f, 0.7f), 2.0f);
            }
        }
    }

    private void UpdateAnimation()
    {
        if (_sprite == null || _sprite.SpriteFrames == null) return;

        if (_isWindingUp || _attackAnimTimer > 0f)
        {
            _sprite.FlipH = _aimDir.X < 0f;
            if (_sprite.Animation != "attack") _sprite.Play("attack");
            return;
        }

        if (Velocity.LengthSquared() > 1f)
        {
            if (Mathf.Abs(Velocity.X) > 1f)
                _sprite.FlipH = Velocity.X < 0f;
            if (_sprite.Animation != "walk") _sprite.Play("walk");
        }
        else
        {
            if (_sprite.Animation != "idle") _sprite.Play("idle");
        }
    }

    private void UpdateTimers(float dt)
    {
        if (_stateTimer > 0f) _stateTimer -= dt;
        if (_attackTimer > 0f) _attackTimer -= dt;
        if (_attackAnimTimer > 0f) _attackAnimTimer -= dt;

        if (_flashTimer > 0f)
        {
            _flashTimer -= dt;
            if (_flashTimer <= 0f)
                Modulate = _baseColor;
        }
    }

    private void EnsurePlayerReference()
    {
        if (_player == null || !IsInstanceValid(_player))
            _player = GetTree().GetFirstNodeInGroup("player") as Node2D;
    }

    private void MoveToward(Vector2 target, float moveSpeed)
    {
        Vector2 dir = (target - GlobalPosition).Normalized();
        Velocity = dir * moveSpeed;
    }

    private void PickNewPatrolPoint()
    {
        float angle = (float)GD.RandRange(0, Mathf.Tau);
        float radius = (float)GD.RandRange(40, 110);
        _patrolTarget = _spawnPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    public void TakeDamage(int amount)
    {
        if (CurrentState == EnemyState.Dead || amount <= 0) return;

        CurrentHp -= amount;
        Modulate = new Color(2.2f, 2.2f, 2.2f);
        _flashTimer = 0.08f;
        SpawnDamageText(amount);

        if (CurrentState is EnemyState.Idle or EnemyState.Patrol)
            CurrentState = EnemyState.Chase;

        if (CurrentHp <= 0)
            Die();
    }

    private void SpawnDamageText(int amount)
    {
        var sceneRoot = GetTree().CurrentScene;
        if (sceneRoot == null) return;

        var lbl = new Label
        {
            Text = $"-{amount}",
            GlobalPosition = GlobalPosition + new Vector2((float)GD.RandRange(-12, 12), -36f),
            ZIndex = 20
        };
        lbl.AddThemeColorOverride("font_color", amount >= 30 ? new Color(1f, 0.85f, 0.2f) : Colors.White);
        lbl.AddThemeColorOverride("font_outline_color", Colors.Black);
        lbl.AddThemeConstantOverride("outline_size", 3);
        lbl.AddThemeFontSizeOverride("font_size", amount >= 30 ? 18 : 14);
        sceneRoot.AddChild(lbl);

        var tween = lbl.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(lbl, "position:y", lbl.Position.Y - 26f, 0.55f);
        tween.TweenProperty(lbl, "modulate:a", 0f, 0.55f);
        tween.Chain().TweenCallback(Callable.From(() => lbl.QueueFree()));
    }

    private void Die()
    {
        CurrentState = EnemyState.Dead;
        SpawnLoot();
        MapManager.Instance?.NotifyEnemyKilled(IsElite);
        QueueFree();
    }

    private void SpawnLoot()
    {
        if (LootDropScene == null) return;

        var expOrb = LootDropScene.Instantiate<LootDrop>();
        expOrb.Kind = LootDrop.LootKind.Exp;
        expOrb.ExpAmount = _expReward;
        expOrb.GlobalPosition = GlobalPosition + new Vector2(-10f, 0f);
        GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, expOrb);

        if (!string.IsNullOrEmpty(_dropItemId) && GD.Randf() <= _dropChance)
        {
            var matDrop = LootDropScene.Instantiate<LootDrop>();
            matDrop.Kind = LootDrop.LootKind.Material;
            matDrop.ItemId = _dropItemId;
            matDrop.ItemCount = IsElite ? 2 : 1;
            matDrop.GlobalPosition = GlobalPosition + new Vector2(10f, 0f);
            GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, matDrop);
        }
    }
}
