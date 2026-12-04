using Godot;
using System;
using System.Text.Json;

namespace TienLo.Core;

/// <summary>
/// Builds Godot SpriteFrames at runtime from LPC 64x64 sheets and PixelFX PNG+JSON sheets.
/// </summary>
public static class SpriteSheetHelper
{
    public static SpriteFrames BuildTeacherHeroSpriteFrames(string pngResPath)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default"))
            frames.RemoveAnimation("default");

        var tex = GD.Load<Texture2D>(pngResPath);
        if (tex == null)
        {
            GD.PrintErr($"[SpriteSheetHelper] Cannot load hero texture: {pngResPath}");
            return frames;
        }

        int fh = tex.GetHeight();
        int squareCount = Mathf.Max(1, tex.GetWidth() / Mathf.Max(1, fh));

        if (squareCount >= 41)
        {
            AddRangeAnim(frames, tex, "idle", 0, 7, fh, fh, 8.0, true);
            AddRangeAnim(frames, tex, "walk", 8, 15, fh, fh, 10.0, true);
            AddRangeAnim(frames, tex, "attack", 16, 23, fh, fh, 14.0, false);
            AddRangeAnim(frames, tex, "dash", 28, 33, fh, fh, 12.0, false);
            AddRangeAnim(frames, tex, "dead", 36, 40, fh, fh, 8.0, false);
            return frames;
        }

        const int totalFrames = 7;
        int fw = Mathf.Max(1, tex.GetWidth() / totalFrames);

