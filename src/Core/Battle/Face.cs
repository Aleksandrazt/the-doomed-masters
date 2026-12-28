namespace DoomedMasters.Core.Battle;

/// <summary>Один из многих, кто выходит от лица общего противника.</summary>
/// <param name="Id">Картинка.</param>
/// <param name="Name">Имя на экране.</param>
/// <param name="Weakness">Его собственная слабость.</param>
/// <param name="Does">Что он делает, по порядку: «strike», «guard», «wait» или приём.</param>
public sealed record Face(string Id, string Name, Theme Weakness, IReadOnlyList<string> Does);
