// Руты Достоевского, Гоголя, Толстого, Горького, Андреева, Чехова, Пушкина, Лермонтова, Гончарова и Булгакова. Все тексты — ЧЕРНОВИК.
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
// Достоевский стал объяснять Ивану, зачем всё это было
VAR gave_meaning = false

// «Бесы»: сколько раз Ставрогин сказал правду, кого освободил и насколько на него давили
VAR honest = 0
VAR freed = 0
VAR pressure = 0
VAR told_shatov = false
VAR told_kirillov = false

// «Идиот»: сколько раз вспомнили, чего хочет сам человек, и сколько просидели молча
VAR her_word = 0
VAR silence = 0
// Достоевский сам сказал увезти Аглаю
VAR sent_her = false

// Гоголь. «Вий»: сколько раз Хома взглянул
VAR vi_looks = 0
// Хома рассказал про девятнадцать вареников
VAR vi_dumplings = false

// «Ночь перед Рождеством»: сколько услуг принял Вакула и сколько раз расслышали Оксану
VAR ch_services = 0
VAR ch_heard = 0
// Вакула оставил себе чёртовы подковы, и горн с тех пор горит сам
VAR ch_forge_taken = false

// «Мёртвые души»: сколько сделок не сорвали, кого спасли от продажи, о ком расспросили и кого вписали
VAR so_sold = 0
VAR so_saved_1 = false
VAR so_saved_2 = false
VAR so_saved_3 = false
VAR so_names = 0
VAR so_wrote = 0
// Чьи голоса из списка Чичиков услышал
VAR so_read_stepan = false
VAR so_read_pyotr = false
VAR so_read_maxim = false
VAR so_read_grigory = false

// Петербургские рассказы: сколько раз говорили с самим Акакием, а не с шинелью
VAR ta_seen = 0
// Что разглядели в Акакии: серые глаза и дружбу с буквой «ферт»
VAR ta_eyes = false
VAR ta_letter = false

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
VAR re_signed = false

// «Смерть Ивана Ильича»: сколько переводов точны и сколько злы
VAR iv_true = 0
VAR iv_harsh = 0

// Горький. «Старуха Изергиль»: скольких пустили к огню
VAR iz_guests = 0

// «На дне»: сколько раз молча работали
VAR lo_deeds = 0
VAR lo_said_pain = false
VAR lo_said_dust = false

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

// Пушкин. Что сделали с кляксой: 0 стирали, 1 посыпали песком, 2 пририсовали усы
VAR pu_blot = 0

// «Маленькие трагедии»: пойманные детали, похвалы и поймана ли последняя деталь
VAR lt_caught = 0
VAR lt_missed = 0
VAR lt_last = false

// «Капитанская дочка»: сколько вещей вернули Маше, вернули ли душегрейку и сколько раз вечер стал глаже
VAR cd_hers = 0
VAR cd_warm = false
VAR cd_smooth = 0

// «Евгений Онегин»: сколько строк поправили и поправили ли выстрел
VAR eo_edits = 0
VAR eo_misfire = false

// Сказки: сколько вопросов осталось, сколько пропусков досказали, сколько оставили и досказана ли цепь
VAR ft_left = 8
VAR ft_heard = 0
VAR ft_missed = 0
VAR ft_last = false

// Лермонтов. Что он сделал на привале: 0 сказал, что не знает, 1 расправил крылья, 2 ушёл
VAR le_step = 0

// «Мцыри»: силы монаха, неспешные полудни, просьбы о помощи и спешные переходы до леса
VAR mt_strength = 7
VAR mt_slow = 2
VAR mt_asked = 0
VAR mt_hurried = 0

// «Герой нашего времени»: сколько раз сказали то же самое, но прямо
VAR he_exact = 0

// «Демон»: пойманные повторы, пропущенные и обиженные живые фразы
VAR dm_caught = 0
VAR dm_missed = 0
VAR dm_hurt = 0

// Стихи: погода от 0 до 4, дотерпели ли тихую минуту и унесло ли листок
VAR po_wind = 1
VAR po_calm = false
VAR po_blown = false

