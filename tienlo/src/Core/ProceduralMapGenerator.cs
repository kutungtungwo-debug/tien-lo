using Godot;
using System;
using System.Collections.Generic;
using TienLo.Gameplay;

namespace TienLo.Core;

/// <summary>
/// Generates a randomized 2D cultivation map floor using the teacher's pixel-art tilesets,
/// mossy rock obstacles, PixelFX props, weather, herbs, portal, and mixed-pool enemies.
/// </summary>
public static class ProceduralMapGenerator
{
    private readonly record struct FloorTheme(
        string Name,
        string TilePath,
        string PeakPath,
        string HousePath,
        string CenterpiecePath,
        string PillarPath,
        Color Tint,
        Color BorderTint,
        Color VoidColor,
        bool UseDeadTrees);

    private static readonly FloorTheme[] Themes =
    {
        new(
            "Ngoại Vi Sơn Môn",
            "res://assets/tilesets/tile-grass.png",
            "res://assets/tilesets/prop-peak-4f8a4a.png",
            "res://assets/tilesets/house-N-3.png",
            "res://assets/tilesets/dp-ao-sen-m.png",
            "res://assets/tilesets/dp-cot-bua-m.png",
            Colors.White,
            new Color(0.52f, 0.68f, 0.50f),
            new Color(0.08f, 0.14f, 0.09f),
            false),
        new(
            "Đầm Lầy U Minh",
            "res://assets/tilesets/tile-dfloor.png",
            "res://assets/tilesets/prop-peak-4a3a5a.png",
            "res://assets/tilesets/house-W-3.png",
            "res://assets/tilesets/dp-ao-sen-m.png",
            "res://assets/tilesets/prop-icepillar.png",
            new Color(0.74f, 0.84f, 1.0f),
            new Color(0.46f, 0.55f, 0.80f),
            new Color(0.06f, 0.08f, 0.14f),
            true),
        new(
            "Hang Đá Cổ Tịch",
            "res://assets/tilesets/tile-stone.png",
            "res://assets/tilesets/prop-peak-8a8070.png",
            "res://assets/tilesets/house-B-3.png",
            "res://assets/tilesets/dp-linh-thach-m.png",
            "res://assets/tilesets/prop-crystal.png",
            new Color(0.90f, 0.88f, 0.85f),
            new Color(0.58f, 0.56f, 0.54f),
            new Color(0.10f, 0.09f, 0.09f),
            false),
        new(
            "Huyết Vực Ma Lâm",
            "res://assets/tilesets/tile-dfloor.png",
            "res://assets/tilesets/prop-peak-5e566a.png",
            "res://assets/tilesets/house-B-3.png",
            "res://assets/tilesets/dp-dai-toa-m.png",
            "res://assets/tilesets/prop-blackpillar.png",
            new Color(1.0f, 0.60f, 0.64f),
            new Color(0.72f, 0.34f, 0.38f),
            new Color(0.12f, 0.04f, 0.06f),
            true),
    };

