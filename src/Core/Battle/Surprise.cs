namespace DoomedMasters.Core.Battle;

/// <summary>Одна из возможных начинок приёма, который и сам не знает, что в нём.</summary>
/// <param name="Name">Что оказалось внутри.</param>
/// <param name="Damage">С какой силой оно бьёт.</param>
public sealed record Surprise(string Name, int Damage);
