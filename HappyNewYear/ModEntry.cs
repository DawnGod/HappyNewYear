using Game.Modding;
using Game.Protocol;
using Game.World;

namespace HappyNewYear;

public sealed class ModEntry : IMod
{
    public void Configure(IModContext context)
    {
        var schedule = Schedule.FromEnvironment();
        var worlds = context.Worlds.Register(
            new ResourceId(context.Manifest.ModId, "celebration"),
            _ => new Celebration(schedule, context)
        );
        context.Gameplay.OnWorldUpdating(update =>
            {
                var runtime = WorldRuntimeContext.For(update.Project);
                if (runtime.IsAuthority) { worlds.Get(runtime).Update(update.Project, update.DeltaTime); }
            }
        );
        NewYearCommands.Register(context, worlds);
    }

    public void Start(IModContext context)
    {
    }

    public void Stop()
    {
    }
}
