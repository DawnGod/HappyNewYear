using EntitySystem.Core;

using Game.Commands;
using Game.Commands.Text;
using Game.Modding;
using Game.Protocol;
using Game.Protocol.Localization;
using Game.World;

namespace HappyNewYear;

internal sealed record PreviewCommand : IGameCommand;

internal sealed record StopCommand : IGameCommand;

internal sealed record StartCommand : IGameCommand;

internal sealed record StatusCommand : IGameCommand;

/// <summary>Server console commands: newyear preview | stop | start | status.</summary>
internal static class NewYearCommands
{
    public static void Register(IModContext context, ModWorldState<Celebration> worlds)
    {
        var routes = new List<CommandRoute>
        {
            Add<PreviewCommand>(context, worlds, "preview", (c, _) => c.Preview()),
            Add<StopCommand>(context, worlds, "stop", (c, _) => c.Stop()),
            Add<StartCommand>(context, worlds, "start", (c, _) => c.Start()),
            Add<StatusCommand>(context, worlds, "status", (c, project) => c.Status(project)),
        };
        context.Commands.Adapters.Register(
            new ResourceId(context.Manifest.ModId, "text/newyear"),
            new TextCommand("newyear", LocalizedText.Literal("Control the New Year celebration"), routes)
        );
    }

    private static CommandRoute Add<TCommand>(
        IModContext context,
        ModWorldState<Celebration> worlds,
        string verb,
        Func<Celebration, Project, string> action
    )
        where TCommand : IGameCommand, new()
    {
        context.Commands.Register(
            new ResourceId(context.Manifest.ModId, verb),
            new CommandDefinition<TCommand>(
                (commandContext, _) => commandContext.Project is { } project
                    ? CommandResult.Ok(action(worlds.Get(WorldRuntimeContext.For(project)), project))
                    : CommandResult.Fail("newyear.no_world", "No world is loaded."),
                CommandDomain.Server,
                LocalizedText.Literal(verb),
                allowedPrincipals: CommandPrincipalKinds.LocalOperator
            )
        );
        return new CommandRoute(
            [new CommandLiteral(verb)],
            typeof(TCommand),
            _ => new TCommand(),
            LocalizedText.Literal(verb)
        );
    }
}
