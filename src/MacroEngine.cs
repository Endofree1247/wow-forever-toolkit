using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WowAddonCleanerSuite
{
    public enum MacroMode
    {
        MouseoverOnly,
        ModifierOnly,
        MouseoverAndModifier
    }

    public enum MacroTargetType
    {
        FriendlyHelp,
        EnemyHarm,
        AnyExists
    }

    public enum MacroRankLocale
    {
        RussianUroven,
        EnglishRank
    }

    public class MacroSpec
    {
        public MacroMode Mode { get; set; }
        public MacroTargetType TargetType { get; set; }
        public MacroRankLocale RankLocale { get; set; }

        public string BaseSpell { get; set; }
        public string BaseRank { get; set; }

        public string Mod1Key { get; set; }
        public string Mod1Spell { get; set; }
        public string Mod1Rank { get; set; }

        public string Mod2Key { get; set; }
        public string Mod2Spell { get; set; }
        public string Mod2Rank { get; set; }

        public bool IncludeShowTooltip { get; set; }
        public bool IncludeStopCasting { get; set; }
        public bool FallbackSelfPlayer { get; set; }
        public bool IncludeStartAttack { get; set; }
        public bool IncludeTrinkets { get; set; }

        public MacroSpec()
        {
            Mode = MacroMode.MouseoverAndModifier;
            TargetType = MacroTargetType.FriendlyHelp;
            RankLocale = MacroRankLocale.RussianUroven;
            BaseSpell = string.Empty;
            BaseRank = string.Empty;
            Mod1Key = "shift";
            Mod1Spell = string.Empty;
            Mod1Rank = string.Empty;
            Mod2Key = string.Empty;
            Mod2Spell = string.Empty;
            Mod2Rank = string.Empty;
            IncludeShowTooltip = true;
            FallbackSelfPlayer = true;
        }
    }

    public class MacroBuildResult
    {
        public string MacroText { get; set; }
        public int CharCount { get; set; }
        public bool ExceedsWowLimit { get; set; }
        public string StatusHint { get; set; }
        public string ExplanationText { get; set; }
    }

    public class ClassMacroPreset
    {
        public string Title { get; set; }
        public string MacroName { get; set; }
        public MacroSpec Spec { get; set; }
    }

    public class WowMacroTarget
    {
        public string DisplayName { get; set; }
        public string CacheFilePath { get; set; }
        public bool IsCharacter { get; set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public static class MacroBuilder
    {
        private static readonly string[] ClassOrder = new string[]
        {
            "Паладин",
            "Жрец",
            "Шаман",
            "Друид",
            "Воин",
            "Маг",
            "Охотник",
            "Чернокнижник",
            "Разбойник"
        };

        public static string[] GetClassNames()
        {
            return (string[])ClassOrder.Clone();
        }

        public static List<ClassMacroPreset> GetPresetsForClass(string className)
        {
            var list = new List<ClassMacroPreset>();
            string c = (className ?? string.Empty).Trim();

            if (c == "Паладин")
            {
                list.Add(Preset("Хил: макс / Shift ур.1", "Свет+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Свет небес", "", "Shift", "", "1", "", "", "", true, true, false, false, false));
                list.Add(Preset("Вспышка + Shift Свет", "Вспышка+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Вспышка света", "", "Shift", "Свет небес", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Диспел маусовер", "Очищение", MacroMode.MouseoverOnly, MacroTargetType.FriendlyHelp, "Очищение", "", "Shift", "", "", "", "", "", true, true, true, false, false));
            }
            else if (c == "Жрец")
            {
                list.Add(Preset("Хил: макс / Shift ур.2", "Хил+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Великое исцеление", "", "Shift", "Исцеление", "2", "", "", "", true, true, false, false, false));
                list.Add(Preset("Обновление + Shift Щит", "ХотЩит", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Обновление", "", "Shift", "Слово силы: Щит", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Рассеивание маусовер", "Диспел", MacroMode.MouseoverAndModifier, MacroTargetType.AnyExists, "Рассеивание заклинаний", "", "Shift", "Устранение болезни", "", "", "", "", true, false, true, false, false));
            }
            else if (c == "Шаман")
            {
                list.Add(Preset("Цепнуха + Shift Малая", "Чейн+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Цепное исцеление", "", "Shift", "Малая волна исцеления", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Волна: макс / Shift ур.4", "Волна+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Волна исцеления", "", "Shift", "", "4", "", "", "", true, true, false, false, false));
                list.Add(Preset("Шок маусовер + стопкаст", "КикШок", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Земной шок", "1", "Shift", "Ледяной шок", "", "", "", "", true, false, true, false, false));
            }
            else if (c == "Друид")
            {
                list.Add(Preset("Омолож + Shift Восст.", "Хот+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Омоложение", "", "Shift", "Восстановление", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Прикоснов: макс / Shift ур.4", "ХТ+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Целительное прикосновение", "", "Shift", "", "4", "", "", "", true, true, false, false, false));
                list.Add(Preset("Снятие проклятия + Яд", "Диспел", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Снятие проклятия", "", "Shift", "Устранение яда", "", "", "", "", true, true, true, false, false));
            }
            else if (c == "Воин")
            {
                list.Add(Preset("Провокация + Дразн. удар", "Таунт+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Провокация", "", "Shift", "Дразнящий удар", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Удар героя + Рассечение", "УГ+Клив", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Удар героя", "", "Shift", "Рассекающий удар", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Перехват / Рывок", "Чардж", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Рывок", "", "Shift", "Перехват", "", "", "", "", true, false, false, true, false));
            }
            else if (c == "Маг")
            {
                list.Add(Preset("Антимагия по маусоверу", "КС", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Антимагия", "", "Shift", "", "", "", "", "", true, false, true, false, false));
                list.Add(Preset("Овца по маусоверу", "Шип", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Превращение", "", "Shift", "", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Стрела: макс / Shift ур.1", "ФБ+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Ледяная стрела", "", "Shift", "", "1", "", "", "", true, false, false, false, false));
            }
            else if (c == "Охотник")
            {
                list.Add(Preset("Метка + Укус змеи", "Метка+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Метка охотника", "", "Shift", "Укус змеи", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Укус виверны / Контуз.", "Контроль", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Контузящий выстрел", "", "Shift", "Дезориентирующий выстрел", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Залп + Прицельный (+тринк)", "Бурст", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Прицельный выстрел", "", "Shift", "Залп", "", "", "", "", true, false, false, true, true));
            }
            else if (c == "Чернокнижник")
            {
                list.Add(Preset("Страх по маусоверу", "Фир", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Страх", "", "Shift", "Лик смерти", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Порча + Проклятие агонии", "Доты", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Порча", "", "Shift", "Проклятие агонии", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Стрела Тьмы + Изгнание", "ШБ+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Стрела Тьмы", "", "Shift", "Изгнание", "", "", "", "", true, false, false, false, false));
            }
            else // Разбойник
            {
                list.Add(Preset("Пинок по маусоверу", "Кик", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Пинок", "", "Shift", "", "", "", "", "", true, false, true, true, false));
                list.Add(Preset("Ослепление по маусоверу", "Блайнд", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Ослепление", "", "Shift", "Парализующий удар", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Коварный удар + Потрош.", "Атака+", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Коварный удар", "", "Shift", "Потрошение", "", "", "", "", true, false, false, true, false));
            }

            return list;
        }

        private static ClassMacroPreset Preset(
            string title, string macroName, MacroMode mode, MacroTargetType target,
            string baseSpell, string baseRank,
            string mod1Key, string mod1Spell, string mod1Rank,
            string mod2Key, string mod2Spell, string mod2Rank,
            bool tooltip, bool selfFallback, bool stopCast, bool startAttack, bool trinkets)
        {
            return new ClassMacroPreset
            {
                Title = title,
                MacroName = macroName,
                Spec = new MacroSpec
                {
                    Mode = mode,
                    TargetType = target,
                    RankLocale = MacroRankLocale.RussianUroven,
                    BaseSpell = baseSpell,
                    BaseRank = baseRank,
                    Mod1Key = mod1Key,
                    Mod1Spell = mod1Spell,
                    Mod1Rank = mod1Rank,
                    Mod2Key = mod2Key,
                    Mod2Spell = mod2Spell,
                    Mod2Rank = mod2Rank,
                    IncludeShowTooltip = tooltip,
                    FallbackSelfPlayer = selfFallback,
                    IncludeStopCasting = stopCast,
                    IncludeStartAttack = startAttack,
                    IncludeTrinkets = trinkets
                }
            };
        }

        public static string FormatSpellWithRank(string spell, string rank, MacroRankLocale locale)
        {
            string s = (spell ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(s)) return string.Empty;

            string r = (rank ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(r) || s.IndexOf('(') >= 0)
            {
                return s;
            }

            if (locale == MacroRankLocale.EnglishRank)
            {
                return string.Format("{0}(Rank {1})", s, r);
            }
            return string.Format("{0}(Уровень {1})", s, r);
        }

        private static string NormalizeModKey(string modKey)
        {
            string m = (modKey ?? string.Empty).Trim().ToLowerInvariant();
            if (m == "shift" || m == "alt" || m == "ctrl") return m;
            return string.Empty;
        }

        private static string FormatModDisplay(string modKey)
        {
            if (modKey == "shift") return "Shift";
            if (modKey == "alt") return "Alt";
            if (modKey == "ctrl") return "Ctrl";
            return modKey;
        }

        private static string BuildTargetChain(string modKey, MacroTargetType targetType, bool selfFallback)
        {
            string mp = string.IsNullOrEmpty(modKey) ? string.Empty : ("mod:" + modKey + ",");
            string mpSolo = string.IsNullOrEmpty(modKey) ? string.Empty : ("mod:" + modKey);

            if (targetType == MacroTargetType.FriendlyHelp)
            {
                return selfFallback
                    ? string.Format("[{0}@mouseover,help,nodead][{0}help,nodead][{0}@player]", mp)
                    : string.Format("[{0}@mouseover,help,nodead][{0}help,nodead]", mp);
            }
            if (targetType == MacroTargetType.EnemyHarm)
            {
                return string.Format("[{0}@mouseover,harm,nodead][{0}harm,nodead]", mp);
            }
            return string.Format("[{0}@mouseover,exists,nodead][{1}]", mp, mpSolo);
        }

        public static MacroBuildResult Build(MacroSpec spec)
        {
            if (spec == null) spec = new MacroSpec();

            string baseSpellRaw = (spec.BaseSpell ?? string.Empty).Trim();
            string baseRankRaw = (spec.BaseRank ?? string.Empty).Trim();
            string baseFormatted = FormatSpellWithRank(baseSpellRaw, baseRankRaw, spec.RankLocale);

            string mod1Key = NormalizeModKey(spec.Mod1Key);
            string mod1SpellRaw = (spec.Mod1Spell ?? string.Empty).Trim();
            string mod1RankRaw = (spec.Mod1Rank ?? string.Empty).Trim();
            bool hasMod1 = spec.Mode != MacroMode.MouseoverOnly &&
                           !string.IsNullOrEmpty(mod1Key) &&
                           (!string.IsNullOrEmpty(mod1SpellRaw) || !string.IsNullOrEmpty(mod1RankRaw));
            string mod1Formatted = hasMod1
                ? FormatSpellWithRank(!string.IsNullOrEmpty(mod1SpellRaw) ? mod1SpellRaw : baseSpellRaw, mod1RankRaw, spec.RankLocale)
                : string.Empty;

            string mod2Key = NormalizeModKey(spec.Mod2Key);
            string mod2SpellRaw = (spec.Mod2Spell ?? string.Empty).Trim();
            string mod2RankRaw = (spec.Mod2Rank ?? string.Empty).Trim();
            bool hasMod2 = spec.Mode != MacroMode.MouseoverOnly &&
                           !string.IsNullOrEmpty(mod2Key) &&
                           !string.Equals(mod2Key, mod1Key, StringComparison.OrdinalIgnoreCase) &&
                           (!string.IsNullOrEmpty(mod2SpellRaw) || !string.IsNullOrEmpty(mod2RankRaw));
            string mod2Formatted = hasMod2
                ? FormatSpellWithRank(!string.IsNullOrEmpty(mod2SpellRaw) ? mod2SpellRaw : baseSpellRaw, mod2RankRaw, spec.RankLocale)
                : string.Empty;

            var branches = new List<string>();

            if (spec.Mode == MacroMode.MouseoverOnly)
            {
                if (!string.IsNullOrEmpty(baseFormatted))
                {
                    branches.Add(BuildTargetChain(string.Empty, spec.TargetType, spec.FallbackSelfPlayer) + " " + baseFormatted);
                }
            }
            else if (spec.Mode == MacroMode.ModifierOnly)
            {
                if (!string.IsNullOrEmpty(mod1Formatted))
                {
                    branches.Add(string.Format("[mod:{0}] {1}", mod1Key, mod1Formatted));
                }
                if (!string.IsNullOrEmpty(mod2Formatted))
                {
                    branches.Add(string.Format("[mod:{0}] {1}", mod2Key, mod2Formatted));
                }
                if (!string.IsNullOrEmpty(baseFormatted))
                {
                    branches.Add(baseFormatted);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(mod1Formatted))
                {
                    branches.Add(BuildTargetChain(mod1Key, spec.TargetType, spec.FallbackSelfPlayer) + " " + mod1Formatted);
                }
                if (!string.IsNullOrEmpty(mod2Formatted))
                {
                    branches.Add(BuildTargetChain(mod2Key, spec.TargetType, spec.FallbackSelfPlayer) + " " + mod2Formatted);
                }
                if (!string.IsNullOrEmpty(baseFormatted))
                {
                    branches.Add(BuildTargetChain(string.Empty, spec.TargetType, spec.FallbackSelfPlayer) + " " + baseFormatted);
                }
            }

            if (branches.Count == 0)
            {
                return new MacroBuildResult
                {
                    MacroText = string.Empty,
                    CharCount = 0,
                    ExceedsWowLimit = false,
                    StatusHint = "Введите название хотя бы одной способности слева.",
                    ExplanationText = "Укажите способность слева (или выберите готовый пресет) — здесь появится пошаговый разбор, как макрос сработает в бою."
                };
            }

            var lines = new List<string>();
            if (spec.IncludeShowTooltip)
            {
                lines.Add("#showtooltip");
            }
            if (spec.IncludeStopCasting)
            {
                lines.Add("/stopcasting");
            }
            if (spec.IncludeTrinkets)
            {
                lines.Add("/use 13");
                lines.Add("/use 14");
            }
            lines.Add("/cast " + string.Join("; ", branches.ToArray()));
            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm)
            {
                lines.Add("/startattack");
            }

            string text = string.Join(Environment.NewLine, lines.ToArray());
            int len = text.Length;
            bool over = len > 255;

            string explanation = BuildScenarioExplanation(spec, baseFormatted, mod1Key, mod1Formatted, mod2Key, mod2Formatted);

            return new MacroBuildResult
            {
                MacroText = text,
                CharCount = len,
                ExceedsWowLimit = over,
                StatusHint = over
                    ? "Внимание: превышен стандартный лимит WoW в 255 символов!"
                    : "Макрос готов — укладывается в стандартный лимит 255 символов WoW.",
                ExplanationText = explanation
            };
        }

        private static string DescribeTargetResolution(MacroMode mode, MacroTargetType tt, bool selfFallback)
        {
            if (mode == MacroMode.ModifierOnly)
            {
                if (tt == MacroTargetType.FriendlyHelp) return "по выбранному союзнику (или на себя при авто-касте WoW).";
                if (tt == MacroTargetType.EnemyHarm) return "по выбранному врагу в таргете.";
                return "по вашей текущей цели.";
            }

            if (tt == MacroTargetType.FriendlyHelp)
            {
                return selfFallback
                    ? "1) живой союзник под курсором (без смены таргета) -> 2) иначе союзник в цели -> 3) если никого нет (или цель мертва/враг), скастуется на вас [@player]."
                    : "1) живой союзник под курсором (без смены таргета) -> 2) иначе союзник в цели. На себя автоматически не пойдёт.";
            }
            if (tt == MacroTargetType.EnemyHarm)
            {
                return "1) живой враг под курсором (без смены цели — удобно для сбития каста и контроля) -> 2) иначе враг в вашем таргете.";
            }
            return "1) любая живая цель под курсором -> 2) иначе ваша текущая цель.";
        }

        private static string BuildScenarioExplanation(
            MacroSpec spec,
            string baseFormatted,
            string mod1Key,
            string mod1Formatted,
            string mod2Key,
            string mod2Formatted)
        {
            var sb = new StringBuilder();
            string chainDesc = DescribeTargetResolution(spec.Mode, spec.TargetType, spec.FallbackSelfPlayer);

            if (spec.IncludeStopCasting)
            {
                sb.AppendLine("• Прерывание: мгновенно отменит текущий каст (/stopcasting), чтобы способность вылетела без задержки.");
            }
            if (spec.IncludeTrinkets)
            {
                sb.AppendLine("• Бурст: перед заклинанием попытается активировать оба аксессуара (слоты 13 и 14).");
            }

            if (!string.IsNullOrEmpty(baseFormatted))
            {
                sb.AppendLine(string.Format("• Обычное нажатие: «{0}» — {1}", baseFormatted, chainDesc));
            }
            else if (!string.IsNullOrEmpty(mod1Formatted) || !string.IsNullOrEmpty(mod2Formatted))
            {
                sb.AppendLine("• Обычное нажатие (без мода): ничего не произойдёт, пока не зажат модификатор.");
            }

            if (!string.IsNullOrEmpty(mod1Formatted))
            {
                sb.AppendLine(string.Format("• Зажат {0} + клик: «{1}» — {2}", FormatModDisplay(mod1Key), mod1Formatted, chainDesc));
            }
            if (!string.IsNullOrEmpty(mod2Formatted))
            {
                sb.AppendLine(string.Format("• Зажат {0} + клик: «{1}» — {2}", FormatModDisplay(mod2Key), mod2Formatted, chainDesc));
            }

            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm)
            {
                sb.AppendLine("• Автоатака: включит автоатаку (/startattack) по цели, даже если не хватит ресурса.");
            }
            if (spec.IncludeShowTooltip)
            {
                bool hasAnyMod = !string.IsNullOrEmpty(mod1Formatted) || !string.IsNullOrEmpty(mod2Formatted);
                sb.AppendLine(hasAnyMod
                    ? "• Иконка и тултип (#showtooltip): на панели покажет базовый спелл и автоматически сменится при зажатии Shift/Alt/Ctrl."
                    : "• Иконка и тултип (#showtooltip): автоматически подтянет значок и описание способности при выборе «?» в макросах.");
            }

            return sb.ToString().TrimEnd();
        }
    }

    public static class MacroFileStore
    {
        private static readonly Regex RxVerHeader = new Regex(
            @"^VER\s+3\s+([0-9a-fA-F]+)\s+""([^""]*)""\s+""([^""]*)""\s*$",
            RegexOptions.Compiled);

        private class MacroBlock
        {
            public string IdHex { get; set; }
            public string Name { get; set; }
            public string Icon { get; set; }
            public string Body { get; set; }
        }

        public static List<WowMacroTarget> DiscoverTargets(string wowDir)
        {
            var targets = new List<WowMacroTarget>();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir)) return targets;

            string accRoot = Path.Combine(Path.Combine(wowDir, "WTF"), "Account");
            if (!Directory.Exists(accRoot)) return targets;

            string[] accDirs = Directory.GetDirectories(accRoot);
            Array.Sort(accDirs, StringComparer.OrdinalIgnoreCase);

            for (int a = 0; a < accDirs.Length; a++)
            {
                string accName = Path.GetFileName(accDirs[a]);
                if (string.IsNullOrEmpty(accName) || accName.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                targets.Add(new WowMacroTarget
                {
                    DisplayName = string.Format("Аккаунт ({0})", accName),
                    CacheFilePath = Path.Combine(accDirs[a], "macros-cache.txt"),
                    IsCharacter = false
                });

                string[] subDirs = Directory.GetDirectories(accDirs[a]);
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase);
                for (int r = 0; r < subDirs.Length; r++)
                {
                    string realmName = Path.GetFileName(subDirs[r]);
                    if (string.IsNullOrEmpty(realmName) || realmName.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string[] charDirs = Directory.GetDirectories(subDirs[r]);
                    Array.Sort(charDirs, StringComparer.OrdinalIgnoreCase);
                    for (int c = 0; c < charDirs.Length; c++)
                    {
                        string charName = Path.GetFileName(charDirs[c]);
                        if (string.IsNullOrEmpty(charName)) continue;

                        string charMacroPath = Path.Combine(charDirs[c], "macros-cache.txt");
                        if (File.Exists(charMacroPath) || Directory.GetFiles(charDirs[c], "*.txt").Length > 0)
                        {
                            targets.Add(new WowMacroTarget
                            {
                                DisplayName = string.Format("Персонаж: {0} ({1})", charName, realmName),
                                CacheFilePath = charMacroPath,
                                IsCharacter = true
                            });
                        }
                    }
                }
            }

            return targets;
        }

        public static void SaveMacroToFile(
            string cacheFilePath,
            string macroName,
            string macroBody,
            bool isCharacterMacro,
            out bool updatedExisting,
            out string backupPath)
        {
            if (string.IsNullOrWhiteSpace(cacheFilePath))
            {
                throw new ArgumentException("Путь к macros-cache.txt не задан.");
            }

            string cleanName = (macroName ?? string.Empty).Replace("\"", "").Trim();
            if (string.IsNullOrEmpty(cleanName))
            {
                throw new ArgumentException("Введите название макроса (до 16 символов).");
            }
            if (cleanName.Length > 16)
            {
                cleanName = cleanName.Substring(0, 16);
            }

            string cleanBody = (macroBody ?? string.Empty).Replace("\r\n", "\n").Trim('\n');
            if (string.IsNullOrWhiteSpace(cleanBody))
            {
                throw new ArgumentException("Текст макроса пуст.");
            }
            if (cleanBody.Replace("\n", "\r\n").Length > 255 && cleanBody.Length > 255)
            {
                throw new InvalidOperationException("Длина макроса превышает 255 символов — сократите его перед записью в игру.");
            }

            var blocks = new List<MacroBlock>();
            backupPath = string.Empty;

            if (File.Exists(cacheFilePath))
            {
                backupPath = cacheFilePath + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                File.Copy(cacheFilePath, backupPath, true);
                blocks = ParseBlocks(File.ReadAllLines(cacheFilePath, Encoding.UTF8));
            }
            else
            {
                string parent = Path.GetDirectoryName(cacheFilePath);
                if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                {
                    Directory.CreateDirectory(parent);
                }
            }

            updatedExisting = false;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (string.Equals(blocks[i].Name, cleanName, StringComparison.OrdinalIgnoreCase))
                {
                    blocks[i].Icon = "INV_Misc_QuestionMark";
                    blocks[i].Body = cleanBody;
                    updatedExisting = true;
                    break;
                }
            }

            if (!updatedExisting)
            {
                int maxSlots = isCharacterMacro ? 18 : 120;
                if (blocks.Count >= maxSlots)
                {
                    throw new InvalidOperationException(string.Format(
                        "Слоты макросов заполнены ({0} из {1}). Удалите лишний макрос в игре.", blocks.Count, maxSlots));
                }

                string newIdHex = AllocateNextId(blocks, isCharacterMacro);
                blocks.Add(new MacroBlock
                {
                    IdHex = newIdHex,
                    Name = cleanName,
                    Icon = "INV_Misc_QuestionMark",
                    Body = cleanBody
                });
            }

            var sb = new StringBuilder();
            for (int i = 0; i < blocks.Count; i++)
            {
                MacroBlock b = blocks[i];
                sb.AppendFormat("VER 3 {0} \"{1}\" \"{2}\"\n", b.IdHex, b.Name, b.Icon);
                if (!string.IsNullOrEmpty(b.Body))
                {
                    sb.Append(b.Body).Append('\n');
                }
                sb.Append("END\n");
            }

            File.WriteAllText(cacheFilePath, sb.ToString(), new UTF8Encoding(false));
        }

        private static List<MacroBlock> ParseBlocks(string[] lines)
        {
            var list = new List<MacroBlock>();
            MacroBlock cur = null;
            var bodyLines = new List<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (cur == null)
                {
                    Match m = RxVerHeader.Match(line);
                    if (m.Success)
                    {
                        cur = new MacroBlock
                        {
                            IdHex = m.Groups[1].Value,
                            Name = m.Groups[2].Value,
                            Icon = m.Groups[3].Value
                        };
                        bodyLines.Clear();
                    }
                }
                else
                {
                    if (line.TrimEnd() == "END")
                    {
                        cur.Body = string.Join("\n", bodyLines.ToArray());
                        list.Add(cur);
                        cur = null;
                        bodyLines.Clear();
                    }
                    else
                    {
                        bodyLines.Add(line);
                    }
                }
            }

            return list;
        }

        private static string AllocateNextId(List<MacroBlock> existing, bool isCharacterMacro)
        {
            ulong baseNum = isCharacterMacro ? 0x0100000000000001UL : 0x0000000000000001UL;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < existing.Count; i++)
            {
                used.Add(existing[i].IdHex);
            }

            for (ulong offset = 0; offset < 256; offset++)
            {
                string cand = (baseNum + offset).ToString("x16");
                if (!used.Contains(cand)) return cand;
            }
            return (baseNum + (ulong)(existing.Count + 1)).ToString("x16");
        }
    }
}
