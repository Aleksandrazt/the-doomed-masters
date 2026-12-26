namespace DoomedMasters.Core.Story;

/// <summary>Бой, которого требует сцена: «battle противник [запас ресурса] [сколько рук отнято]».</summary>
public sealed record BattleRequest(string Enemy, int Resource, int LostHands)
{
    /// <summary>Разбирает указание сцены.</summary>
    public static BattleRequest Parse(string argument)
    {
        var parts = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new BattleRequest(parts[0], Number(1), Number(2));

        int Number(int index) => parts.Length > index ? int.Parse(parts[index]) : 0;
    }
}
