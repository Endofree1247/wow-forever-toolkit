using System;
using System.Collections.Generic;
using System.Text;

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
    }

    public static class MacroBuilder
    {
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
            bool hasMod1 = !string.IsNullOrEmpty(mod1Key) &&
                           (!string.IsNullOrEmpty(mod1SpellRaw) || !string.IsNullOrEmpty(mod1RankRaw));
            string mod1Formatted = hasMod1
                ? FormatSpellWithRank(!string.IsNullOrEmpty(mod1SpellRaw) ? mod1SpellRaw : baseSpellRaw, mod1RankRaw, spec.RankLocale)
                : string.Empty;

            string mod2Key = NormalizeModKey(spec.Mod2Key);
            string mod2SpellRaw = (spec.Mod2Spell ?? string.Empty).Trim();
            string mod2RankRaw = (spec.Mod2Rank ?? string.Empty).Trim();
            bool hasMod2 = !string.IsNullOrEmpty(mod2Key) &&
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
            else // MouseoverAndModifier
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
                    StatusHint = "Введите название хотя бы одной способности слева."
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
            lines.Add("/cast " + string.Join("; ", branches.ToArray()));
            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm)
            {
                lines.Add("/startattack");
            }

            string text = string.Join(Environment.NewLine, lines.ToArray());
            int len = text.Length;
            bool over = len > 255;

            return new MacroBuildResult
            {
                MacroText = text,
                CharCount = len,
                ExceedsWowLimit = over,
                StatusHint = over
                    ? "Внимание: превышен стандартный лимит WoW в 255 символов!"
                    : "Макрос готов — укладывается в стандартный лимит 255 символов WoW."
            };
        }
    }
}