        AddStripAnim(frames, tex, "idle", new[] { 0 }, fw, fh, 4.0, true);
        AddStripAnim(frames, tex, "walk", new[] { 1, 2 }, fw, fh, 7.5, true);
        AddStripAnim(frames, tex, "dash", new[] { 3 }, fw, fh, 10.0, false);
        AddStripAnim(frames, tex, "attack", new[] { 3, 4, 6 }, fw, fh, 12.0, false);
        AddStripAnim(frames, tex, "dead", new[] { 5 }, fw, fh, 1.0, false);
        return frames;
    }

    public static SpriteFrames BuildTeacherMonsterSpriteFrames(string pngResPath)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default"))
            frames.RemoveAnimation("default");

        var tex = GD.Load<Texture2D>(pngResPath);
        if (tex == null)
        {
            GD.PrintErr($"[SpriteSheetHelper] Cannot load monster texture: {pngResPath}");
            return frames;
        }

        int frameSize = Mathf.Max(1, tex.GetHeight());
        int count = Mathf.Max(1, tex.GetWidth() / frameSize);

        if (count >= 24)
        {
            AddRangeAnim(frames, tex, "idle", 0, 7, frameSize, 8.0, true);
            AddRangeAnim(frames, tex, "walk", 8, 15, frameSize, 10.0, true);
            AddRangeAnim(frames, tex, "attack", 16, 23, frameSize, 14.0, false);
        }
        else if (count >= 16)
        {
            AddRangeAnim(frames, tex, "idle", 0, 3, frameSize, 6.0, true);
            AddRangeAnim(frames, tex, "walk", 4, 9, frameSize, 10.0, true);
            AddRangeAnim(frames, tex, "attack", 10, 15, frameSize, 12.0, false);
        }
        else
        {
            AddRangeAnim(frames, tex, "idle", 0, count - 1, frameSize, 8.0, true);
            AddRangeAnim(frames, tex, "walk", 0, count - 1, frameSize, 10.0, true);
            AddRangeAnim(frames, tex, "attack", 0, count - 1, frameSize, 12.0, false);
        }

        return frames;
    }

    public static SpriteFrames BuildFixedCountStripSpriteFrames(
        string pngResPath, int frameCount, string animName = "default", double fps = 18.0, bool loop = false)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default") && animName != "default")
            frames.RemoveAnimation("default");

        var tex = GD.Load<Texture2D>(pngResPath);
        if (tex == null)
        {
            GD.PrintErr($"[SpriteSheetHelper] Cannot load fixed strip: {pngResPath}");
            return frames;
        }

        int fw = Mathf.Max(1, tex.GetWidth() / Mathf.Max(1, frameCount));
        int fh = tex.GetHeight();
        AddRangeAnim(frames, tex, animName, 0, frameCount - 1, fw, fh, fps, loop);
        return frames;
    }

    private static void AddRangeAnim(
        SpriteFrames frames, Texture2D tex, string name, int startIdx, int endIdx, int size, double fps, bool loop)
    {
        AddRangeAnim(frames, tex, name, startIdx, endIdx, size, size, fps, loop);
    }

    private static void AddRangeAnim(
        SpriteFrames frames, Texture2D tex, string name, int startIdx, int endIdx, int fw, int fh, double fps, bool loop)
    {
        frames.AddAnimation(name);
        frames.SetAnimationSpeed(name, fps);
        frames.SetAnimationLoop(name, loop);
        for (int i = startIdx; i <= endIdx; i++)
        {
            frames.AddFrame(name, new AtlasTexture
            {
                Atlas = tex,
                Region = new Rect2(i * fw, 0, fw, fh)
            });
        }
    }

    public static SpriteFrames BuildSquareStripSpriteFrames(string pngResPath, string animName = "default", double fps = 10.0)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default") && animName != "default")
            frames.RemoveAnimation("default");

        var tex = GD.Load<Texture2D>(pngResPath);
        if (tex == null)
        {
            GD.PrintErr($"[SpriteSheetHelper] Cannot load strip texture: {pngResPath}");
            return frames;
        }

        int frameSize = Mathf.Max(1, tex.GetHeight());
        int count = Mathf.Max(1, tex.GetWidth() / frameSize);
        if (!frames.HasAnimation(animName))
            frames.AddAnimation(animName);
        frames.SetAnimationSpeed(animName, fps);
        frames.SetAnimationLoop(animName, true);

        for (int i = 0; i < count; i++)
        {
            frames.AddFrame(animName, new AtlasTexture
            {
                Atlas = tex,
                Region = new Rect2(i * frameSize, 0, frameSize, frameSize)
            });
        }
        return frames;
    }

    private static void AddStripAnim(
        SpriteFrames frames, Texture2D tex, string name, int[] indices, int fw, int fh, double fps, bool loop)
    {
        frames.AddAnimation(name);
        frames.SetAnimationSpeed(name, fps);
        frames.SetAnimationLoop(name, loop);
        foreach (int idx in indices)
        {
            frames.AddFrame(name, new AtlasTexture
            {
                Atlas = tex,
                Region = new Rect2(idx * fw, 0, fw, fh)
            });
        }
    }

    public static SpriteFrames BuildLpcSpriteFrames(string walkResPath, string? idleResPath = null)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default"))
            frames.RemoveAnimation("default");

        var walkTex = GD.Load<Texture2D>(walkResPath);
        if (walkTex == null)
        {
            GD.PrintErr($"[SpriteSheetHelper] Cannot load LPC walk texture: {walkResPath}");
            return frames;
        }

        string[] dirs = { "up", "left", "down", "right" };
        for (int row = 0; row < 4; row++)
        {
            string walkAnim = $"walk_{dirs[row]}";
            frames.AddAnimation(walkAnim);
            frames.SetAnimationSpeed(walkAnim, 10.0);
            frames.SetAnimationLoop(walkAnim, true);

            for (int col = 0; col < 9; col++)
            {
                frames.AddFrame(walkAnim, new AtlasTexture
                {
                    Atlas = walkTex,
                    Region = new Rect2(col * 64, row * 64, 64, 64)
                });
            }
        }

        Texture2D? idleTex = !string.IsNullOrEmpty(idleResPath) ? GD.Load<Texture2D>(idleResPath) : null;
        for (int row = 0; row < 4; row++)
        {
            string idleAnim = $"idle_{dirs[row]}";
            frames.AddAnimation(idleAnim);
            frames.SetAnimationSpeed(idleAnim, 3.0);
            frames.SetAnimationLoop(idleAnim, true);

            if (idleTex != null)
            {
                int cols = Mathf.Max(1, idleTex.GetWidth() / 64);
                for (int col = 0; col < cols; col++)
                {
                    frames.AddFrame(idleAnim, new AtlasTexture
                    {
                        Atlas = idleTex,
                        Region = new Rect2(col * 64, row * 64, 64, 64)
                    });
                }
            }
            else
            {
                frames.AddFrame(idleAnim, new AtlasTexture
                {
                    Atlas = walkTex,
                    Region = new Rect2(0, row * 64, 64, 64)
                });
            }
        }

        return frames;
    }

    public static SpriteFrames BuildPixelFxSpriteFrames(
        string jsonResPath,
        string pngResPath,
        string animName = "default",
        bool loop = true,
        double fps = 24.0)
    {
        var frames = new SpriteFrames();
        if (frames.HasAnimation("default") && animName != "default")
            frames.RemoveAnimation("default");
        if (!frames.HasAnimation(animName))
            frames.AddAnimation(animName);

        frames.SetAnimationLoop(animName, loop);
        frames.SetAnimationSpeed(animName, fps);

        var tex = GD.Load<Texture2D>(pngResPath);
        if (tex == null || !FileAccess.FileExists(jsonResPath))
        {
            GD.PrintErr($"[SpriteSheetHelper] Missing PixelFX asset: {pngResPath} or {jsonResPath}");
            return frames;
        }

        using var file = FileAccess.Open(jsonResPath, FileAccess.ModeFlags.Read);
        using var doc = JsonDocument.Parse(file.GetAsText());

        if (doc.RootElement.TryGetProperty("frames", out var arr))
        {
            foreach (var item in arr.EnumerateArray())
            {
                var rect = item.GetProperty("frame");
                int x = rect.GetProperty("x").GetInt32();
                int y = rect.GetProperty("y").GetInt32();
                int w = rect.GetProperty("w").GetInt32();
                int h = rect.GetProperty("h").GetInt32();

                frames.AddFrame(animName, new AtlasTexture
                {
                    Atlas = tex,
                    Region = new Rect2(x, y, w, h)
                });
            }
        }

        return frames;
    }

    public static string DirectionSuffix(Vector2 velocity, string fallback = "down")
    {
        if (velocity.LengthSquared() < 1f) return fallback;
        if (Mathf.Abs(velocity.X) > Mathf.Abs(velocity.Y))
            return velocity.X >= 0f ? "right" : "left";
        return velocity.Y >= 0f ? "down" : "up";
    }
}
