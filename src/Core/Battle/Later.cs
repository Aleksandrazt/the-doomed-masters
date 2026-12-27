namespace DoomedMasters.Core.Battle;

/// <summary>Действие приёма, которое ещё в пути: нос гуляет, тройка разгоняется.</summary>
/// <param name="SkillId">Приём, который его начал.</param>
/// <param name="Turns">Через сколько ходов хозяина оно случится.</param>
/// <param name="Damage">Урон противнику.</param>
/// <param name="Heal">Лечение хозяина.</param>
/// <param name="Backfires">Попадёт в хозяина, если противник закрылся.</param>
/// <param name="Theme">Тема удара.</param>
public sealed record Later(
    string SkillId, int Turns, int Damage, int Heal, bool Backfires, Theme Theme);
