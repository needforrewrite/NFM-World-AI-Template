using NFMWorldLibrary;
using NFMWorldLibrary.Backend;
using NFMWorldLibrary.Backend.AI;
using NFMWorldLibrary.Backend.Gamemodes;
using NFMWorldLibrary.Gamemodes;
using NFMWorldLibrary.Plugins;

[assembly: Ai(Name = "My AI", Description = "Follows the stage's AI path.")]
[assembly: AiParameter("lookahead", Min = 200, Max = 4000, Increment = 50, Default = 1200, Description = "Distance at which the next path point is taken.")]
[assembly: AiParameter("brakeInTurns", Values = ["on", "off"], Description = "Brakes before sharp turns.")]

namespace MyPlugin;

/// <summary>One instance drives one car, so keep state in fields.</summary>
public sealed class MyAi(ClientSidePlayer player, string aiId, BaseClientGamemode gamemode)
    : PluginAi(player, aiId, gamemode)
{
    private int _node;
    private int _gate = -1;
    private fix64? _lookahead;

    public override void RunAi()
    {
        if (Car is not { Wasted: false } car)
            return;

        var control = car.Control;
        control.Up = control.Down = control.Left = control.Right = control.Handb = false;

        var nodes = CurrentStage.Nodes;

        if (nodes.Count == 0)
            return;

        _lookahead ??= (fix64)(Parameters.TryGetValue("lookahead", out var text) && int.TryParse(text, out var value)
            ? value
            : 1200);

        var target = nodes[_node % nodes.Count];
        var dx = target.Position.X - car.Position.X;
        var dz = target.Position.Z - car.Position.Z;

        // A checkpoint is left only once the race counts it; other points once we are close.
        var close = FixedMathSharp.FixedMath.Abs(dx) < _lookahead.Value && FixedMathSharp.FixedMath.Abs(dz) < _lookahead.Value;
        var passed = target.Kind == AiNodeKind.CheckPoint ? _gate >= 0 && car.CurrentCheckpoint != _gate : close;

        if (passed || target.Kind is not (AiNodeKind.Road or AiNodeKind.CheckPoint or AiNodeKind.Ramp
                or AiNodeKind.Halfpipe or AiNodeKind.Auto))
        {
            _node = (_node + 1) % nodes.Count;
            _gate = car.CurrentCheckpoint;

            return;
        }

        if (_gate < 0)
            _gate = car.CurrentCheckpoint;

        var wanted = -FixedMathSharp.FixedMath.Atan2(dx, dz) * ((fix64)180 / fix64.Pi);
        var heading = car.Rotation.Yaw.Degrees;

        if (control.Zyinv)
            heading += (fix64)180;

        var off = (heading - wanted) % (fix64)360;

        if (off > (fix64)180)
            off -= (fix64)360;
        else if (off < (fix64)(-180))
            off += (fix64)360;

        control.Right = off > (fix64)4;
        control.Left = off < (fix64)(-4);

        var sharp = FixedMathSharp.FixedMath.Abs(off) > (fix64)60
                    && car.CarPhysics.Speed > car.CarPhysics.Stat.Swits.X
                    && Parameters.GetValueOrDefault("brakeInTurns") != "off";
        control.Down = sharp;
        control.Up = !sharp;
    }
}
