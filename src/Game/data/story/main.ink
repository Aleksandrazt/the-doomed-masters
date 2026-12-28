// Руты Достоевского, Гоголя, Толстого, Горького, Андреева и Чехова. Все тексты — ЧЕРНОВИК.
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

// Толстой. Что оставили в зале во вступлении
VAR to_mirror = false
VAR to_drawing = false
VAR to_chair = false

// «Анна Каренина»: сколько воспоминаний утаили от детей и сколько рассказали
VAR an_hidden = 0
VAR an_told = 0

// «Война и мир»: сколько раз не заметили и сколько раз поймали чужие слова
VAR wp_missed = 0
VAR wp_caught = 0

// «Воскресение»: сколько подарков сделали без спроса и сколько раз спросили
VAR re_gifts = 0
VAR re_asked = 0

// «Смерть Ивана Ильича»: сколько переводов точны и сколько злы
VAR iv_true = 0
VAR iv_harsh = 0

// Горький. «Старуха Изергиль»: скольких пустили к огню
VAR iz_guests = 0

// «На дне»: сколько раз молча работали
VAR lo_deeds = 0

// «Челкаш»: от скольких дел отказались, на сколько согласились и кто остался на берегу
VAR ck_refused = 0
VAR ck_jobs = 0
VAR ck_left = ""

// Песни: сколько раз назвали вслух соколиное
VAR sg_seen = 0

// Андреев. «Красный смех» и «Молчание»: куда клонит, плюс к смеху, минус к тишине
VAR rl_tilt = 0

// «Чёрные маски»: сколько масок узнали и сколько выгнали
VAR bm_known = 0
VAR bm_gone = 0

// «Мысль» и «Мои записки»: сколько трудных мыслей выбрали и сколько удобных
VAR th_hard = 0
VAR th_easy = 0

// «Елеазар» и «Василий Фивейский»: заметили ли то, что дано, и сколько раз требовали чуда
VAR el_box = false
VAR el_butterfly = false
VAR el_demands = 0

// Чехов. «Чайка»: сколько раз пошутили и сколько раз удержались
VAR cs_jokes = 0
VAR cs_held = 0

// «Дядя Ваня»: верные строки, строки, зря записанные на профессора, и узнали ли, что продажа правда его
VAR uv_true = 0
VAR uv_blame = 0
VAR uv_sale = false

// «Три сестры»: сколько осколков про прошлое и сколько про то, что идёт сейчас
VAR ts_past = 0
VAR ts_now = 0

// «Вишнёвый сад»: сколько раз рассмотрели мелочь с краю и сколько раз красивое посередине
VAR co_small = 0
VAR co_lovely = 0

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
INCLUDE story/tolstoy.ink
INCLUDE story/anna.ink
INCLUDE story/war_peace.ink
INCLUDE story/resurrection.ink
INCLUDE story/ivan_ilyich.ink
INCLUDE story/gorky.ink
INCLUDE story/izergil.ink
INCLUDE story/lower_depths.ink
INCLUDE story/chelkash.ink
INCLUDE story/songs.ink
INCLUDE story/andreev.ink
INCLUDE story/red_laugh.ink
INCLUDE story/black_masks.ink
INCLUDE story/thought.ink
INCLUDE story/eleazar.ink
INCLUDE story/chekhov.ink
INCLUDE story/seagull.ink
INCLUDE story/uncle_vanya.ink
INCLUDE story/three_sisters.ink
INCLUDE story/cherry_orchard.ink
