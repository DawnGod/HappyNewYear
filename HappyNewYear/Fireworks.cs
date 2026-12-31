using Engine.Core.Mathematics;

using EntitySystem.Core;

using Game.Blocks;
using Game.Components;
using Game.Subsystems;
using Game.Terrains;

using Random = Engine.Core.Mathematics.Random;

namespace HappyNewYear;

/// <summary>Launches vanilla fireworks around players. Clients need no extra content.</summary>
internal sealed class Fireworks
{
    private const int BlockIndex = 215; // Built-in fireworks block.
    private const float GroupRadius = 64f;
    private const float MaxRate = 15f; // Server-wide rockets per second.

    private readonly Random _random = new();
    private float _budget;
    private int _next;

    public void RunShow(Project project, IReadOnlyList<ComponentCharacter> players, double seconds, float dt)
    {
        var centers = new List<Vector3>();
        foreach (var player in players)
        {
            var position = player.ComponentBody.Position;
            if (!centers.Any(c => Vector3.DistanceSquared(c, position) < GroupRadius * GroupRadius))
            {
                centers.Add(position);
            }
        }

        if (centers.Count == 0)
        {
            _budget = 0f;
            return;
        }

        // Act 1: one color at a time. Act 2: mixed. Act 3: finale.
        var rate = seconds < 60 ? 2f : seconds < 150 ? 4f : 10f;
        var total = Math.Min(rate * centers.Count, MaxRate);
        _budget = Math.Min(_budget + total * dt, total);
        while (_budget >= 1f)
        {
            _budget -= 1f;
            Launch(project, centers[_next++ % centers.Count], Data(seconds));
        }
    }

    public void Launch(Project project, Vector3 center, int data)
    {
        var terrain = project.FindSubsystem<SubsystemTerrain>(true)!.Terrain;
        var offset = _random.Vector2(12f, 30f);
        var x = Terrain.ToCell(center.X + offset.X);
        var z = Terrain.ToCell(center.Z + offset.Y);
        var top = terrain.GetTopHeight(x, z);
        if (top <= 0) { return; } // Chunk not loaded.

        project.FindSubsystem<SubsystemProjectiles>(true)!.FireProjectile(
            Terrain.MakeBlockValue(BlockIndex, data),
            new Vector3(x + 0.5f, top + 1.5f, z + 0.5f),
            new Vector3(_random.Float(-3f, 3f), 45f, _random.Float(-3f, 3f)),
            Vector3.Zero,
            null
        );
    }

    public int RandomData() => Data(100);

    private int Data(double seconds)
    {
        var opening = seconds < 60;
        var finale = seconds >= 150;
        var shape = opening ? _random.Int(0, 1) : _random.Int(0, 7);
        var color = opening ? (int)(seconds / 8) % 8 : _random.Int(0, 7);

        var data = FireworksBlock.SetShape(0, (FireworksBlock.Shape)shape);
        data = FireworksBlock.SetColor(data, color);
        data = FireworksBlock.SetAltitude(data, finale ? 1 : _random.Int(0, 1));
        return FireworksBlock.SetFlickering(data, finale && _random.Float(0f, 1f) < 0.5f);
    }

    public int ItemValue() => Terrain.MakeBlockValue(BlockIndex, RandomData());
}
