// Руты Достоевского и Гоголя. Все тексты — ЧЕРНОВИК.
//
// Как править:
//   Имя: слова         — реплика персонажа (имена перечислены в characters.json)
//   просто текст       — слова рассказчика
//   * [Вариант]        — ответ на выбор, под ним то, что случится
//   -> имя             — перейти к другой сцене
//   >>> команда        — указание игре, его лучше не трогать
// Сохраните файл и нажмите в игре F5: сцена начнётся заново уже с новым текстом.

VAR battle_result = ""
// Сколько раз Достоевский выбрал человека, а не довод. С этим запасом Вины он входит в бой с тенью.
VAR compassion = 0
// Согласился ли Раскольников на способ Свидригайлова
VAR numbed = false

// «Братья Карамазовы»: сколько раз Иван узнал свою настоящую вину
VAR truth = 0

// «Бесы»: сколько раз Ставрогин сказал правду, кого освободил и насколько на него давили
VAR honest = 0
VAR freed = 0
VAR pressure = 0
VAR told_shatov = false
VAR told_kirillov = false

// «Идиот»: сколько раз вспомнили, чего хочет сам человек, и сколько просидели молча
VAR her_word = 0
VAR silence = 0

// Гоголь. «Вий»: сколько раз Хома взглянул
VAR vi_looks = 0

// «Ночь перед Рождеством»: сколько услуг принял Вакула и сколько раз расслышали Оксану
VAR ch_services = 0
VAR ch_heard = 0

// «Мёртвые души»: сколько сделок не сорвали, кого спасли от продажи, о ком расспросили и кого вписали
VAR so_sold = 0
VAR so_saved_1 = false
VAR so_saved_2 = false
VAR so_saved_3 = false
VAR so_names = 0
VAR so_wrote = 0

// Петербургские рассказы: сколько раз говорили с самим Акакием, а не с шинелью
VAR ta_seen = 0

INCLUDE story/prologue.ink
INCLUDE story/part1.ink
INCLUDE story/part2.ink
INCLUDE story/part3.ink
INCLUDE story/brothers.ink
INCLUDE story/demons.ink
INCLUDE story/idiot.ink
INCLUDE story/far_door.ink
INCLUDE story/gogol.ink
INCLUDE story/viy.ink
INCLUDE story/christmas.ink
INCLUDE story/souls.ink
INCLUDE story/tales.ink