    public static (Node2D MapRoot, string ThemeName, Vector2 SpawnPos, Vector2 MapHalfSize) GenerateFloor(
        int floorNumber,
        List<string> enemyPool,
        PackedScene enemyScene,
        PackedScene herbScene,
        PackedScene portalScene)
    {
        var theme = Themes[(floorNumber - 1) % Themes.Length];
        float width = (float)GD.RandRange(1344, 1728);
        float height = (float)GD.RandRange(912, 1152);
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;

        var root = new Node2D
        {
            Name = $"Tầng {floorNumber}: {theme.Name}",
            YSortEnabled = true
        };

        // 0. Deep atmospheric void backdrop beyond map borders
        root.AddChild(new ColorRect
        {
            Color = theme.VoidColor,
            Position = new Vector2(-halfW - 900f, -halfH - 900f),
            Size = new Vector2(width + 1800f, height + 1800f),
            ZIndex = -20
        });

        // 1. Tiled pixel-art ground from 16x16 strip (scaled 3x -> 48x48px tiles)
        var groundTex = CreateTiledPatchFromStrip(theme.TilePath, floorNumber);
        root.AddChild(new TextureRect
        {
            Name = "FloorTiles",
            Texture = groundTex,
            StretchMode = TextureRect.StretchModeEnum.Tile,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = theme.Tint,
            Position = new Vector2(-halfW, -halfH),
            Size = new Vector2(width / 3f, height / 3f),
            Scale = new Vector2(3f, 3f),
            ZIndex = -10
        });

        // 2. Spawn & Portal on opposite sides
        Vector2 spawnPos = new(-halfW + 160f, (float)GD.RandRange(-halfH * 0.32f, halfH * 0.32f));
        Vector2 portalPos = new(halfW - 160f, (float)GD.RandRange(-halfH * 0.32f, halfH * 0.32f));

        // 3. Stone plazas around Spawn/Portal & winding cultivation path between them
        DrawPathAndPlazas(root, spawnPos, portalPos, theme.Tint, floorNumber);

        // 4. Visible stone walls, mountain peaks & lush perimeter framing
        CreateWallsAndFraming(root, width, height, theme);

        root.AddChild(new Marker2D { Name = "SpawnPoint", Position = spawnPos });

        if (floorNumber == 1)
            SpawnVillageElderNpc(root, spawnPos + new Vector2(88f, -52f));

        var portal = portalScene.Instantiate<MapPortal>();
        portal.Position = portalPos;
        portal.GoToNextProceduralFloor = true;
        root.AddChild(portal);

        // 5. Scenic Landmarks (Pavilion/House, Lotus Pond or Spirit Crystal, Rune Pillars)
        var landmarkPositions = SpawnLandmarks(root, theme, floorNumber, halfW, halfH, spawnPos, portalPos);

        // 6. Mossy rock & tree obstacles
        var rockTex = GD.Load<Texture2D>("res://assets/tilesets/dp-da-reu-m.png");
        var treeTex = GD.Load<Texture2D>(theme.UseDeadTrees
            ? "res://assets/tilesets/prop-deadtree.png"
            : "res://assets/tilesets/prop-oldtree.png");
        var bushTex = GD.Load<Texture2D>("res://assets/tilesets/prop-bush.png");
        var lanternTex = GD.Load<Texture2D>("res://assets/tilesets/prop-lantern.png");

        int obstacleCount = GD.RandRange(8, 13);
        for (int i = 0; i < obstacleCount; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 125f, halfH - 125f, spawnPos, portalPos, 185f, landmarkPositions, 120f);
            bool isTree = i % 2 == 0;
            root.AddChild(CreateObstacle(
                pos,
                isTree ? treeTex : rockTex,
                isTree ? 2.0f : 1.0f,
                isTree ? new Vector2(44f, 28f) : new Vector2(50f, 34f)));
        }

        // Bushes & grass tufts
        if (bushTex != null)
        {
            for (int i = 0; i < 14; i++)
            {
                Vector2 pos = PickSafePosition(halfW - 85f, halfH - 85f, spawnPos, portalPos, 95f, landmarkPositions, 75f);
                root.AddChild(new Sprite2D
                {
                    Position = pos,
                    Texture = bushTex,
                    Scale = new Vector2(2.2f, 2.2f),
                    Modulate = theme.Tint,
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    ZIndex = -6
                });
            }
        }

        // Lanterns flanking Spawn, Portal, and scattered along the realm
        if (lanternTex != null)
        {
            SpawnLantern(root, lanternTex, spawnPos + new Vector2(-58f, -54f));
            SpawnLantern(root, lanternTex, portalPos + new Vector2(56f, -54f));
            for (int i = 0; i < 3; i++)
            {
                Vector2 pos = PickSafePosition(halfW - 120f, halfH - 120f, spawnPos, portalPos, 150f, landmarkPositions, 90f);
                SpawnLantern(root, lanternTex, pos);
            }
        }

        // 7. Ground decals (flowers & dirt patches)
        SpawnGroundDecals(root, floorNumber, halfW, halfH, spawnPos, portalPos, theme.Tint);

        // 8. PixelFX decorative props (braziers / spirit flames & wisps)
        SpawnDecorativeProps(root, floorNumber, halfW, halfH, spawnPos, portalPos, landmarkPositions);

