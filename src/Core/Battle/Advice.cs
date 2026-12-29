namespace DoomedMasters.Core.Battle;

/// <summary>Что противник советует сделать в этот ход.</summary>
/// <param name="Kind">Ударить, закрыться или применить приём.</param>
/// <param name="Theme">Приём какой темы, если речь о приёме.</param>
public sealed record Advice(ActionKind Kind, Theme Theme = Theme.None);