// Гончаров: сколько раз он остался лежать во вступлении
VAR gn_lay = 0

// «Обломов»: сколько раз приняли угощение, отказались и угадали, что нужно хозяйке. ob_end — исход: 1 светло, 2 темно
VAR ob_taken = 0
VAR ob_refused = 0
VAR ob_shared = 0
VAR ob_end = 0

// «Обыкновенная история»: сколько раз вычеркнули каждое дело, часы с Лизаветой и с Александром, сколько раз её дождались
VAR or_boss = 0
VAR or_dowry = 0
VAR or_people = 0
VAR or_book = 0
VAR or_hours = 0
VAR or_waited = 0
VAR or_nephew = 0
VAR or_end = 0

// «Обрыв»: цветы за добрые неправды, солгали ли Марфеньке, что сказали бабушке и Вере, сколько раз промолчали
VAR pr_flowers = 0
VAR pr_martha = false
VAR pr_told = false
VAR pr_blessed = false
VAR pr_quiet = 0
VAR pr_end = 0

// «Паллада»: рулевой (0 стоит, 1 повис, 2 спит), уснул ли хоть раз, сколько каких историй рассказано, время ночи
VAR fr_drowsy = 0
VAR fr_slept = false
VAR fr_cosy = 0
VAR fr_funny = 0
VAR fr_true = 0
VAR fr_asked = 0
VAR fr_hour = 1
VAR fr_end = 0

// Булгаков: сколько раз он сжёг рукопись ещё раз
VAR bu_burned = 0

// «Записки юного врача»: честные и гладкие записи о враче и кто перехватил крючок. yd_end — исход: 1 светло, 2 темно
VAR yd_honest = 0
VAR yd_smooth = 0
VAR yd_hook = false
VAR yd_end = 0

// «Белая гвардия»: за скольких заплачено и кто вернулся живым
VAR wg_paid = 0
VAR wg_lario = false
VAR wg_vik = false
VAR wg_nik = false
VAR wg_lena = false
VAR wg_end = 0

// «Роковые яйца»: сколько ошибок поправили и сколько пропустили, поправлены ли отчёт и заметка
VAR fe_fixed = 0
VAR fe_missed = 0
VAR fe_guard = false
VAR fe_news = false
VAR fe_end = 0

// «Мастер и Маргарита»: сколько записей о вине и сколько о страхе
VAR mm_guilt = 0
VAR mm_fear = 0
VAR mm_end = 0

// Встречи писателей: кто пришёл в гости, проигрывал ли он хозяину, был ли с ним разорван союз и сколько у него союзников. Их ставит игра
VAR guest = ""
VAR beaten = false
VAR broken = false
VAR allies = 0
// Чем кончилось с каждым писателем и сколько миров погибло
VAR fate_dostoevsky = ""
VAR fate_gogol = ""
VAR fate_tolstoy = ""
VAR fate_gorky = ""
VAR fate_andreev = ""
VAR fate_chekhov = ""
VAR fate_pushkin = ""
VAR fate_lermontov = ""
VAR fate_goncharov = ""
VAR fate_bulgakov = ""
VAR lost = 0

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
INCLUDE story/pushkin.ink
INCLUDE story/little_tragedies.ink
INCLUDE story/captains_daughter.ink
INCLUDE story/eugene_onegin.ink
INCLUDE story/fairy_tales.ink
INCLUDE story/lermontov.ink
INCLUDE story/mtsyri.ink
INCLUDE story/hero_of_our_time.ink
INCLUDE story/demon.ink
INCLUDE story/poems.ink
INCLUDE story/goncharov.ink
INCLUDE story/oblomov.ink
INCLUDE story/ordinary_story.ink
INCLUDE story/precipice.ink
INCLUDE story/frigate.ink
INCLUDE story/bulgakov.ink
INCLUDE story/young_doctor.ink
INCLUDE story/white_guard.ink
INCLUDE story/fatal_eggs.ink
INCLUDE story/master.ink
INCLUDE story/travels.ink
INCLUDE story/allies.ink
INCLUDE story/finals.ink
INCLUDE story/worlds.ink
INCLUDE story/intro.ink