        // 9. Spirit herbs
        int herbCount = GD.RandRange(3, 5);
        for (int i = 0; i < herbCount; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 95f, halfH - 95f, spawnPos, portalPos, 140f, landmarkPositions, 80f);
            var herb = herbScene.Instantiate<HerbNode>();
            herb.Position = pos;
            herb.ItemId = (floorNumber >= 2 && GD.Randf() < 0.45f) ? "linh_thao_2" : "linh_thao_1";
            root.AddChild(herb);
        }

        // 10. Enemies from combined pool of previous 2 floors
        int enemyCount = Math.Min(5 + floorNumber * 2, 18);
        for (int i = 0; i < enemyCount; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 105f, halfH - 105f, spawnPos, portalPos, 230f, landmarkPositions, 95f);
            string enemyId = enemyPool[GD.RandRange(0, enemyPool.Count - 1)];
            var enemy = enemyScene.Instantiate<EnemyFSM>();
            enemy.Position = pos;
            enemy.ConfigureSpawn(enemyId, floorNumber, isElite: false);
            root.AddChild(enemy);
        }

        // 11. Ambient weather overlay (cherry blossoms / fireflies)
        AddWeatherOverlay(root, floorNumber);

        return (root, theme.Name, spawnPos, new Vector2(halfW, halfH));
    }

    private static void DrawPathAndPlazas(
        Node2D root, Vector2 spawnPos, Vector2 portalPos, Color tint, int seed)
    {
        var terraceTex = CreateTiledPatchFromStrip("res://assets/tilesets/tile-terrace.png", seed + 11);
        if (terraceTex != null)
        {
            AddPlaza(root, terraceTex, spawnPos, new Vector2(144f, 144f), tint);
            AddPlaza(root, terraceTex, portalPos, new Vector2(144f, 144f), tint);
        }

        var pathTex = GD.Load<Texture2D>("res://assets/tilesets/tile-path.png");
        if (pathTex == null) return;

        int tileW = Mathf.Max(1, pathTex.GetHeight());
        int variants = Mathf.Max(1, pathTex.GetWidth() / tileW);
        var rng = new Random(seed * 3571);

        int steps = 28;
        float curveAmp = (float)rng.Next(-95, 96);
        for (int i = 1; i < steps; i++)
        {
            float t = (float)i / steps;
            Vector2 basePos = spawnPos.Lerp(portalPos, t);
            float wave = Mathf.Sin(t * Mathf.Pi * 2f) * curveAmp;
            Vector2 pathPos = basePos + new Vector2(0f, wave);

            int variant = rng.Next(0, variants);
            root.AddChild(new Sprite2D
            {
                Position = pathPos,
                Texture = new AtlasTexture
                {
                    Atlas = pathTex,
                    Region = new Rect2(variant * tileW, 0, tileW, tileW)
                },
                Scale = new Vector2(3.2f, 3.2f),
                Modulate = new Color(tint.R, tint.G, tint.B, 0.92f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                ZIndex = -9
            });

            // Occasional side stone to widen the path organically
            if (i % 3 == 0)
            {
                int sideVar = rng.Next(0, variants);
                float offsetY = (i % 2 == 0) ? 26f : -26f;
                root.AddChild(new Sprite2D
                {
                    Position = pathPos + new Vector2((float)rng.Next(-10, 11), offsetY),
                    Texture = new AtlasTexture
                    {
                        Atlas = pathTex,
                        Region = new Rect2(sideVar * tileW, 0, tileW, tileW)
                    },
                    Scale = new Vector2(2.6f, 2.6f),
                    Modulate = new Color(tint.R, tint.G, tint.B, 0.82f),
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    ZIndex = -9
                });
            }
        }
    }

    private static void AddPlaza(Node2D root, Texture2D tex, Vector2 center, Vector2 size, Color tint)
    {
        root.AddChild(new TextureRect
        {
            Texture = tex,
            StretchMode = TextureRect.StretchModeEnum.Tile,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = new Color(tint.R, tint.G, tint.B, 0.95f),
            Position = center - size * 0.5f,
            Size = size / 3f,
            Scale = new Vector2(3f, 3f),
            ZIndex = -9
        });
    }

    private static List<Vector2> SpawnLandmarks(
        Node2D root,
        FloorTheme theme,
        int floorNumber,
        float halfW,
        float halfH,
        Vector2 spawnPos,
        Vector2 portalPos)
    {
        var placed = new List<Vector2>();

        // 1. Sect Pavilion / Ancient House in upper or lower vista
        var houseTex = GD.Load<Texture2D>(theme.HousePath);
        if (houseTex != null)
        {
            float sideY = (floorNumber % 2 == 1) ? -halfH * 0.52f : halfH * 0.48f;
            Vector2 housePos = new((float)GD.RandRange(-halfW * 0.25f, halfW * 0.25f), sideY);
            if (housePos.DistanceTo(spawnPos) >= 180f && housePos.DistanceTo(portalPos) >= 180f)
            {
                root.AddChild(CreateObstacle(housePos, houseTex, 2.2f, new Vector2(82f, 52f)));
                placed.Add(housePos);

                var lanternTex = GD.Load<Texture2D>("res://assets/tilesets/prop-lantern.png");
                if (lanternTex != null)
                    SpawnLantern(root, lanternTex, housePos + new Vector2(58f, 34f));
            }
        }

        // 2. Centerpiece (Lotus Pond / Spirit Stone / Grand Dais) on opposite half from house
        var centerTex = GD.Load<Texture2D>(theme.CenterpiecePath);
        if (centerTex != null)
        {
            float sideY = (floorNumber % 2 == 1) ? halfH * 0.44f : -halfH * 0.44f;
            Vector2 centerPos = new((float)GD.RandRange(-halfW * 0.28f, halfW * 0.28f), sideY);
            if (centerPos.DistanceTo(spawnPos) >= 180f && centerPos.DistanceTo(portalPos) >= 180f)
            {
                root.AddChild(CreateObstacle(centerPos, centerTex, 1.9f, new Vector2(96f, 58f)));
                placed.Add(centerPos);
            }
        }

        // 3. Rune Pillars / Crystal Clusters / Broken Swords (2-3 scenic spots)
        var pillarTex = GD.Load<Texture2D>(theme.PillarPath);
        var swordTex = GD.Load<Texture2D>("res://assets/tilesets/prop-broken-sword.png");
        for (int i = 0; i < 3; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 140f, halfH - 140f, spawnPos, portalPos, 175f, placed, 140f);
            if (pillarTex != null)
            {
                // Multi-frame strip props (prop-crystal, prop-icepillar, prop-blackpillar) vs single-sprite dp-cot-bua-m
                if (pillarTex.GetWidth() <= 40 && pillarTex.GetHeight() <= 32)
                {
                    int fw = Mathf.Max(1, pillarTex.GetWidth() / 2);
                    int fh = pillarTex.GetHeight();
                    int idx = i % 2;
                    var atlas = new AtlasTexture { Atlas = pillarTex, Region = new Rect2(idx * fw, 0, fw, fh) };
                    root.AddChild(CreateObstacle(pos, atlas, 2.4f, new Vector2(34f, 26f)));
                }
                else
                {
                    root.AddChild(CreateObstacle(pos, pillarTex, 1.35f, new Vector2(38f, 30f)));
                }
                placed.Add(pos);

                if (swordTex != null && i < 2)
                {
                    int sw = Mathf.Max(1, swordTex.GetWidth() / 3);
                    int sh = swordTex.GetHeight();
                    root.AddChild(new Sprite2D
                    {
                        Position = pos + new Vector2((i % 2 == 0) ? 38f : -38f, 18f),
                        Texture = new AtlasTexture { Atlas = swordTex, Region = new Rect2((i % 3) * sw, 0, sw, sh) },
                        Scale = new Vector2(2.0f, 2.0f),
                        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                        ZIndex = -7
                    });
                }
            }
        }

        return placed;
    }

    private static Texture2D? CreateTiledPatchFromStrip(string stripResPath, int seed)
    {
        var stripTex = GD.Load<Texture2D>(stripResPath);
        if (stripTex == null) return null;

        Image src = stripTex.GetImage();
        if (src.GetFormat() != Image.Format.Rgba8)
            src.Convert(Image.Format.Rgba8);

        int tileSize = Mathf.Max(1, src.GetHeight());
        int variants = Mathf.Max(1, src.GetWidth() / tileSize);
        const int grid = 16; // 16x16 tiles = 256x256 px patch

        var patch = Image.CreateEmpty(grid * tileSize, grid * tileSize, false, Image.Format.Rgba8);
        var rng = new Random(seed * 7919);

        for (int ty = 0; ty < grid; ty++)
        {
            for (int tx = 0; tx < grid; tx++)
            {
                int variant = rng.Next(0, variants);
                patch.BlitRect(
                    src,
                    new Rect2I(variant * tileSize, 0, tileSize, tileSize),
                    new Vector2I(tx * tileSize, ty * tileSize));
            }
        }

        return ImageTexture.CreateFromImage(patch);
    }

    private static void CreateWallsAndFraming(Node2D root, float width, float height, FloorTheme theme)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        var bounds = new StaticBody2D { Name = "MapBounds" };

        AddWall(bounds, new Vector2(0, -halfH - 20f), new Vector2(width + 80f, 40f));
        AddWall(bounds, new Vector2(0, halfH + 20f), new Vector2(width + 80f, 40f));
        AddWall(bounds, new Vector2(-halfW - 20f, 0), new Vector2(40f, height + 80f));
        AddWall(bounds, new Vector2(halfW + 20f, 0), new Vector2(40f, height + 80f));
        root.AddChild(bounds);

        var wallTex = CreateTiledPatchFromStrip("res://assets/tilesets/tile-dwall.png", 1);
        if (wallTex != null)
        {
            AddBorderTiles(root, wallTex, -halfW - 24f, -halfH - 24f, width + 48f, 24f, theme.BorderTint);
            AddBorderTiles(root, wallTex, -halfW - 24f, halfH, width + 48f, 24f, theme.BorderTint);
            AddBorderTiles(root, wallTex, -halfW - 24f, -halfH, 24f, height, theme.BorderTint);
            AddBorderTiles(root, wallTex, halfW, -halfH, 24f, height, theme.BorderTint);
        }

        // Mountain peaks along the northern horizon
        var peakTex = GD.Load<Texture2D>(theme.PeakPath);
        if (peakTex != null)
        {
            int pw = Mathf.Max(1, peakTex.GetWidth() / 3);
            int ph = peakTex.GetHeight();
            int idx = 0;
            for (float x = -halfW + 30f; x <= halfW - 30f; x += 68f)
            {
                root.AddChild(new Sprite2D
                {
                    Position = new Vector2(x, -halfH - 22f),
                    Texture = new AtlasTexture
                    {
                        Atlas = peakTex,
                        Region = new Rect2((idx % 3) * pw, 0, pw, ph)
                    },
                    Scale = new Vector2(2.8f, 2.8f),
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    ZIndex = -4
                });
                idx++;
            }
        }

        // Outer treeline framing on left, right, and bottom edges
        var treeTex = GD.Load<Texture2D>(theme.UseDeadTrees
            ? "res://assets/tilesets/prop-deadtree.png"
            : "res://assets/tilesets/prop-oldtree.png");
        if (treeTex != null)
        {
            for (float y = -halfH + 40f; y <= halfH - 40f; y += 110f)
            {
                AddFramingTree(root, treeTex, new Vector2(-halfW - 34f, y), theme.Tint);
                AddFramingTree(root, treeTex, new Vector2(halfW + 34f, y), theme.Tint);
            }
            for (float x = -halfW + 70f; x <= halfW - 70f; x += 130f)
            {
                AddFramingTree(root, treeTex, new Vector2(x, halfH + 26f), theme.Tint);
            }
        }
    }

    private static void AddFramingTree(Node2D root, Texture2D treeTex, Vector2 pos, Color tint)
    {
        root.AddChild(new Sprite2D
        {
            Position = pos,
            Texture = treeTex,
            Scale = new Vector2(2.1f, 2.1f),
            Modulate = tint,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            ZIndex = -3
        });
    }

    private static void AddBorderTiles(
        Node2D root, Texture2D tex, float x, float y, float w, float h, Color tint)
    {
        root.AddChild(new TextureRect
        {
            Texture = tex,
            StretchMode = TextureRect.StretchModeEnum.Tile,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Modulate = tint,
            Position = new Vector2(x, y),
            Size = new Vector2(w / 2f, h / 2f),
            Scale = new Vector2(2f, 2f),
            ZIndex = -5
        });
    }

    private static void AddWall(StaticBody2D parent, Vector2 pos, Vector2 size)
    {
        parent.AddChild(new CollisionShape2D
        {
            Position = pos,
            Shape = new RectangleShape2D { Size = size }
        });
    }

    private static StaticBody2D CreateObstacle(
        Vector2 pos, Texture2D? propTex, float spriteScale = 1.0f, Vector2? colliderSize = null)
    {
        var obstacle = new StaticBody2D { Position = pos };
        obstacle.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = colliderSize ?? new Vector2(54f, 38f) }
        });
        if (propTex != null)
        {
            obstacle.AddChild(new Sprite2D
            {
                Texture = propTex,
                Scale = new Vector2(spriteScale, spriteScale),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            });
        }
        return obstacle;
    }

    private static void SpawnLantern(Node2D root, Texture2D lanternTex, Vector2 pos)
    {
        root.AddChild(new Sprite2D
        {
            Position = pos,
            Texture = lanternTex,
            Scale = new Vector2(1.8f, 1.8f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        });
    }

    private static void SpawnGroundDecals(
        Node2D root, int floorNumber, float halfW, float halfH, Vector2 spawnPos, Vector2 portalPos, Color tint)
    {
        if (floorNumber % 4 == 1)
        {
            var flowerTex = GD.Load<Texture2D>("res://assets/tilesets/decal-flowers.png");
            if (flowerTex != null)
            {
                for (int i = 0; i < 22; i++)
                {
                    Vector2 pos = PickSafePosition(halfW - 65f, halfH - 65f, spawnPos, portalPos, 55f);
                    int idx = GD.RandRange(0, 2);
                    root.AddChild(new Sprite2D
                    {
                        Position = pos,
                        Texture = new AtlasTexture { Atlas = flowerTex, Region = new Rect2(idx * 7, 0, 7, 6) },
                        Scale = new Vector2(2.6f, 2.6f),
                        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                        ZIndex = -8
                    });
                }
            }
        }

        var dirtTex = GD.Load<Texture2D>("res://assets/tilesets/decal-dirt.png");
        if (dirtTex != null)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 pos = PickSafePosition(halfW - 80f, halfH - 80f, spawnPos, portalPos, 70f);
                int col = GD.RandRange(0, 3);
                int row = GD.RandRange(0, 1);
                root.AddChild(new Sprite2D
                {
                    Position = pos,
                    Texture = new AtlasTexture { Atlas = dirtTex, Region = new Rect2(col * 36, row * 16, 36, 16) },
                    Scale = new Vector2(2.2f, 2.2f),
                    Modulate = new Color(tint.R, tint.G, tint.B, 0.72f),
                    TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                    ZIndex = -8
                });
            }
        }
    }

    private static void SpawnDecorativeProps(
        Node2D root,
        int floorNumber,
        float halfW,
        float halfH,
        Vector2 spawnPos,
        Vector2 portalPos,
        List<Vector2> landmarks)
    {
        bool useSpiritFlame = floorNumber % 2 == 0;
        string fireJson = useSpiritFlame
            ? "res://assets/vfx/fire/spirit-flame/spirit-flame.json"
            : "res://assets/vfx/fire/brazier/brazier.json";
        string firePng = useSpiritFlame
            ? "res://assets/vfx/fire/spirit-flame/spirit-flame.png"
            : "res://assets/vfx/fire/brazier/brazier.png";

        var fireFrames = SpriteSheetHelper.BuildPixelFxSpriteFrames(fireJson, firePng, "default", true, 16.0);
        int propCount = GD.RandRange(4, 6);
        for (int i = 0; i < propCount; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 105f, halfH - 105f, spawnPos, portalPos, 140f, landmarks, 85f);
            var anim = new AnimatedSprite2D
            {
                Position = pos,
                SpriteFrames = fireFrames,
                Scale = new Vector2(0.85f, 0.85f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            anim.Play("default");
            root.AddChild(anim);
        }

        var wispFrames = SpriteSheetHelper.BuildPixelFxSpriteFrames(
            "res://assets/vfx/critters/wisp/wisp.json",
            "res://assets/vfx/critters/wisp/wisp.png",
            "default", true, 18.0);
        for (int i = 0; i < 4; i++)
        {
            Vector2 pos = PickSafePosition(halfW - 100f, halfH - 100f, spawnPos, portalPos, 120f);
            var wisp = new AnimatedSprite2D
            {
                Position = pos,
                SpriteFrames = wispFrames,
                Scale = new Vector2(0.75f, 0.75f),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            wisp.Play("default");
            root.AddChild(wisp);
        }
    }

    private static void AddWeatherOverlay(Node2D root, int floorNumber)
    {
        bool blossoms = floorNumber % 2 == 1;
        string json = blossoms
            ? "res://assets/vfx/weather/cherry-blossoms/cherry-blossoms.json"
            : "res://assets/vfx/weather/fireflies/fireflies.json";
        string png = blossoms
            ? "res://assets/vfx/weather/cherry-blossoms/cherry-blossoms.png"
            : "res://assets/vfx/weather/fireflies/fireflies.png";

        var frames = SpriteSheetHelper.BuildPixelFxSpriteFrames(json, png, "default", true, 20.0);
        var layer = new CanvasLayer { Layer = 0 };
        var weatherSprite = new AnimatedSprite2D
        {
            Position = new Vector2(640f, 360f),
            Scale = new Vector2(4.0f, 4.0f),
            SpriteFrames = frames,
            Modulate = new Color(1f, 1f, 1f, 0.75f),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        weatherSprite.Play("default");
        layer.AddChild(weatherSprite);
        root.AddChild(layer);
    }

    private static void SpawnVillageElderNpc(Node2D root, Vector2 pos)
    {
        var tex = GD.Load<Texture2D>("res://assets/sprites/npc-truong-thon.png");
        if (tex == null) return;

        var npc = new Node2D { Name = "NPC_TruongThon", Position = pos };
        int fw = Mathf.Max(1, tex.GetWidth() / 7);
        int fh = tex.GetHeight();
        npc.AddChild(new Sprite2D
        {
            Texture = new AtlasTexture { Atlas = tex, Region = new Rect2(0, 0, fw, fh) },
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        });
        var tag = new Label
        {
            Text = "Trưởng Thôn",
            Position = new Vector2(-45f, -38f),
            Size = new Vector2(90f, 20f),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        tag.AddThemeColorOverride("font_color", new Color(1f, 0.9f, 0.45f));
        tag.AddThemeColorOverride("font_outline_color", Colors.Black);
        tag.AddThemeConstantOverride("outline_size", 3);
        tag.AddThemeFontSizeOverride("font_size", 12);
        npc.AddChild(tag);
        root.AddChild(npc);
    }

    private static Vector2 PickSafePosition(
        float limitX,
        float limitY,
        Vector2 avoidA,
        Vector2 avoidB,
        float minDist,
        List<Vector2>? extraAvoid = null,
        float extraDist = 90f)
    {
        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2 candidate = new(
                (float)GD.RandRange(-limitX, limitX),
                (float)GD.RandRange(-limitY, limitY));

            if (candidate.DistanceTo(avoidA) < minDist || candidate.DistanceTo(avoidB) < 95f)
                continue;

            bool tooClose = false;
            if (extraAvoid != null)
            {
                foreach (var p in extraAvoid)
                {
                    if (candidate.DistanceTo(p) < extraDist)
                    {
                        tooClose = true;
                        break;
                    }
                }
            }

            if (!tooClose)
                return candidate;
        }
        return Vector2.Zero;
    }
}
