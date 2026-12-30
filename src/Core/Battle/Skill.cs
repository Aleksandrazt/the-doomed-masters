namespace DoomedMasters.Core.Battle;

/// <summary>Приём из книги. Новый приём собирается из этих свойств без правки кода боя.</summary>
public sealed record Skill
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Book { get; init; }

    /// <summary>Два-три слова для кнопки.</summary>
    public required string Short { get; init; }

    public required string Description { get; init; }
    public required Theme Theme { get; init; }
    public required int Cost { get; init; }

    /// <summary>С кем этот приём ведёт личный спор, кто бы его ни применил.</summary>
    public IReadOnlyList<string> DisputesWith { get; init; } = [];

    /// <summary>Урон одного удара; 0 — приём не бьёт.</summary>
    public int Damage { get; init; }

    /// <summary>Темы ударов по порядку, если они разные; пусто — у всех <see cref="Theme"/>.</summary>
    public IReadOnlyList<Theme> HitThemes { get; init; } = [];

    /// <summary>Сколько ударов наносит приём.</summary>
    public int Hits { get; init; } = 1;

    /// <summary>Реплика при применении.</summary>
    public string Quote { get; init; } = "";

    /// <summary>Сколько процентов следующего удара противника получит он сам.</summary>
    public int ReflectPercent { get; init; }

    /// <summary>Восстанавливает волю на величину нанесённого урона.</summary>
    public bool HealsByDamage { get; init; }

    /// <summary>Сколько воли приём отнимает у своего хозяина до конца боя.</summary>
    public int WillToll { get; init; }

    /// <summary>Ульта: не больше одного раза за бой.</summary>
    public bool OncePerBattle { get; init; }

    /// <summary>Что станет с противником в его ближайший ход.</summary>
    public Daze Daze { get; init; }

    /// <summary>Передаёт противнику все эффекты хозяина, и хорошие, и плохие.</summary>
    public bool PassesEffects { get; init; }

    /// <summary>Хозяин теряет свой следующий ход.</summary>
    public bool LosesNextTurn { get; init; }

    public int SwarmTurns { get; init; }
    public int SwarmDamage { get; init; }
    public int Heal { get; init; }

    /// <summary>Сколько воли приём возвращает противнику.</summary>
    public int HealFoe { get; init; }

    /// <summary>Восстанавливает всю волю.</summary>
    public bool HealsFully { get; init; }

    public int RegenTurns { get; init; }
    public int RegenAmount { get; init; }
    public int ReviveWill { get; init; }
    public bool HealingWounds { get; init; }
    public int GuardOnlyTurns { get; init; }

    /// <summary>Сколько следующих ударов противника пройдёт мимо.</summary>
    public int DodgeHits { get; init; }

    /// <summary>Сколько ходов хозяин стоит в круге: урон вдвое меньше, чужие эффекты не берут.</summary>
    public int CircleTurns { get; init; }

    /// <summary>Снимает с хозяина всё дурное.</summary>
    public bool Cleanses { get; init; }

    /// <summary>Сколько ходов удары противника будут вдвое слабее.</summary>
    public int WeakTurns { get; init; }

    /// <summary>Сколько ходов вдвое слабее будут и удары самого хозяина, считая текущий.</summary>
    public int OwnWeakTurns { get; init; }

    /// <summary>Сколько ресурса приём отбирает у противника.</summary>
    public int Steals { get; init; }

    /// <summary>Противник теряет весь ресурс, хозяину он не достаётся.</summary>
    public bool EmptiesFoe { get; init; }

    /// <summary>Тратит весь запас, а не только цену, и столько урона даёт каждая единица.</summary>
    public int DamagePerResource { get; init; }

    /// <summary>Хозяин до конца боя не может лечиться.</summary>
    public bool NoHealing { get; init; }

    /// <summary>Сколько воли после этого стоит хозяину каждый приём.</summary>
    public int SkillToll { get; init; }

    /// <summary>Удар с таким уроном обрывает лечение от этого приёма; 0 — не обрывает.</summary>
    public int RegenBreaksAt { get; init; }

    /// <summary>Во сколько процентов силы повторяется последний приём противника; 0 — никак.</summary>
    public int CopyPercent { get; init; }

    /// <summary>Сколько ходов за хозяина дерутся вещи и с каким уроном.</summary>
    public int PuppetTurns { get; init; }

    public int PuppetDamage { get; init; }

    /// <summary>То, что случится через несколько ходов; 0 ходов — ничего.</summary>
    public int LaterTurns { get; init; }

    public int LaterDamage { get; init; }
    public int LaterHeal { get; init; }

    /// <summary>Отложенный удар прибавит волю, которую хозяин за это время потерял, но не больше предела.</summary>
    public int LaterReturnsLimit { get; init; }

    /// <summary>Отложенный удар попадёт в хозяина, если противник закрылся.</summary>
    public bool LaterBackfires { get; init; }

    /// <summary>На сколько процентов слабее удары по хозяину и сколько ходов это длится.</summary>
    public int ArmorPercent { get; init; }

    public int ArmorTurns { get; init; }

    /// <summary>Сколько ходов удары возвращаются нападавшему и с какой силой, в процентах.</summary>
    public int MirrorTurns { get; init; }

    public int MirrorPercent { get; init; }

    /// <summary>Сколько ходов урон копится, чтобы потом прийти весь сразу.</summary>
    public int DeferTurns { get; init; }

    /// <summary>Сколько ходов никто никого не бьёт.</summary>
    public int TruceTurns { get; init; }

    /// <summary>Сколько ещё действий хозяин сделает до ответа противника.</summary>
    public int MoreActions { get; init; }

    /// <summary>Сколько ресурса приём даёт хозяину.</summary>
    public int Gives { get; init; }

    /// <summary>Какую долю воли, потерянной за прошлый ход, приём возвращает, в процентах.</summary>
    public int RecallPercent { get; init; }

    /// <summary>На сколько ходов назад отматывается бой.</summary>
    public int RewindTurns { get; init; }

    /// <summary>Снимает с хозяина один вредный эффект.</summary>
    public bool CleansesOne { get; init; }

    /// <summary>Стирает все эффекты у обоих бойцов.</summary>
    public bool ErasesEffects { get; init; }

    /// <summary>Сколько ресурса будет у бойца, которого приём вернул к жизни.</summary>
    public int ReviveResource { get; init; }

    /// <summary>Приём произносит то, что игрок утаил: каждую тайну один раз.</summary>
    public bool TellsSecret { get; init; }

    /// <summary>Сколько ходов хозяина ничто не ранит.</summary>
    public int UntouchedTurns { get; init; }

    /// <summary>Сколько своих следующих ходов хозяин не может лечиться.</summary>
    public int NoHealingTurns { get; init; }

    /// <summary>Сколько ходов не может лечиться противник.</summary>
    public int FoeNoHealingTurns { get; init; }

    /// <summary>Пока хозяин готовит этот приём, «Заговорить» он не слышит.</summary>
    public bool DrownsTalk { get; init; }

    /// <summary>Снимает с противника защиту до удара.</summary>
    public bool BreaksGuard { get; init; }

    /// <summary>Сколько следующих атак хозяина станут сильнее и на сколько процентов.</summary>
    public int BoostHits { get; init; }

    public int BoostPercent { get; init; }

    /// <summary>Сколько ходов после усиленных атак хозяин бьёт вдвое слабее.</summary>
    public int BoostTires { get; init; }

    /// <summary>
    /// На сколько процентов сильнее хозяин бьёт до конца боя, если откажется от приёмов других книг.
    /// </summary>
    public int SoloPercent { get; init; }

    /// <summary>Сколько воли хозяин отдаёт за удар; последнюю единицу он оставляет себе.</summary>
    public int SpendsWill { get; init; }

    /// <summary>Какая доля отданной воли прибавляется к урону, в процентах.</summary>
    public int SpentAsDamage { get; init; }

    /// <summary>Сколько ходов подряд пропускает противник.</summary>
    public int SilentTurns { get; init; }

    /// <summary>Не больше одного раза за ход.</summary>
    public bool OncePerTurn { get; init; }

    /// <summary>
    /// Сколько ресурса возвращает каждый удар, попавший в цель. У кого есть запас, у того он и берётся.
    /// </summary>
    public int GainsPerHit { get; init; }

    /// <summary>Сколько ходов рядом с хозяином бьётся второй и с каким уроном.</summary>
    public int AllyTurns { get; init; }

    public int AllyDamage { get; init; }

    /// <summary>С каждым применением за бой <see cref="WillToll"/> растёт на столько же.</summary>
    public bool TollGrows { get; init; }

    /// <summary>Клонит противника в сон: третий раз подряд отнимает у него ход.</summary>
    public bool Lulls { get; init; }

    /// <summary>Сколько ходов каждая атака противника ранит его самого и насколько.</summary>
    public int RecoilTurns { get; init; }

    public int RecoilDamage { get; init; }

    /// <summary>Сколько ходов противник теряет волю, если не нападает, и сколько.</summary>
    public int IdleTurns { get; init; }

    public int IdleDamage { get; init; }

    /// <summary>Сколько ходов воля хозяина не падает ниже единицы.</summary>
    public int UndyingTurns { get; init; }

    /// <summary>Сколько ходов противник обходится без приёмов.</summary>
    public int FoeNoSkillTurns { get; init; }

    /// <summary>Хозяин до конца боя обходится без приёмов.</summary>
    public bool NoSkills { get; init; }

    /// <summary>Сколько воли за ход забирает у хозяина тот, кто бьётся рядом.</summary>
    public int AllyToll { get; init; }

    /// <summary>Сколько ходов часть урона по хозяину достаётся противнику и какая, в процентах.</summary>
    public int ShareTurns { get; init; }

    public int SharePercent { get; init; }

    /// <summary>Какая доля всей воли, потерянной за бой, прибавляется к урону, в процентах.</summary>
    public int LostAsDamage { get; init; }

    /// <summary>Больше этого числа потерянная воля к урону не прибавит.</summary>
    public int LostLimit { get; init; }

    /// <summary>Противник сделает не то, что готовил, а случайное другое.</summary>
    public bool Scatters { get; init; }

    /// <summary>Хозяин закрывается вместе с приёмом.</summary>
    public bool Guards { get; init; }

    /// <summary>Сколько следующих защит подряд лечат хозяина и насколько. Другое действие это обрывает.</summary>
    public int VigilTurns { get; init; }

    public int VigilHeal { get; init; }

    /// <summary>Сколько ходов приёмы хозяина ничего не стоят, считая этот.</summary>
    public int FreeSkillTurns { get; init; }

    /// <summary>Сколько ходов хозяин может только бить, считая этот.</summary>
    public int StrikeOnlyTurns { get; init; }

    /// <summary>Отложенное лечение не придёт, если хозяин вылечится раньше.</summary>
    public bool LaterBreaksOnHeal { get; init; }

    /// <summary>На сколько процентов слабее противник бьёт с каждым ходом и до какого предела.</summary>
    public int FadeStep { get; init; }

    public int FadeLimit { get; init; }

    /// <summary>До конца боя дурные эффекты противника на хозяина не ложатся.</summary>
    public bool Steadfast { get; init; }

    /// <summary>До какой доли полной воли она падает у обоих, в процентах; 0 — не падает.</summary>
    public int DropsWillTo { get; init; }

    /// <summary>Насколько приём снижает предел воли противника, если тот не закрылся.</summary>
    public int CutsMaxWill { get; init; }

    /// <summary>Отложенный удар забирает всё, что хозяин успел вылечить противнику.</summary>
    public bool LaterTakesBack { get; init; }

    /// <summary>Сколько воли за ход отнимает рана, пока противник не закроется.</summary>
    public int WoundDamage { get; init; }

    /// <summary>Какая доля всего, что отняла рана, бьёт ещё раз, в процентах, и до какого предела.</summary>
    public int WoundAsDamage { get; init; }

    public int WoundLimit { get; init; }

    /// <summary>Сколько урона добавляет каждый разный приём, сыгранный за бой, и до какого предела.</summary>
    public int PlayedDamage { get; init; }

    public int PlayedLimit { get; init; }

    /// <summary>Все приёмы, сыгранные раньше, до конца боя пропадают.</summary>
    public bool ForgetsPlayed { get; init; }

    /// <summary>Возвращает последнюю потраченную ульту другой книги.</summary>
    public bool ReturnsUltimate { get; init; }

    /// <summary>Как часто следующий удар хозяина уйдёт мимо, в процентах.</summary>
    public int UnsteadyPercent { get; init; }

    /// <summary>Попадает всегда, даже в того, кто уклоняется.</summary>
    public bool NeverMisses { get; init; }

    /// <summary>Сколько воли хозяин до конца боя теряет каждый ход.</summary>
    public int DrainDamage { get; init; }

    /// <summary>Противник до «Последнего слова» повторяет атаку, которую готовил.</summary>
    public bool RepeatsIntent { get; init; }

    /// <summary>На сколько ходов вперёд прыгает время: приближается всё, что в пути, и всё, что пройдёт.</summary>
    public int SkipTurns { get; init; }

    /// <summary>Приёмы, которые сами случатся в следующие ходы хозяина, по одному за ход.</summary>
    public IReadOnlyList<string> Brings { get; init; } = [];

    /// <summary>Сколько приёмов до конца боя теряет противник, начиная с самых дорогих.</summary>
    public int TakesSkills { get; init; }

    /// <summary>Хозяин до конца боя отдаёт одну свою книгу.</summary>
    public bool LosesBook { get; init; }

    /// <summary>Сколько ходов противник не может применить ничего дороже 1.</summary>
    public int LockTurns { get; init; }

    /// <summary>Сколько ходов хозяина не замечают; собственный удар его выдаёт.</summary>
    public int UnnoticedTurns { get; init; }

    /// <summary>Прячет весь запас туда, где он растёт на 1 за ход до этого числа. Второй раз приём его забирает.</summary>
    public int ChestLimit { get; init; }

    /// <summary>Сколько урона наносит каждая единица, которую забрали из сундука.</summary>
    public int ChestDamage { get; init; }

    /// <summary>Сколько ходов противник теряет волю за каждую потраченную единицу запаса и сколько.</summary>
    public int PoisonTurns { get; init; }

    public int PoisonDamage { get; init; }

    /// <summary>На сколько процентов сильнее бьёт тот, у кого воли не осталось; до конца боя.</summary>
    public int DespairPercent { get; init; }

    /// <summary>Следующая атака противника не наносит урона.</summary>
    public bool Blunts { get; init; }

    /// <summary>Варианты приёма: платят за него, а случается один из них.</summary>
    public IReadOnlyList<string> Choices { get; init; } = [];

    /// <summary>Урон равен всей воле, которую противник вылечил за бой, но не больше этого числа.</summary>
    public int HealedLimit { get; init; }

    /// <summary>На сколько процентов сильнее будет первый удар по хозяину, который его достанет.</summary>
    public int BrittlePercent { get; init; }

    /// <summary>Через сколько ходов сам сработает другой приём, который выбрал хозяин.</summary>
    public int SendTurns { get; init; }

    /// <summary>У каждого удара своя тема, и меняются они каждый ход.</summary>
    public bool Dreams { get; init; }

    /// <summary>На сколько процентов сильнее каждый повтор одного действия подряд и до какого предела.</summary>
    public int RepeatPercent { get; init; }

    public int RepeatLimit { get; init; }

    /// <summary>Хозяин до конца боя отдаёт один свой приём.</summary>
    public bool GivesSkill { get; init; }

    /// <summary>Сколько следующих ходов приёмы хозяина, кроме ульт, ничего не стоят.</summary>
    public int FreePhaseTurns { get; init; }

    /// <summary>Сколько ходов после применения приём отдыхает.</summary>
    public int RestTurns { get; init; }

    /// <summary>Отложенное лечение станет вдвое слабее, если хозяин нападёт раньше.</summary>
    public bool LaterSpoils { get; init; }

    /// <summary>На сколько до конца боя дешевле приёмы хозяина; дешевле 1 не станут.</summary>
    public int Discount { get; init; }

    /// <summary>Сколько воли хозяин лечит каждый ход до конца боя.</summary>
    public int SpringHeal { get; init; }

    /// <summary>На сколько процентов слабее он бьёт до конца боя.</summary>
    public int SoftPercent { get; init; }

    /// <summary>Подарок игроку: воля и запас. За каждый принятый противник потом бьёт сильнее на долг.</summary>
    public int GiftWill { get; init; }

    public int GiftResource { get; init; }

    public int GiftDebt { get; init; }

    /// <summary>Удар с неба: кто закрылся или невидим, в того не попасть, и летун упадёт.</summary>
    public bool Dives { get; init; }

    /// <summary>Возвращает всю волю, потерянную за столько последних ходов.</summary>
    public int RecallTurns { get; init; }

    /// <summary>Сколько ходов хозяин бьёт сильнее и на сколько процентов. Потом у него остаётся одна воля.</summary>
    public int BurnTurns { get; init; }

    public int BurnPercent { get; init; }

    /// <summary>Как часто вместо удара выходит щелчок, в процентах, и сколько запаса он возвращает.</summary>
    public int MisfirePercent { get; init; }

    public int MisfireGives { get; init; }

    /// <summary>Сколько следующих ходов противника видно заранее. Пока они видны, осечек не бывает.</summary>
    public int ForesightTurns { get; init; }

    /// <summary>Сколько лишних действий хозяин делает каждый ход до конца боя.</summary>
    public int ActionsEachTurn { get; init; }

    /// <summary>Приёмы, от которых хозяин отказывается до конца боя.</summary>
    public IReadOnlyList<string> Forgets { get; init; } = [];

    /// <summary>Хозяин теряет всю свою убеждённость.</summary>
    public bool DropsConviction { get; init; }

    /// <summary>Переносит на противника всё дурное и лечит хозяина за каждый перенесённый эффект.</summary>
    public bool PassesHarm { get; init; }

    public int HealPerHarm { get; init; }

    /// <summary>До конца боя каждый ход бьёт молния. Как часто она выбирает хозяина, в процентах.</summary>
    public int LightningDamage { get; init; }

    public int LightningSelfPercent { get; init; }

    /// <summary>Сколько первого урона приём забирает на себя целиком.</summary>
    public int Absorbs { get; init; }

    /// <summary>Противник откладывает задуманное: удар придёт через ход, вместе со следующим, но вдвое слабее.</summary>
    public bool Postpones { get; init; }

    /// <summary>Сколько воли за ход лечит противник, пока молчит или спит.</summary>
    public int SleepHeal { get; init; }

    /// <summary>В какую стойку хозяин встаёт.</summary>
    public Stance? Stance { get; init; }

    /// <summary>Сколько ходов второй такой же повторяет удары хозяина и с какой силой, в процентах. Запас при этом не растёт.</summary>
    public int DoubleTurns { get; init; }

    public int DoublePercent { get; init; }

    /// <summary>Сколько урона добавляет каждый прошедший ход боя и до какого предела.</summary>
    public int TurnDamage { get; init; }

    public int TurnLimit { get; init; }

    /// <summary>Сколько приём лечит того, у кого воли меньше этой доли, в процентах.</summary>
    public int NeedyHeal { get; init; }

    public int NeedyBelow { get; init; }

    /// <summary>Воля обоих делится поровну, но сдвинется не больше чем на столько; 0 — не делится.</summary>
    public int SharesWill { get; init; }

    /// <summary>Через сколько ходов часть вылеченного вернётся ударом и какая, в процентах.</summary>
    public int DebtTurns { get; init; }

    public int DebtPercent { get; init; }

    /// <summary>На сколько процентов сильнее последний удар по тому, кто закрылся.</summary>
    public int GuardedLastHit { get; init; }

    /// <summary>До конца боя каждый третий ход просыпает противник, а в другой черёд хозяин.</summary>
    public bool Cradles { get; init; }

    /// <summary>Сколько слоёв халата приём снимает и сколько ходов новых не прибавится.</summary>
    public int StripsLayers { get; init; }

    public int LayersRest { get; init; }

    /// <summary>Называет болезнью то, что готовит противник: на сколько процентов это слабее и сколько воли ему стоит.</summary>
    public int DiagnosisPercent { get; init; }

    public int DiagnosisToll { get; init; }

    /// <summary>Какую долю недостающей воли приём возвращает, в процентах.</summary>
    public int MissingHealPercent { get; init; }

    /// <summary>Сколько ходов печь может гореть и сколько лечит за ход, съедая единицу запаса.</summary>
    public int StoveTurns { get; init; }

    public int StoveHeal { get; init; }

    /// <summary>Сколько ходов никого нельзя ни ранить, ни вылечить.</summary>
    public int StillTurns { get; init; }

    /// <summary>Что может оказаться внутри приёма. Тогда <see cref="Damage"/> — самое слабое из возможного.</summary>
    public IReadOnlyList<Surprise> Surprises { get; init; } = [];

    /// <summary>
    /// Удар, который ждёт: сначала его зажигают, потом бьют, когда захотят. Каждый ход он сильнее, но не дольше предела.
    /// </summary>
    public int ChargeBase { get; init; }

    public int ChargeStep { get; init; }

    public int ChargeLimit { get; init; }

    /// <summary>Повторяет самый сильный удар хозяина за бой, но не сильнее этого; слабее <see cref="Damage"/> не бывает.</summary>
    public int BestLimit { get; init; }

    /// <summary>Сколько ходов любой удар по хозяину отнимает ровно <see cref="PaperDamage"/>.</summary>
    public int PaperTurns { get; init; }

    public int PaperDamage { get; init; }

    /// <summary>Противник, у которого осталось не больше такой доли воли, отпущен, и бой выигран.</summary>
    public int FreesBelow { get; init; }

    /// <summary>Возвращает противнику всё, что хозяин потерял за столько ходов, но не больше предела.</summary>
    public int ReturnsTurns { get; init; }

    public int ReturnsLimit { get; init; }

    /// <summary>Кто говорит реплику приёма, если не сам хозяин.</summary>
    public string? Speaker { get; init; }

    /// <summary>Нужно ли что-то выбрать, чтобы применить приём.</summary>
    public bool NeedsPick => Choices.Count > 0 || SendTurns > 0 || GivesSkill;

    /// <summary>Бьёт ли приём сразу, а не через несколько ходов.</summary>
    public bool HitsNow => Damage > 0 || DamagePerResource > 0 || CopyPercent > 0 || LostAsDamage > 0
        || ReturnsTurns > 0;

    /// <summary>Нападает ли приём: такой нельзя применить, когда нападать запрещено.</summary>
    public bool IsAttack => HitsNow || LaterDamage > 0;

    /// <summary>Лечит ли приём хозяина.</summary>
    public bool IsHealing => Heal > 0 || HealsFully || RegenTurns > 0 || LaterHeal > 0
        || RecallPercent > 0 || RecallTurns > 0 || MissingHealPercent > 0 || StoveTurns > 0;
}
