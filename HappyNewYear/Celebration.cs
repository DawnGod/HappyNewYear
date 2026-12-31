using EntitySystem.Core;

using Game.Components;
using Game.Modding;
using Game.Network;
using Game.Network.Transport;
using Game.Protocol.Messaging;
using Game.Protocol.World;
using Game.Subsystems;
using Game.World;

namespace HappyNewYear;

/// <summary>Event state for one authority world. Only touched from that world's update thread.</summary>
internal sealed class Celebration(Schedule schedule, IModContext context) : IDisposable
{
    private const double PreviewSpeed = 6; // A 180 s show in 30 s.
    private const float ClientLoadSeconds = 5f;
    private const int GiftCount = 5;
    private const int LateVolley = 5;

    private readonly Fireworks _fireworks = new();
    private readonly Dictionary<Guid, float> _onlineSeconds = [];
    private readonly HashSet<Guid> _greeted = [];
    private readonly Dictionary<Guid, int> _volleys = [];

    private DateTimeOffset? _previous;
    private DateTimeOffset? _previewStart;
    private float _tick;
    private bool _nightSet;
    private bool _muted;

    public void Update(Project project, float dt)
    {
        var now = DateTimeOffset.UtcNow;
        var previous = _previous ?? now;
        _previous = now;

        double? showSeconds = null;
        if (_previewStart is { } start)
        {
            var elapsed = (now - start).TotalSeconds * PreviewSpeed;
            if (elapsed < Schedule.ShowSeconds) { showSeconds = elapsed; }
            else { EndPreview(); }
        }

        var stage = _muted ? Stage.Off : schedule.StageAt(now);
        if (showSeconds is null && stage == Stage.Show) { showSeconds = (now - schedule.Midnight).TotalSeconds; }

        if (!_muted && schedule.MarkCrossed(previous, now) is { } mark) { Announce(project, mark); }

        if (!_nightSet && stage is Stage.Countdown or Stage.Show)
        {
            SetNight(project);
            _nightSet = true;
        }

        if (stage == Stage.Off && showSeconds is null) { return; }

        var players = OnlinePlayers(project);
        if (showSeconds is { } seconds) { _fireworks.RunShow(project, players, seconds, dt); }

        _tick -= dt;
        if (_tick > 0f) { return; }

        const float interval = 0.5f;
        _tick = interval;

        var online = players.Select(p => p.CharacterData.CharacterId).ToHashSet();
        foreach (var id in _onlineSeconds.Keys.Where(id => !online.Contains(id)).ToArray())
        {
            _onlineSeconds.Remove(id);
            _volleys.Remove(id);
        }

        foreach (var player in players)
        {
            var id = player.CharacterData.CharacterId;
            var seen = _onlineSeconds.GetValueOrDefault(id) + interval;
            _onlineSeconds[id] = seen;
            if (seen < ClientLoadSeconds) { continue; } // Let the client finish loading.

            if ((showSeconds is not null || stage is Stage.Afterglow) && _greeted.Add(id))
            {
                Greet(player);
                if (showSeconds is null) { _volleys[id] = LateVolley; }
            }

            if (_volleys.TryGetValue(id, out var left) && left > 0)
            {
                _fireworks.Launch(project, player.ComponentBody.Position, _fireworks.RandomData());
                _volleys[id] = left - 1;
            }

            if (stage is Stage.Show or Stage.Afterglow or Stage.Festival) { TryGift(project, player, now); }
        }
    }

    public string Preview()
    {
        _greeted.Clear();
        _previewStart = DateTimeOffset.UtcNow;
        return "Preview started: a 30-second show for everyone online. Gifts are not affected.";
    }

    public string Stop()
    {
        _muted = true;
        EndPreview();
        return "Celebration stopped. Use 'newyear start' to resume.";
    }

    public string Start()
    {
        _muted = false;
        _previous = null;
        return "Celebration enabled.";
    }

