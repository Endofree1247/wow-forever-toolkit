using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WowAddonCleanerSuite
{
    public class PopularMacroEntry
    {
        public string Title { get; set; }
        public string Category { get; set; }
        public string ShortSummary { get; set; }
        public string MacroName { get; set; }
        public string MacroText { get; set; }
        public string Circumstances { get; set; }
        public string HowItWorks { get; set; }
    }

    public static class PopularMacrosCatalog
    {
        private static readonly string[] SupportedClasses = new string[]
        {
            "Паладин", "Жрец", "Шаман", "Друид",
            "Воин", "Маг", "Охотник", "Чернокнижник", "Разбойник"
        };

        private static readonly HashSet<string> ValidSlashCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "/cast",
            "/castsequence",
            "/use",
            "/cancelaura",
            "/stopcasting",
            "/startattack",
            "/stopattack",
            "/petattack",
            "/petpassive",
            "/petfollow",
            "/dismount",
            "/cleartarget",
            "/targetenemy",
            "/targetenemyplayer"
        };

        private static readonly HashSet<string> SimpleConditionals = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "@mouseover", "@player", "@pet", "@target",
            "target=mouseover", "target=player", "target=pet", "target=target",
            "help", "harm", "nohelp", "noharm", "exists", "noexists", "dead", "nodead",
            "combat", "nocombat",
            "stealth", "nostealth",
            "swimming", "noswimming",
            "outdoors", "indoors",
            "mounted", "dismounted",
            "flying", "noflying",
            "nomod", "mod", "modifier",
            "pet", "nopet",
            "channeling", "nochanneling"
        };

        private static PopularMacroEntry Make(
            string title,
            string category,
            string shortSummary,
            string macroName,
            string macroText,
            string circumstances,
            string howItWorks)
        {
            return new PopularMacroEntry
            {
                Title = title,
                Category = category,
                ShortSummary = shortSummary,
                MacroName = macroName,
                MacroText = macroText,
                Circumstances = circumstances,
                HowItWorks = howItWorks
            };
        }

        public static string[] GetAllClassNames()
        {
            return (string[])SupportedClasses.Clone();
        }

        public static List<PopularMacroEntry> GetForClass(string className)
        {
            string c = (className ?? string.Empty).Trim();

            if (c == "Паладин") return BuildPaladin();
            if (c == "Жрец") return BuildPriest();
            if (c == "Шаман") return BuildShaman();
            if (c == "Друид") return BuildDruid();
            if (c == "Воин") return BuildWarrior();
            if (c == "Маг") return BuildMage();
            if (c == "Охотник") return BuildHunter();
            if (c == "Чернокнижник") return BuildWarlock();
            if (c == "Разбойник") return BuildRogue();

            return BuildPaladin();
        }

        public static bool ValidateMacro(PopularMacroEntry entry, out string error)
        {
            if (entry == null)
            {
                error = "Пустая запись макроса.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(entry.Title) ||
                string.IsNullOrWhiteSpace(entry.Category) ||
                string.IsNullOrWhiteSpace(entry.ShortSummary) ||
                string.IsNullOrWhiteSpace(entry.Circumstances) ||
                string.IsNullOrWhiteSpace(entry.HowItWorks))
            {
                error = string.Format("Не заполнены описания у макроса «{0}».", entry.Title ?? "?");
                return false;
            }
            if (string.IsNullOrWhiteSpace(entry.MacroName) || entry.MacroName.Trim().Length > 16)
            {
                error = string.Format("Имя макроса «{0}» пустое или длиннее 16 символов.", entry.Title);
                return false;
            }
            if (string.IsNullOrWhiteSpace(entry.MacroText))
            {
                error = string.Format("Пустой текст макроса «{0}».", entry.Title);
                return false;
            }
            if (entry.MacroText.Length > 255)
            {
                error = string.Format("Макрос «{0}» превышает 255 символов ({1}).", entry.Title, entry.MacroText.Length);
                return false;
            }

            string[] lines = entry.MacroText.Replace("\r\n", "\n").Split('\n');
            int firstCancelAuraLine = -1;
            int firstCastLine = -1;
            string cancelTarget = null;
            string castTarget = null;

            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li].Trim();
                if (line.Length == 0) continue;

                // Balanced brackets & parentheses
                int sqDepth = 0;
                int parenDepth = 0;
                for (int ci = 0; ci < line.Length; ci++)
                {
                    char ch = line[ci];
                    if (ch == '[')
                    {
                        sqDepth++;
                        if (sqDepth > 1)
                        {
                            error = string.Format("Вложенная скобка '[' в «{0}» (строка {1}).", entry.Title, li + 1);
                            return false;
                        }
                    }
                    else if (ch == ']')
                    {
                        sqDepth--;
                        if (sqDepth < 0)
                        {
                            error = string.Format("Лишняя ']' в «{0}» (строка {1}).", entry.Title, li + 1);
                            return false;
                        }
                    }
                    else if (ch == '(')
                    {
                        parenDepth++;
                    }
                    else if (ch == ')')
                    {
                        parenDepth--;
                        if (parenDepth < 0)
                        {
                            error = string.Format("Лишняя ')' в «{0}» (строка {1}).", entry.Title, li + 1);
                            return false;
                        }
                    }
                }
                if (sqDepth != 0 || parenDepth != 0)
                {
                    error = string.Format("Незакрытые скобки в «{0}» (строка {1}).", entry.Title, li + 1);
                    return false;
                }

                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    if (!line.Equals("#showtooltip", StringComparison.OrdinalIgnoreCase) &&
                        !line.StartsWith("#showtooltip ", StringComparison.OrdinalIgnoreCase))
                    {
                        error = string.Format("Некорректная директива '{0}' в «{1}».", line, entry.Title);
                        return false;
                    }
                    continue;
                }

                if (!line.StartsWith("/", StringComparison.Ordinal))
                {
                    error = string.Format("Строка без '/' команды в «{0}»: {1}", entry.Title, line);
                    return false;
                }

                int spaceIdx = line.IndexOf(' ');
                string cmd = spaceIdx > 0 ? line.Substring(0, spaceIdx) : line;
                string args = spaceIdx > 0 ? line.Substring(spaceIdx + 1).Trim() : string.Empty;

                if (!ValidSlashCommands.Contains(cmd))
                {
                    error = string.Format("Неизвестная или неподдерживаемая команда '{0}' в «{1}».", cmd, entry.Title);
                    return false;
                }

                if ((cmd.Equals("/cast", StringComparison.OrdinalIgnoreCase) ||
                     cmd.Equals("/castsequence", StringComparison.OrdinalIgnoreCase) ||
                     cmd.Equals("/use", StringComparison.OrdinalIgnoreCase) ||
                     cmd.Equals("/cancelaura", StringComparison.OrdinalIgnoreCase)) &&
                    string.IsNullOrWhiteSpace(args))
                {
                    error = string.Format("Команда '{0}' без заклинания в «{1}».", cmd, entry.Title);
                    return false;
                }

                // Validate all [cond,...] blocks on this line
                MatchCollection condMatches = Regex.Matches(line, @"\[([^\]]*)\]");
                for (int mi = 0; mi < condMatches.Count; mi++)
                {
                    string inside = condMatches[mi].Groups[1].Value.Trim();
                    if (inside.Length == 0) continue; // [] fallback is valid
                    string[] parts = inside.Split(',');
                    for (int pi = 0; pi < parts.Length; pi++)
                    {
                        string tok = parts[pi].Trim();
                        if (!IsValidConditionalToken(tok))
                        {
                            error = string.Format("Неподдерживаемое условие '[{0}]' в «{1}».", tok, entry.Title);
                            return false;
                        }
                    }
                }

                if (cmd.Equals("/cancelaura", StringComparison.OrdinalIgnoreCase))
                {
                    if (firstCancelAuraLine < 0)
                    {
                        firstCancelAuraLine = li;
                        cancelTarget = StripConditionals(args);
                    }
                }
                else if (cmd.Equals("/cast", StringComparison.OrdinalIgnoreCase))
                {
                    string stripped = StripConditionals(args);
                    if (firstCastLine < 0 && !string.IsNullOrEmpty(stripped))
                    {
                        firstCastLine = li;
                        castTarget = stripped;
                    }
                    if (!string.IsNullOrEmpty(cancelTarget) &&
                        stripped.IndexOf(cancelTarget, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        firstCancelAuraLine > li)
                    {
                        error = string.Format("В «{0}» /cancelaura должен стоять ВЫШЕ /cast.", entry.Title);
                        return false;
                    }
                }
            }

            if (firstCancelAuraLine >= 0 && firstCastLine >= 0 &&
                !string.IsNullOrEmpty(cancelTarget) && !string.IsNullOrEmpty(castTarget) &&
                castTarget.IndexOf(cancelTarget, StringComparison.OrdinalIgnoreCase) >= 0 &&
                firstCancelAuraLine > firstCastLine)
            {
                error = string.Format("В «{0}» /cancelaura должен стоять до /cast.", entry.Title);
                return false;
            }

            error = null;
            return true;
        }

        private static string StripConditionals(string args)
        {
            return Regex.Replace(args ?? string.Empty, @"\[[^\]]*\]", string.Empty).Trim().TrimStart('!');
        }

        private static bool IsValidConditionalToken(string tok)
        {
            if (string.IsNullOrWhiteSpace(tok)) return false;
            string low = tok.Trim().ToLowerInvariant();
            if (low == "@focus" || low == "target=focus" || low == "@cursor" || low == "target=cursor")
            {
                return false;
            }
            if (SimpleConditionals.Contains(low)) return true;
            if (Regex.IsMatch(low, @"^(mod|modifier):(shift|alt|ctrl)(/(shift|alt|ctrl))*$")) return true;
            if (Regex.IsMatch(low, @"^(no)?(stance|form):[0-6](/[0-6])*$")) return true;
            if (low.StartsWith("nochanneling:", StringComparison.Ordinal) && low.Length > "nochanneling:".Length) return true;
            if (low.StartsWith("channeling:", StringComparison.Ordinal) && low.Length > "channeling:".Length) return true;
            return false;
        }

        public static bool ValidateAll(out int totalChecked, out string firstError)
        {
            totalChecked = 0;
            firstError = null;
            for (int i = 0; i < SupportedClasses.Length; i++)
            {
                string cls = SupportedClasses[i];
                List<PopularMacroEntry> entries = GetForClass(cls);
                if (entries == null || entries.Count < 7)
                {
                    firstError = string.Format("У класса «{0}» меньше 7 частых макросов.", cls);
                    return false;
                }
                for (int j = 0; j < entries.Count; j++)
                {
                    totalChecked++;
                    string err;
                    if (!ValidateMacro(entries[j], out err))
                    {
                        firstError = string.Format("[{0}] {1}", cls, err);
                        return false;
                    }
                }
            }
            return true;
        }

        private static List<PopularMacroEntry> BuildPaladin()
        {
            return new List<PopularMacroEntry>
            {
                Make("Бабл: вход и мгновенное снятие", "Сейв / Танк",
                    "1-й клик включает щит, 2-й сразу снимает",
                    "БаблСброс",
                    "#showtooltip Божественный щит\n/cancelaura Божественный щит\n/cast Божественный щит",
                    "• Танку в рейде: экстренно сбросить опасный стак-дебафф и через полсекунды снять бабл, чтобы босс не сорвался на хилов или ДД.\n• В PvP: сбросить контроль/доты и сразу вернуться к ударам или касту.\n• /cancelaura стоит строкой выше /cast, поэтому повторный клик не снимет щит сразу при активации.",
                    "1-е нажатие активирует «Божественный щит» (пока баффа нет, /cancelaura игнорируется). 2-е нажатие моментально снимает бафф с себя."),
                Make("Очищение по курсору (+стопкаст)", "Диспел",
                    "Прерывает каст и чистит цель под мышкой",
                    "ОчищМО",
                    "#showtooltip Очищение\n/stopcasting\n/cast [@mouseover,help,nodead][help,nodead][@player] Очищение",
                    "• На боссах с критическими ядами/болезнями/магией (овца, страх по танку или хилу): некогда ждать окончания длинного «Света небес».\n• На рейд-фреймах: достаточно навести мышь на полоску союзника, не сбрасывая босса или танка из цели.",
                    "Моментально прерывает текущий каст и применяет «Очищение» на союзника под курсором, иначе в цель, иначе на себя."),
                Make("Благословение защиты по наведению", "Сейв",
                    "Спасение сорвавшего агро ДД или хила",
                    "БоП_МО",
                    "#showtooltip Благословение защиты\n/stopcasting\n/cast [@mouseover,help,nodead][help,nodead][@player] Благословение защиты",
                    "• В рейде и 5-ппл данже, когда маг/лок/хил переагрил мобов или босса и умрёт за один удар.\n• На арене/БГ для спасения напарника от бурста роги, воина или ханта.",
                    "Останавливает текущий каст и без потери таргета даёт физический иммунитет цели под мышкой."),
                Make("Благословение свободы по курсору", "PvP / Сейв",
                    "Снимает руты и замедления без смены цели",
                    "СвободаМО",
                    "#showtooltip Благословение свободы\n/cast [@mouseover,help,nodead][help,nodead][@player] Благословение свободы",
                    "• На БГ и арене: быстро освободить вара/флагоносца из корней или ледяной новы, не отрываясь от атаки.\n• В данжах и рейдах против боссов/мобов с приморозкой или замедлением на танке.",
                    "Накладывает «Благословение свободы» на союзника под курсором (приоритет 1), в цели (2) или на себя (3)."),
                Make("Возложение рук (экстренный сейв)", "Сейв",
                    "Мгновенный фулл-хил при падении танка",
                    "ЛоХ_МО",
                    "#showtooltip Возложение рук\n/stopcasting\n/cast [@mouseover,help,nodead][help,nodead][@player] Возложение рук",
                    "• Когда танк упал до 10–15% HP и времени на любой каст уже нет — счёт идёт на миллисекунды.\n• В соло-прокачке при неудачном пуле лишних мобов (срабатывает на себя).",
                    "Сразу обрывает каст заклинания и мгновенно выхиливает союзника под курсором или вашу цель."),
                Make("Свет небес + эконом Ур. 1 по Shift", "Хил",
                    "Обычный клик — макс. ранг, Shift — Ур. 1",
                    "СветШифт",
                    "#showtooltip\n/cast [mod:shift,@mouseover,help,nodead][mod:shift,help,nodead][mod:shift,@player] Свет небес(Уровень 1); [@mouseover,help,nodead][help,nodead][@player] Свет небес",
                    "• Затяжные бои в рейде, где проседает мана: Уровень 1 обновляет баффы от крита («Свет милосердия» / проки) почти бесплатно.\n• Обычное нажатие лечит полным рангом по фреймам рейда.",
                    "Без Shift — максимальный «Свет небес» по курсору/цели/себе; с зажатым Shift — «Свет небес(Уровень 1)»."),
                Make("Правосудие + старт автоатаки", "Ретри / Танк",
                    "Начинает белые удары даже на кд",
                    "ПравосАт",
                    "#showtooltip Правосудие\n/startattack\n/cast Правосудие",
                    "• На переключениях по трешу или тотемам: если старая цель умерла, обычное Правосудие не запускает автоатаку, пока кнопка на перезарядке.\n• Важно для поддержания печатей и генерации маны/угрозы.",
                    "Включает автоатаку по ближайшему врагу (или текущей цели) и сразу прожимает «Правосудие».")
            };
        }

        private static List<PopularMacroEntry> BuildPriest()
        {
            return new List<PopularMacroEntry>
            {
                Make("Слово силы: Щит по наведению", "Сейв / Хил",
                    "Мгновенный щит по фрейму рейда/группы",
                    "ЩитМО",
                    "#showtooltip Слово силы: Щит\n/cast [@mouseover,help,nodead][help,nodead][@player] Слово силы: Щит",
                    "• Во время спайк-урона по рейду, перебежек и перед предсказуемым АоЕ босса, когда стоять и кастовать нельзя.\n• В PvP для защиты от внезапного бурста по союзнику.",
                    "Ставит щит на союзника под курсором, иначе в цели, иначе на самого жреца."),
                Make("Умное Рассеивание (свой/чужой)", "Диспел / PvP",
                    "Снимает дебафф с друга или бафф с врага",
                    "ДиспелМО",
                    "#showtooltip Рассеивание заклинаний\n/stopcasting\n/cast [@mouseover,exists,nodead][exists,nodead][@player] Рассеивание заклинаний",
                    "• Одна кнопка для двух ролей: чистит магию с союзника по фрейму И пуржит щиты/баффы с врага под курсором.\n• На арене и в рейдах (снятие контроля с хила или божественных баффов с мобов).",
                    "Прерывает каст и применяет «Рассеивание заклинаний» по любой живой цели под мышкой или в таргете."),
                Make("Внутреннее сосредоточение + Великое исц.", "Бурст-хил",
                    "Бесплатный усиленный хил в 1 клик",
                    "ФокусХил",
                    "#showtooltip Великое исцеление\n/cast Внутреннее сосредоточение\n/cast [@mouseover,help,nodead][help,nodead][@player] Великое исцеление",
                    "• Когда маны почти не осталось, а танку срочно нужен мощный критовый прохил без затрат маны.\n• Уменьшает расход маны на 100% и повышает шанс крита в одном нажатии.",
                    "Включает «Внутреннее сосредоточение» (вне ГКД) и сразу начинает каст «Великого исцеления» по курсору/цели."),
                Make("Быстрое исцеление / Shift: Обновление", "Хил",
                    "2 популярных хила на одной кнопке",
                    "ФлешХоТ",
                    "#showtooltip\n/cast [mod:shift,@mouseover,help,nodead][mod:shift,help,nodead][mod:shift,@player] Обновление; [@mouseover,help,nodead][help,nodead][@player] Быстрое исцеление",
                    "• Удобная раскладка для хила на ходу: быстрое спасение обычным нажатием и поддержание ХоТа «Обновление» через Shift.\n• Экономит слот на основной панели.",
                    "Обычный клик — «Быстрое исцеление» по маусоверу; с Shift — «Обновление» по маусоверу."),
                Make("Уход в тень (мгновенный сброс агро)", "Сейв / Агро",
                    "Обрывает каст и сбрасывает мобов",
                    "ФейдСтоп",
                    "#showtooltip Уход в тень\n/stopcasting\n/cast Уход в тень",
                    "• В 5-ппл данжах при лечении свежего пула, когда адды бегут на хила раньше первого агра танка.\n• В ШП при высоком бурстовом уроне на старте боя с боссом.",
                    "Немедленно отменяет кастуемое заклинание и моментально прожимает «Уход в тень»."),
                Make("Пытка разума без обрыва тика", "ШП ДД",
                    "Спам кнопки не режет последний тик урона",
                    "ПыткаБезРеза",
                    "#showtooltip Пытка разума\n/cast [nochanneling:Пытка разума] Пытка разума",
                    "• Главный макрос ШП в рейдах и данжах: при частом прожатии клавиши обычная кнопка перезапускает потоковое заклинание и теряет последний тик урона + ману.\n• С этим макросом можно смело жать кнопку заранее под конец каста.",
                    "Начинает «Пытку разума» только тогда, когда вы уже закончили предыдущее потоковое чтение."),
                Make("Слово Тьмы: Боль по наведению", "ДоТ / Мульти",
                    "Развешивание ДоТа по паку без сбития цели",
                    "БольМО",
                    "#showtooltip Слово Тьмы: Боль\n/cast [@mouseover,harm,nodead][harm,nodead] Слово Тьмы: Боль",
                    "• На паках мобов и боях с несколькими целями: позволяет навести мышь на имя/модель адда и кинуть ДоТ, оставаясь в таргете на основном боссе.\n• На БГ для сбивания бинтов и выхода рог из боя.",
                    "Накладывает «Слово Тьмы: Боль» на врага под курсором, а если под мышкой никого нет — на текущую цель.")
            };
        }

        private static List<PopularMacroEntry> BuildShaman()
        {
            return new List<PopularMacroEntry>
            {
                Make("Сбитие каста Земным шоком (Ур. 1)", "Сбитие",
                    "Экономный быстрый кик по курсору",
                    "ШокКик",
                    "#showtooltip Земной шок(Уровень 1)\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Земной шок(Уровень 1)",
                    "• В данжах, рейдах и PvP для мгновенного сбития опасных заклинаний (лечение мобов, каст босса/хила).\n• Уровень 1 стоит минимум маны, но сбивает каст точно так же, как максимальный.",
                    "Останавливает текущий каст и сразу бьёт «Земным шоком(Уровень 1)» по врагу под курсором или в цели."),
                Make("Природная стремительность + Волна", "Сейв-хил",
                    "Мгновенный большой хил без времени каста",
                    "ПСВолна",
                    "#showtooltip Природная стремительность\n/stopcasting\n/cast Природная стремительность\n/cast [@mouseover,help,nodead][help,nodead][@player] Волна исцеления",
                    "• Экстренная ситуация, когда танк на грани смерти и 1.5–2.5 сек каста означают вайп.\n• В PvP чтобы мгновенно поднять себя или напарника под прессингом.",
                    "Прерывает каст, активирует «Природную стремительность» и сразу запускает мгновенную «Волну исцеления»."),
                Make("Цепное исцеление + Shift: Уровень 1", "Рейд-хил",
                    "Экономия маны по Шифту или мощный хил",
                    "ЧайникШифт",
                    "#showtooltip\n/cast [mod:shift,@mouseover,help,nodead][mod:shift,help,nodead][mod:shift,@player] Цепное исцеление(Уровень 1); [@mouseover,help,nodead][help,nodead][@player] Цепное исцеление",
                    "• В затяжном рейде, когда рейд просел слегка или нужно развесить бафф лечения без слива маны в ноль.\n• Обычное нажатие лечит полным рангом по фреймам.",
                    "Без Shift — максимальное «Цепное исцеление» по курсору/цели; с Shift — «Цепное исцеление(Уровень 1)»."),
                Make("Развеяние магии по наведению", "Диспел / PvP",
                    "Снятие щитов и баффов с врага под мышкой",
                    "ПуржМО",
                    "#showtooltip Развеяние магии\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Развеяние магии",
                    "• Снимать «Жажду крови», щиты мага/жреца, БоПы и хоты друида на арене, БГ и в данжах (щиты магов-мобов).\n• Позволяет чистить фокусную цель мышкой без потери основного таргета.",
                    "Прерывает ваш каст и снимает магический бафф с врага под курсором или в текущей цели."),
                Make("Тотем трепета (анти-фир по стопкасту)", "Тотем / Сейв",
                    "Мгновенная постановка от страха/сна",
                    "ТрепетСтоп",
                    "#showtooltip Тотем трепета\n/stopcasting\n/cast Тотем трепета",
                    "• На боссах с массовым страхом (Ониксия, Магмадар, БГ/арена против лока или жреца): важно прервать каст и успеть поставить тотем до срабатывания контроля.",
                    "Сбрасывает текущий каст и без задержки ставит «Тотем трепета»."),
                Make("Тотем заземления (ловля заклинаний)", "Тотем / PvP",
                    "Срочный перехват контроля или каста",
                    "ЗаземлСтоп",
                    "#showtooltip Тотем заземления\n/stopcasting\n/cast Тотем заземления",
                    "• В PvP, когда видите летящий каст Превращения, Смерча, Страха или Пиробласта в вас или союзника.\n• В данжах против сильных одиночных заклинаний кастеров.",
                    "Обрывает каст заклинания и мгновенно ставит «Тотем заземления»."),
                Make("Огненный шок + старт автоатаки", "Энх / Элем",
                    "Сразу включает удары в ближнем бою",
                    "ОгнШокАт",
                    "#showtooltip Огненный шок\n/startattack\n/cast [@mouseover,harm,nodead][harm,nodead] Огненный шок",
                    "• Энх-шаманам и при прокачке: при подбеге к новому мобу запускает автоатаку с «Неистовством ветра» и вешает ДоТ.\n• Позволяет кинуть ДоТ в соседа по наведению.",
                    "Включает автоатаку и применяет «Огненный шок» по врагу под курсором или в цели.")
            };
        }

        private static List<PopularMacroEntry> BuildDruid()
        {
            return new List<PopularMacroEntry>
            {
                Make("Умный походный облик (вода / суша / кот)", "Передвижение",
                    "Сам выбирает нужную форму по ситуации",
                    "УмнОблик",
                    "#showtooltip\n/dismount [mounted]\n/cast [swimming] !Водный облик; [outdoors] !Походный облик; !Облик кошки",
                    "• Экономит 3 кнопки на панели: в воде включает тюленя, на открытой местности — гепарда, в данже или здании — кошку (+30% скорости бега).\n• Знак '!' защищает от случайного выхода из формы при спаме.",
                    "Спешивает с маунта (если нужно) и включает оптимальную форму передвижения; повторное нажатие не снимает форму."),
                Make("Природная стремительность + Целительное прик.", "Сейв-хил",
                    "Мгновенный фулл-хил прямо из любой формы",
                    "ПСХил",
                    "#showtooltip Природная стремительность\n/stopcasting\n/cast Природная стремительность\n/cast [@mouseover,help,nodead][help,nodead][@player] Целительное прикосновение",
                    "• Когда танк или напарник падает ниже 20% HP, и ждать 3-секундный каст нельзя.\n• Удобно и танку-медведю, и ресторатору для мгновенного спасения.",
                    "Останавливает текущий каст, включает «Природную стремительность» и сразу лечит «Целительным прикосновением» по курсору/цели."),
                Make("Пауэршифт кота (энергия без снятия формы)", "Ферал ДД",
                    "Мгновенный переморф ради +энергии",
                    "Пауэршифт",
                    "#showtooltip Облик кошки\n/cast !Облик кошки",
                    "• Ключевой PvE/PvP приём кота: при наличии таланта «Свирепость» переморф даёт энергию или снимает замедления и корни в один клик.\n• Знак '!' не даёт остаться в слабой форме гуманоида при спаме.",
                    "Перезапускает «Облик кошки» мгновенно либо возвращает в кошку из другой формы без залипания."),
                Make("Медведь + выход из маунта (безопасный)", "Танк",
                    "Удобный вход в танк-форму для пула",
                    "МедведьСейв",
                    "#showtooltip Облик лютого медведя\n/dismount [mounted]\n/cast [noform:1] !Облик лютого медведя",
                    "• На старте пула пака мобов: даже если вы нажали кнопку дважды в спешке или на маунте — вы точно окажетесь в медведе, не вылетев случайно обратно в гуманоида.\n• В PvP против роги/воина, чтобы срочно набрать броню.",
                    "Сбрасывает маунта и переключает в «Облик лютого медведя» (повторный клик в медведе не снимает форму)."),
                Make("Волшебный огонь для любой формы", "Бафф / Агро",
                    "Сам выбирает звериный или обычный ФФ",
                    "ВолшОгонь",
                    "#showtooltip\n/cast [form:1/3] Волшебный огонь (зверь); [@mouseover,harm,nodead][harm,nodead] Волшебный огонь",
                    "• Одной кнопкой держите дебафф брони -5% и сбиваете инвиз рогам как в коте/медведе, так и в сове/дереве.\n• Вне звериной формы работает по наведению мыши.",
                    "В форме медведя или кота бьёт «Волшебный огонь (зверь)», в остальных формах кастует обычный «Волшебный огонь»."),
                Make("Омоложение по наведению мыши", "Хил",
                    "Быстрое развешивание ХоТов по рейду",
                    "ОмоложМО",
                    "#showtooltip Омоложение\n/cast [@mouseover,help,nodead][help,nodead][@player] Омоложение",
                    "• Основная кнопка рейд-хила: водите мышкой по фреймам и раскидываете «Омоложение» по 5–10 игрокам за секунды без кликания по портретам.",
                    "Вешает «Омоложение» на союзника под курсором, иначе в цель, иначе на себя."),
                Make("Озарение (Иннервейт) по курсору", "Мана / Рейд",
                    "Заливка маны хилу или самому себе",
                    "ОзарениеМО",
                    "#showtooltip Озарение\n/cast [@mouseover,help,nodead][help,nodead][@player] Озарение",
                    "• В рейде: когда РЛ кричит «дайте иннервейт присту/паладину», не нужно искать его среди 40 игроков кликом в цель.\n• В соло-игре при наведении в пустое место всегда даст бафф себе.",
                    "Применяет «Озарение» по союзнику под мышкой (или в таргете), а если никого нет — сразу на вас.")
            };
        }

        private static List<PopularMacroEntry> BuildWarrior()
        {
            return new List<PopularMacroEntry>
            {
                Make("Умный Рывок (вне боя) / Перехват (в бою)", "Мобильность",
                    "Автоматически меняет стойку и прыгает к врагу",
                    "РывокПерехват",
                    "#showtooltip\n/startattack\n/cast [nocombat,nostance:1] Боевая стойка; [combat,nostance:3] Стойка берсерка\n/cast [nocombat] Рывок; [combat] Перехват",
                    "• В рейде, данже и PvP: одна клавиша закрывает и старт пула с «Рывка», и догон убегающего врага/перебежку к новому адду через «Перехват».\n• Нажимайте 1–2 раза, если нужно сменить стойку.",
                    "Вне боя ставит Боевую стойку и жмёт «Рывок»; в бою ставит Стойку берсерка и жмёт «Перехват»."),
                Make("Сбитие каста Зуботычиной (из любой стойки)", "Сбитие / PvP",
                    "Переключается в берсерка и сбивает каст",
                    "ЗуботычКик",
                    "#showtooltip Зуботычина\n/stopcasting\n/cast [nostance:3] Стойка берсерка\n/cast [@mouseover,harm,nodead][harm,nodead] Зуботычина",
                    "• Критический макрос на боссах и арене: если вы стояли в Боевой или Оборонительной стойке, обычная «Зуботычина» не нажмётся.\n• Срабатывает даже по наведению мыши на кастующего соседа.",
                    "Отменяет активный замах (напр. Удар героя), при необходимости включает Стойку берсерка и бьёт «Зуботычина»."),
                Make("Провокация по наведению (+Оборонительная)", "Танк",
                    "Быстрый перехват сорвавшегося моба мышкой",
                    "ТаунтМО",
                    "#showtooltip Провокация\n/cast [nostance:2] Оборонительная стойка\n/cast [@mouseover,harm,nodead][harm,nodead] Провокация\n/startattack",
                    "• На паках в подземелье или при срыве аддов к хилам: наводите курсор прямо на убегающего моба (или его индикатор HP) и таунтите.\n• Автоматически переводит в Оборонительную стойку.",
                    "Включает Оборонительную стойку (если нужно), применяет «Провокацию» по курсору/цели и запускает автоатаку."),
                Make("Кровожадность + старт автоатаки", "Фури / ДД",
                    "Не теряет белые удары при смене целей",
                    "КровожАт",
                    "#showtooltip Кровожадность\n/startattack\n/cast Кровожадность",
                    "• В рейдах на кливах и смене целей: если предыдущий моб умер и вы сменили цель на ходу, когда Кровожадность ещё на кд — без /startattack воин просто стоит и не бьёт белыми ударами, теряя ярость.",
                    "Всегда принудительно включает автоатаку перед попыткой нажать «Кровожадность»."),
                Make("Раскол брони + старт автоатаки", "Танк / Агро",
                    "Набор угрозы и запуск ударов с 1-го нажатия",
                    "РасколАт",
                    "#showtooltip Раскол брони\n/startattack\n/cast [@mouseover,harm,nodead][harm,nodead] Раскол брони",
                    "• Танку на паках из 2–4 мобов: удобно накидывать стаки «Раскола брони» на соседних мобов по наведению мыши, продолжая контролировать основную цель.",
                    "Включает автоатаку и применяет «Раскол брони» на врага под курсором или в текущей цели."),
                Make("Разоружение (авто-вход в Оборонительную)", "Танк / PvP",
                    "Снимает оружие с рог, варов и боссов",
                    "Разоруж",
                    "#showtooltip Разоружение\n/cast [nostance:2] Оборонительная стойка\n/cast [@mouseover,harm,nodead][harm,nodead] Разоружение",
                    "• Против мили-классов на арене/дуэли (особенно в бурст вара или роги) и на ряде опасных гуманоидных мобов/боссов в данжах, чтобы резко снизить входящий урон.",
                    "Переводит в Оборонительную стойку (если вы в другой) и обезоруживает цель под курсором или в таргете."),
                Make("Экстренный сейв танка (Ни шагу + Стена)", "Танк / Сейв",
                    "Максимум выживаемости в одном клике",
                    "СейвТанк",
                    "#showtooltip Глухая оборона\n/cast [nostance:2] Оборонительная стойка\n/cast Ни шагу назад\n/cast Глухая оборона",
                    "• Когда босс бьёт в берсерке/фазе высокого урона, а хилы в контроле или отбегают.\n• Складывает запас временного HP и -60% входящего урона на одной клавише.",
                    "Ставит Оборонительную стойку и прожимает «Ни шагу назад» с «Глухой обороной».")
            };
        }

        private static List<PopularMacroEntry> BuildMage()
        {
            return new List<PopularMacroEntry>
            {
                Make("Антимагия по курсору (+стопкаст)", "Сбитие / PvP",
                    "Мгновенный контрспелл даже посреди каста",
                    "АнтимагМО",
                    "#showtooltip Антимагия\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Антимагия",
                    "• Самый важный макрос мага в PvP и данжах: если вы кастуете «Ледяную стрелу» или «Огненный шар», обычное нажатие Антимагии ждёт конца каста и опаздывает.\n• Наводя мышь на вражеского хила, сбиваете каст не меняя свой таргет.",
                    "Моментально обрывает ваш каст и даёт «Антимагию» по врагу под курсором или в цели."),
                Make("Ледяная глыба: вход и моментальный выход", "Сейв / PvP",
                    "Сбросить дебафф/урон и сразу выпрыгнуть",
                    "ГлыбаСброс",
                    "#showtooltip Ледяная глыба\n/stopcasting\n/cancelaura Ледяная глыба\n/cast Ледяная глыба",
                    "• В рейде и на арене: чтобы снять с себя опасный дебафф (бомбу, яд, заморозку) или пережить ваншот-механику босса и тут же выйти через 0.3 сек, не теряя ДПС.\n• /cancelaura стоит до /cast — 1-й клик ставит глыбу, 2-й снимает.",
                    "Прерывает каст; если Глыбы нет — включает её, если уже висит — мгновенно снимает."),
                Make("Превращение (Овца) по наведению мыши", "Контроль",
                    "Контроль второго моба или хила без сбития цели",
                    "ОвцаМО",
                    "#showtooltip Превращение\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Превращение",
                    "• На паках в подземельях и на арене: быстро превратить меченного крестом/луной моба или вражеского хила под мышкой.\n• За секунду сбрасывает текущий каст для быстрого переконтроля.",
                    "Останавливает текущий каст и превращает в овцу врага под курсором (или вашу текущую цель)."),
                Make("Скачок (мгновенный блинк сквозь каст)", "Мобильность",
                    "Моментальный отпрыг из лужи и станов",
                    "БлинкСтоп",
                    "#showtooltip Скачок\n/stopcasting\n/cast Скачок",
                    "• Когда босс кинул под ноги огонь/войд-зону или нужно мгновенно выйти из стана разбойника/паладина.\n• Без /stopcasting вы теряете 1–2 секунды до окончания текущего каста.",
                    "Сразу прерывает заклинание и телепортирует мага вперёд («Скачок»)."),
                Make("Ледяная стрела + Уровень 1 по Shift", "Кайт / PvP",
                    "Быстрое замедление Ур. 1 с шифтом",
                    "ФростШифт",
                    "#showtooltip\n/cast [mod:shift,@mouseover,harm,nodead][mod:shift,harm,nodead] Ледяная стрела(Уровень 1); [@mouseover,harm,nodead][harm,nodead] Ледяная стрела",
                    "• В PvP против воинов/рог/медведей и на кайте треша в подземелье: «Ледяная стрела(Уровень 1)» кастуется заметно быстрее и вешает такое же замедление за копейки маны.",
                    "Без Shift — максимальная «Ледяная стрела» по курсору/цели; с Shift — быстрая «Ледяная стрела(Уровень 1)»."),
                Make("Снятие малого проклятия по наведению", "Диспел",
                    "Удобное снятие проклятий по фреймам",
                    "СнятПроклМО",
                    "#showtooltip Снятие малого проклятия\n/stopcasting\n/cast [@mouseover,help,nodead][help,nodead][@player] Снятие малого проклятия",
                    "• На рейдовых боссах (Люцифрон, Сапфирон и др.) и в данжах, где на танке/хилах висит дебафф проклятия: снимаете прямо с рейд-фреймов без переключения с босса.",
                    "Обрывает каст и снимает проклятие с союзника под курсором, иначе в цели, иначе с самого мага."),
                Make("Величие разума + мгновенная Овца", "Контроль / PvP",
                    "Инстант Превращение без полосы каста",
                    "ПОМ_Овца",
                    "#showtooltip Величие разума\n/stopcasting\n/cast Величие разума\n/cast [@mouseover,harm,nodead][harm,nodead] Превращение",
                    "• Аркан и гибрид-магам в PvP: когда нужно дать гарантированный мгновенный контроль по бегущему хилу или сбить каст в последний момент.",
                    "Сбрасывает текущий каст, включает «Величие разума» и сразу мгновенно кидает «Превращение».")
            };
        }

        private static List<PopularMacroEntry> BuildHunter()
        {
            return new List<PopularMacroEntry>
            {
                Make("Идеальная автострельба (без сброса!)", "Базовый / ДД",
                    "Спам кнопки не выключает автовыстрел",
                    "АвтоШот!",
                    "#showtooltip Автоматическая стрельба\n/cleartarget [dead]\n/targetenemy [noharm]\n/cast !Автоматическая стрельба",
                    "• В обычной панели повторное нажатие кнопки автострельбы выключает её! С '!' можно жать сколько угодно — выстрелы не прервутся.\n• Если текущий моб умер, сам переключается на живого врага рядом.",
                    "Очищает мёртвую цель, берёт живого врага (если цели нет) и надёжно включает «Автоматическую стрельбу»."),
                Make("Притвориться мертвым + Ледяная ловушка", "PvP / Соло",
                    "Отзыв пета, сброс боя и ловушка в 1 клик",
                    "ФД_Ловушка",
                    "#showtooltip Замораживающая ловушка\n/stopcasting\n/petpassive\n/petfollow\n/cast [combat] Притвориться мертвым\n/cast Замораживающая ловушка",
                    "• В Classic/Forever ловушки нельзя ставить в бою (если нет отдельного таланта): в бою притворяетесь мёртвым (1-е нажатие, пет перестаёт держать вас в бою) и тут же кладёте «Замораживающую ловушку» (2-е нажатие).\n• Незаменимо в дуэлях и при кайте элиток.",
                    "Останавливает выстрел, убирает пета в пассив и ко мне, жмёт «Притвориться мертвым» в бою, затем «Замораживающая ловушка»."),
                Make("Метка охотника + атака питомца", "Пул / ДД",
                    "Отправляет пета в бой одной кнопкой с меткой",
                    "МеткаПет",
                    "#showtooltip Метка охотника\n/cast [@mouseover,harm,nodead][harm,nodead] Метка охотника\n/petattack [@mouseover,harm,nodead][harm,nodead]",
                    "• При квестинге и пуле в данжах: сразу вешает «Метку охотника» и отправляет питомца перехватывать врага.\n• Работает по наведению мыши (удобно отправлять пета на соседнего кастера).",
                    "Накладывает «Метку охотника» на цель (или под курсором) и одновременно посылает питомца в атаку."),
                Make("Ближний бой (Подрезать крылья + Раптор)", "PvP / Кайт",
                    "Подрезает врага и отскакивает с укусом",
                    "БлижнийБой",
                    "#showtooltip Подрезать крылья\n/startattack\n/cast Удар ящера\n/cast Подрезать крылья\n/cast Укус мангуста",
                    "• Когда воин, рога или моб добрался до охотника вплотную и стрелять нельзя: одной клавишей накладываете замедление -50%, ставите «Удар ящера» и контратакуете.",
                    "Запускает ближнюю автоатаку и прожимает «Удар ящера», «Подрезать крылья» и «Укус мангуста» (при проке)."),
                Make("Быстрый отзыв питомца (сейв пета)", "Питомец",
                    "Убирает пета от опасных луж и ловушек",
                    "ОтзывПета",
                    "#showtooltip Притвориться мертвым\n/petpassive\n/petfollow",
                    "• В рейдах (перед взрывом босса, лавой или фиром) и в PvP, чтобы питомца не убили и не завели на чужую пачку мобов.\n• Также перед тем, как кинуть ловушку или притвориться мёртвым.",
                    "Мгновенно переводит питомца в пассивный режим и даёт команду бежать к охотнику."),
                Make("Контузящий выстрел по наведению мыши", "Контроль",
                    "Замедление бегущего врага без смены цели",
                    "КонтузМО",
                    "#showtooltip Контузящий выстрел\n/cast [@mouseover,harm,nodead][harm,nodead] Контузящий выстрел",
                    "• На боссах с бегущими аддами (нужно подморозить/притормозить цель на подходе к хилу) и на БГ по убегающему флагоносцу, не отвлекаясь от основного таргета.",
                    "Даёт «Контузящий выстрел» во врага под курсором, иначе в вашу текущую цель."),
                Make("Переключение духов (Shift: Гепард / Ястреб)", "Духи",
                    "Ускорение бега и боевой дух на 1 кнопке",
                    "ДухиШифт",
                    "#showtooltip\n/cast [mod:shift] Дух гепарда; Дух ястреба",
                    "• На перебежках в рейде и при фарме: быстро включить «Дух гепарда» с Shift, а перед первым выстрелом вернуться в «Дух ястреба» одним нажатием без Shift (чтобы не получить головокружение от удара).",
                    "Без Shift включает боевой «Дух ястреба»; при зажатом Shift — скоростной «Дух гепарда».")
            };
        }

        private static List<PopularMacroEntry> BuildWarlock()
        {
            return new List<PopularMacroEntry>
            {
                Make("Порча по наведению мыши (мульти-ДоТ)", "ДоТ / Рейд",
                    "Развешивает Порчу на пак без сбития таргета",
                    "ПорчаМО",
                    "#showtooltip Порча\n/cast [@mouseover,harm,nodead][harm,nodead] Порча",
                    "• На боссах с 2–4 целями и в подземельях: водите мышкой по табличкам HP соседних мобов и мгновенно вешаете «Порчу», продолжая бить «Стрелой Тьмы» в основную цель.",
                    "Накладывает «Порчу» на врага под курсором, иначе на вашу текущую цель."),
                Make("Страх (Фир) по курсору (+стопкаст)", "Контроль / PvP",
                    "Срочный фир по второму врагу под мышкой",
                    "ФирМО",
                    "#showtooltip Страх\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Страх",
                    "• На арене, БГ и при срыве лишнего моба: мгновенно сбрасываете каст болта и пугаете подбегающего врага по наведению мыши.",
                    "Прерывает текущий каст и начинает «Страх» в цель под курсором или в текущий таргет."),
                Make("Изгнание (Баниш) по курсору (+стопкаст)", "Контроль",
                    "Контроль демона или элементаля без потери цели",
                    "БанишМО",
                    "#showtooltip Изгнание\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Изгнание",
                    "• В рейдах (Огненные Недра, Каражан, Хиджал) и данжах: нужно держать в «Изгнании» конкретного элементаля/демона под мышкой, не сбивая фокус с босса или основной цели.",
                    "Отменяет активный каст и применяет «Изгнание» на врага под курсором или в таргете."),
                Make("Пожирание магии (Охотник Скверны) по МО", "Диспел / Питомец",
                    "Пет диспелит друга или пуржит врага по мышке",
                    "ПожирМО",
                    "#showtooltip Пожирание магии\n/cast [@mouseover,exists,nodead][exists,nodead][@player] Пожирание магии",
                    "• В PvP с призванным Охотником Скверны: снимает «Превращение», «Страх» или «Заморозку» с напарника/себя ИЛИ съедает щиты и баффы с врага простым наведением курсора.",
                    "Приказывает Охотнику Скверны применить «Пожирание магии» по цели под мышкой, в таргете или по самому чернокнижнику."),
                Make("Запрет чар (Сбитие каста петом по МО)", "Сбитие / PvP",
                    "Сало Охотником Скверны даже во время каста",
                    "ЗапретЧарМО",
                    "#showtooltip Запрет чар\n/cast [@mouseover,harm,nodead][harm,nodead] Запрет чар",
                    "• Огромный плюс чернокнижника: умение питомца не тратит ваш ГКД и не сбивает ваш собственный каст! Можно кастовать «Стрелу Тьмы» в одну цель и одновременно закрывать школу вражескому хилу по наведению мыши.",
                    "Даёт команду Охотнику Скверны применить «Запрет чар» по врагу под курсором или в текущей цели."),
                Make("Стрела Тьмы + авто-атака питомца", "ДД / Соло",
                    "Бес или Страж сразу бьёт вашу новую цель",
                    "БолтПет",
                    "#showtooltip Стрела Тьмы\n/cast Стрела Тьмы\n/petattack",
                    "• В прокачке и при быстром переключении на аддов в рейде: избавляет от необходимости каждый раз жать `Ctrl+1`, чтобы питомцы начали бить новую цель.",
                    "Начинает каст «Стрелы Тьмы» и одновременно переводит питомца на текущую цель."),
                Make("Серия ДоТ-проклятий (/castsequence)", "ДоТ / Серия",
                    "3 ДоТа с одной кнопки со сбросом по цели",
                    "ДоТСерия",
                    "#showtooltip\n/castsequence reset=target/combat/12 Порча, Проклятие агонии, Жертвенный огонь",
                    "• В подземельях на треше и при фарме: экономит место на панели — 3 последовательных нажатия вешают полный набор ДоТов на моба.\n• При смене цели, выходе из боя или паузе 12 сек серия сбрасывается на «Порчу».",
                    "Поочерёдно кастует: 1) Порча -> 2) Проклятие агонии -> 3) Жертвенный огонь -> цикл сначала.")
            };
        }

        private static List<PopularMacroEntry> BuildRogue()
        {
            return new List<PopularMacroEntry>
            {
                Make("Безопасная Незаметность (!Незаметность)", "Скрытность",
                    "При частом нажатии не выбивает из стелса",
                    "Стелс!",
                    "#showtooltip Незаметность\n/cast !Незаметность",
                    "• Когда выбегаете из боя и яростно спамите кнопку стелса, чтобы уйти в инвиз в первую миллисекунду — обычная кнопка тут же отменит стелс вторым нажатием.\n• С '!' вы гарантированно остаётесь в Незаметности.",
                    "Включает «Незаметность» и игнорирует повторные нажатия, пока вы уже скрыты."),
                Make("Поиск инвизера и мгновенный Сап (Ошеломл.)", "PvP / Арена",
                    "Находит вражеского рогу/друида в стелсе",
                    "СапПоиск",
                    "#showtooltip Ошеломление\n/cleartarget\n/targetenemyplayer\n/cast Ошеломление",
                    "• В дуэлях и на арене против другого разбойника или ферала: бегаете в стелсе и спамите кнопку — макрос поймает врага в таргет на первой доле секунды засвета и сразу даст «Ошеломление» быстрее, чем среагирует глаз.",
                    "Сбрасывает старую цель, ищет ближайшего вражеского игрока в радиусе засвета и мгновенно применяет «Ошеломление»."),
                Make("Пинок по курсору (+стопкаст, экономия)", "Сбитие",
                    "Моментальный кик без смены цели",
                    "ПинокМО",
                    "#showtooltip Пинок\n/stopcasting\n/cast [@mouseover,harm,nodead][harm,nodead] Пинок",
                    "• В данжах, рейдах и PvP на 2+ кастерах: если соседний враг кастует хил/овцу/опасную абилку — наводите мышь на него и сбиваете «Пинком», сохраняя комбо-поинты на основной цели!",
                    "Сразу даёт «Пинок» врагу под курсором (если в бою и под мышкой враг), иначе в вашу цель."),
                Make("Умный опен: Подлый трюк / Коварный удар", "Скрытность / ДД",
                    "Из стелса бьёт станом, в бою — основной удар",
                    "ОпенУдар",
                    "#showtooltip\n/cast [stealth] Подлый трюк; Коварный удар\n/startattack [nostealth]",
                    "• Экономит кнопку на главной панели: в Незаметности открывается с «Подлого трюка» (или замените на Гарроту/Внезапный удар), а в обычном бою бьёт «Коварный удар» с автоатакой.",
                    "При активном стелсе применяет «Подлый трюк»; вне стелса — «Коварный удар» + запускает автоатаку."),
                Make("Ослепление (Блайнд) по наведению мыши", "Контроль / PvP",
                    "Срочный контроль 2-го врага без потери комбо",
                    "БлайндМО",
                    "#showtooltip Ослепление\n/cast [@mouseover,harm,nodead][harm,nodead] Ослепление",
                    "• Ключевой контроль в PvP и при спасении хила в 5-ппл: ослепляете вражеского хила или подбежавшего моба наведением мыши, НЕ сбрасывая набранные приёмы серии (Combo Points) на текущей цели!",
                    "Кидает «Ослепление» во врага под курсором или в текущую цель."),
                Make("Безопасное Исчезновение (+стопатака)", "Сейв / PvP",
                    "Останавливает автоатаку, чтобы не выбило стелс",
                    "ВанишСейв",
                    "#showtooltip Исчезновение\n/stopattack\n/cast Исчезновение",
                    "• Самая обидная ошибка разбойника — нажать «Исчезновение» и тут же автоатакой в ту же миллисекунду выбить себя обратно из стелса (или не отойти из-за удара).\n• Также в рейдах для полного сброса агро.",
                    "Принудительно отключает автоатаку и сразу прожимает «Исчезновение»."),
                Make("Удар в спину + старт автоатаки", "Даггер / ДД",
                    "Включает белые удары даже при нехватке энергии",
                    "БэкстабАт",
                    "#showtooltip Удар в спину\n/startattack\n/cast Удар в спину",
                    "• При смене таргетов на боссах с аддами: если энергии сейчас 30–50 и навык ещё не сработал, автоатака всё равно сразу начнёт бить ядами и накапливать урон без простоя.",
                    "Запускает автоатаку и при наличии энергии применяет «Удар в спину».")
            };
        }
    }
}
