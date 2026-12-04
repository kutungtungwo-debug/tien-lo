using Godot;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace TienLo.Core;

/// <summary>
/// Lightweight, non-blocking pilot & A/B experiment telemetry logger.
/// Records a local CSV entry in user://pilot_local_log.csv and,
/// when SupabaseUrl + SupabaseAnonKey are configured, sends events to PostgreSQL.
/// </summary>
public static class PilotTelemetry
{
    // Điền URL & Anon Key từ Supabase -> Project Settings -> API
    private const string SupabaseUrl = "";
    private const string SupabaseAnonKey = "";
    private const string BuildVersion = "0.1-test";

    private const string DeviceIdPath = "user://pilot_device_id.txt";
    private const string AbGroupPath = "user://pilot_ab_group.txt";
    private const string LocalLogPath = "user://pilot_local_log.csv";

    private static readonly System.Net.Http.HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    private static readonly string SessionId = Guid.NewGuid().ToString("N")[..12];
    private static string _deviceId = "";
    private static string _abGroup = "";
    private static bool _started;
    private static DateTime _playStartUtc = DateTime.UtcNow;
    private static int _lastFloor;
    private static int _consecutiveLossesOnFloor;

    public static string GetAbGroup()
    {
        if (!string.IsNullOrEmpty(_abGroup))
            return _abGroup;

        if (FileAccess.FileExists(AbGroupPath))
        {
            using var read = FileAccess.Open(AbGroupPath, FileAccess.ModeFlags.Read);
            string saved = read.GetAsText().Trim().ToUpperInvariant();
            if (saved is "A" or "B")
            {
                _abGroup = saved;
                return _abGroup;
            }
        }

        _abGroup = GD.Randf() < 0.5f ? "A" : "B";
        using var write = FileAccess.Open(AbGroupPath, FileAccess.ModeFlags.Write);
        write.StoreString(_abGroup);
        return _abGroup;
    }

    public static void TrackAppStart()
    {
        if (_started) return;
        _started = true;
        TrackEvent("app_start");
    }

    public static void TrackGameStart(string heroName, string sectName, int floor = 1)
    {
        _playStartUtc = DateTime.UtcNow;
        _lastFloor = floor;
        _consecutiveLossesOnFloor = 0;
        TrackEvent("game_start", heroName, sectName, floor);
    }

    public static void TrackFloorEnter(string heroName, string sectName, int floor)
    {
        if (floor != _lastFloor)
        {
            _lastFloor = floor;
            _consecutiveLossesOnFloor = 0;
        }
        TrackEvent("floor_enter", heroName, sectName, floor);
    }

    public static void TrackBreakthrough(string heroName, string sectName, int realmIndex, int floor)
    {
        int elapsed = Mathf.Max(0, (int)(DateTime.UtcNow - _playStartUtc).TotalSeconds);
        TrackEvent("breakthrough", heroName, sectName, floor, realmIndex, elapsed);
    }

    public static void TrackPlayerDeath(string heroName, string sectName, int floor)
    {
        if (floor != _lastFloor)
        {
            _lastFloor = floor;
            _consecutiveLossesOnFloor = 0;
        }
        _consecutiveLossesOnFloor++;
        int elapsed = Mathf.Max(0, (int)(DateTime.UtcNow - _playStartUtc).TotalSeconds);
        TrackEvent("player_death", heroName, sectName, floor, elapsedSeconds: elapsed, consecutiveLosses: _consecutiveLossesOnFloor);
    }

    public static void TrackEvent(
        string eventName,
        string heroName = "",
        string sectName = "",
        int floor = 0,
        int? realmIndex = null,
        int? elapsedSeconds = null,
        int? consecutiveLosses = null)
    {
        if (string.IsNullOrEmpty(_deviceId))
            _deviceId = GetOrCreateDeviceId();

        string abGroup = GetAbGroup();
        string platform = OS.GetName();
        AppendLocalLog(
            _deviceId, SessionId, abGroup, eventName, platform,
            heroName, sectName, floor, realmIndex, elapsedSeconds, consecutiveLosses);

        if (string.IsNullOrWhiteSpace(SupabaseUrl) || string.IsNullOrWhiteSpace(SupabaseAnonKey))
            return;

        string endpoint = $"{SupabaseUrl.TrimEnd('/')}/rest/v1/pilot_sessions";
        string payload = JsonSerializer.Serialize(new
        {
            device_id = _deviceId,
            session_id = SessionId,
            ab_group = abGroup,
            event_name = eventName,
            build_version = BuildVersion,
            platform,
            hero_name = string.IsNullOrWhiteSpace(heroName) ? null : heroName,
            sect_name = string.IsNullOrWhiteSpace(sectName) ? null : sectName,
            floor = floor > 0 ? floor : (int?)null,
            realm_index = realmIndex,
            elapsed_seconds = elapsedSeconds,
            consecutive_losses = consecutiveLosses
        });

        _ = Task.Run(() => SendAsync(endpoint, payload));
    }

    private static string GetOrCreateDeviceId()
    {
        if (FileAccess.FileExists(DeviceIdPath))
        {
            using var read = FileAccess.Open(DeviceIdPath, FileAccess.ModeFlags.Read);
            string existing = read.GetAsText().Trim();
            if (!string.IsNullOrEmpty(existing))
                return existing;
        }

        string created = Guid.NewGuid().ToString("N")[..16];
        using var write = FileAccess.Open(DeviceIdPath, FileAccess.ModeFlags.Write);
        write.StoreString(created);
        return created;
    }

    private static void AppendLocalLog(
        string deviceId,
        string sessionId,
        string abGroup,
        string eventName,
        string platform,
        string heroName,
        string sectName,
        int floor,
        int? realmIndex,
        int? elapsedSeconds,
        int? consecutiveLosses)
    {
        try
        {
            bool exists = FileAccess.FileExists(LocalLogPath);
            using var file = FileAccess.Open(
                LocalLogPath,
                exists ? FileAccess.ModeFlags.ReadWrite : FileAccess.ModeFlags.Write);
            if (file == null) return;

            if (!exists)
                file.StoreLine("timestamp_utc,device_id,session_id,ab_group,event_name,build_version,platform,hero_name,sect_name,floor,realm_index,elapsed_seconds,consecutive_losses");
            else
                file.SeekEnd();

            string ts = DateTime.UtcNow.ToString("O");
            string safeHero = heroName.Replace(",", " ");
            string safeSect = sectName.Replace(",", " ");
            file.StoreLine($"{ts},{deviceId},{sessionId},{abGroup},{eventName},{BuildVersion},{platform},{safeHero},{safeSect},{floor},{realmIndex?.ToString() ?? ""},{elapsedSeconds?.ToString() ?? ""},{consecutiveLosses?.ToString() ?? ""}");
        }
        catch
        {
            // Never block gameplay if local log fails.
        }
    }

    private static async Task SendAsync(string endpoint, string jsonBody)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("apikey", SupabaseAnonKey);
            req.Headers.Add("Authorization", $"Bearer {SupabaseAnonKey}");
            req.Headers.Add("Prefer", "return=minimal");
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            await Http.SendAsync(req).ConfigureAwait(false);
        }
        catch
        {
            // Silent fail when offline or endpoint unreachable.
        }
    }
}