    public string Status(Project project)
    {
        var now = DateTimeOffset.UtcNow;
        return $"stage={schedule.StageAt(now)}, muted={_muted}, zone={schedule.Zone.Id}, " +
               $"midnight={schedule.Midnight:yyyy-MM-dd HH:mm zzz}, " +
               $"remaining={(schedule.Midnight > now ? schedule.Midnight - now : TimeSpan.Zero):d\\.hh\\:mm\\:ss}, players={OnlinePlayers(project).Count}";
    }

    public void Dispose()
    {
        _onlineSeconds.Clear();
        _greeted.Clear();
        _volleys.Clear();
    }

    private void EndPreview()
    {
        if (_previewStart is null) { return; }

        _previewStart = null;
        _greeted.Clear(); // The real midnight greets everyone again.
    }

    private static List<ComponentCharacter> OnlinePlayers(Project project) =>
        project.FindSubsystem<SubsystemCharacters>(true)!.ComponentCharacters
            .Where(c => c.CharacterData.ControllerConnection is not null &&
                        c.CharacterData.CharacterId != Guid.Empty &&
                        c.ComponentHealth.Health > 0f)
            .ToList();

    private static void Announce(Project project, int secondsLeft)
    {
        var text = secondsLeft switch
        {
            >= 600 => $"距离新年还有 {secondsLeft / 60} 分钟，到出生点集合看烟花！ {secondsLeft / 60} minutes to the New Year!",
            60 => "距离新年还有 1 分钟！ One minute to go!",
            30 => "30 秒！ 30 seconds!",
            _ => secondsLeft.ToString(),
        };
        var presentation = secondsLeft > 10
            ? GameMessagePresentation.Toast | GameMessagePresentation.History
            : GameMessagePresentation.Toast;
        NetworkSender.SendGlobal(
            project,
            new MessagePackage(GameMessage.System(text, presentation: presentation))
        );
    }

    // The large "Happy New Year!" banner is built into every client.
    private static void Greet(ComponentCharacter player)
    {
        if (player.CharacterData.ControllerConnection is not { } connection) { return; }

        NetworkSender.SendTo(
            connection,
            new NewYearCelebrationAnnouncementPackage { CharacterId = player.CharacterData.CharacterId }
        );
        Tell(player, "新年快乐！ Happy New Year!");
    }

    private void TryGift(Project project, ComponentCharacter player, DateTimeOffset now)
    {
        var mode = project.FindSubsystem<SubsystemGameInfo>(true)!.WorldSettings.GameMode;
        if (mode == GameMode.Creative || player.CharacterData.OwnerAddress is not { } owner) { return; }

        var today = schedule.LocalDate(now);
        var gifts = context.GetWorldData(project, "gifts");
        if (gifts.GetValue(owner.Value, string.Empty) == today) { return; }

        var inventory = player.Entity.FindComponent<ComponentMiner>()?.Inventory;
        if (inventory is null) { return; }

        var left = ComponentInventoryBase.AcquireItems(inventory, _fireworks.ItemValue(), GiftCount);
        if (left == GiftCount) { return; } // Inventory full: try again later.

        gifts.SetValue(owner.Value, today);
        Tell(player, "新年礼物：烟花已放入背包。 New Year gift: fireworks added to your inventory.");
    }

    private static void Tell(ComponentCharacter player, string text)
    {
        if (player.CharacterData.ControllerConnection is not { } connection) { return; }

        NetworkSender.SendTo(
            connection,
            new MessagePackage(
                GameMessage.System(
                    text,
                    presentation: GameMessagePresentation.Toast | GameMessagePresentation.History
                )
            )
        );
    }

    private static void SetNight(Project project)
    {
        var time = project.FindSubsystem<SubsystemTimeOfDay>(true)!;
        time.TimeOfDayOffset += time.NightOffset - time.CalculateTimeOfDay();
        NetworkSender.Send(
            project,
            new SubsystemTimePackage(time.SubsystemGameInfo.TotalElapsedGameTime, time.TimeOfDayOffset),
            PackageAudience.Global
        );
    }
}
