namespace DoomedMasters.Core.Battle;

/// <summary>Названная болезнь: это действие противника до конца боя слабее и ранит его самого.</summary>
/// <param name="Habit">Какое действие названо: «strike», «guard» или приём.</param>
/// <param name="Percent">На сколько процентов оно слабее.</param>
/// <param name="Toll">Сколько воли противник теряет каждый раз, когда его делает.</param>
public sealed record Diagnosis(string Habit, int Percent, int Toll);
