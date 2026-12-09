using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace WowAddonCleanerSuite
{
    public enum MacroMode
    {
        MouseoverOnly,
        ModifierOnly,
        MouseoverAndModifier,
        CastSequence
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

    public class SequenceStep
    {
        public string Spell { get; set; }
        public string Rank { get; set; }

        public SequenceStep()
        {
            Spell = string.Empty;
            Rank = string.Empty;
        }

        public SequenceStep(string spell, string rank)
        {
            Spell = spell ?? string.Empty;
            Rank = rank ?? string.Empty;
        }

        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Rank)
                ? Spell
                : string.Format("{0} (Ур. {1})", Spell, Rank);
        }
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

        // CastSequence options
        public List<SequenceStep> SequenceSteps { get; set; }
        public bool ResetOnTarget { get; set; }
        public bool ResetOnCombat { get; set; }
        public int ResetSeconds { get; set; }
        public string ResetModKey { get; set; }
        public bool SequenceUseMouseover { get; set; }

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
            SequenceSteps = new List<SequenceStep>();
            ResetOnTarget = true;
            ResetOnCombat = true;
            ResetSeconds = 0;
            ResetModKey = string.Empty;
            SequenceUseMouseover = false;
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

    public class ClassSpellEntry
    {
        public string Name { get; set; }
        public string IconName { get; set; }
        public string Category { get; set; }
        public MacroTargetType RecommendedTarget { get; set; }
        public Color FallbackColor { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", Category, Name);
        }
    }

    public class WowClassProfile
    {
        public string Name { get; set; }
        public string RolesText { get; set; }
        public string IconName { get; set; }
        public Color ClassColor { get; set; }
        public MacroTargetType DefaultTarget { get; set; }
        public List<ClassSpellEntry> Spells { get; set; }

        public WowClassProfile()
        {
            Spells = new List<ClassSpellEntry>();
        }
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

        private static readonly List<WowClassProfile> CachedProfiles = BuildAllClassProfiles();

        public static string[] GetClassNames()
        {
            return (string[])ClassOrder.Clone();
        }

        public static List<WowClassProfile> GetAllClassProfiles()
        {
            return new List<WowClassProfile>(CachedProfiles);
        }

        public static WowClassProfile GetClassProfile(string className)
        {
            for (int i = 0; i < CachedProfiles.Count; i++)
            {
                if (string.Equals(CachedProfiles[i].Name, className, StringComparison.OrdinalIgnoreCase))
                {
                    return CachedProfiles[i];
                }
            }
            return CachedProfiles[0];
        }

        private static ClassSpellEntry Spell(string name, string icon, string cat, MacroTargetType target, Color col)
        {
            return new ClassSpellEntry
            {
                Name = name,
                IconName = icon,
                Category = cat,
                RecommendedTarget = target,
                FallbackColor = col
            };
        }

        private static List<WowClassProfile> BuildAllClassProfiles()
        {
            var list = new List<WowClassProfile>();

            Color holy = Color.FromArgb(240, 198, 92);
            Color nat = Color.FromArgb(72, 186, 118);
            Color frost = Color.FromArgb(84, 178, 232);
            Color fire = Color.FromArgb(218, 92, 46);
            Color shad = Color.FromArgb(148, 98, 214);
            Color phys = Color.FromArgb(196, 148, 98);

            // 1. Paladin
            list.Add(new WowClassProfile
            {
                Name = "Паладин",
                RolesText = "Хил • Танк • ДД",
                IconName = "classicon_paladin",
                ClassColor = Color.FromArgb(244, 140, 186),
                DefaultTarget = MacroTargetType.FriendlyHelp,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Свет небес", "spell_holy_holybolt", "Хил", MacroTargetType.FriendlyHelp, holy),
                    Spell("Вспышка света", "spell_holy_flashheal", "Хил", MacroTargetType.FriendlyHelp, holy),
                    Spell("Шок небес", "spell_holy_searinglight", "Хил/Урон", MacroTargetType.AnyExists, holy),
                    Spell("Очищение", "spell_holy_purify", "Диспел", MacroTargetType.FriendlyHelp, holy),
                    Spell("Возложение рук", "spell_holy_layonhands", "Сейв", MacroTargetType.FriendlyHelp, holy),
                    Spell("Благословение защиты", "spell_holy_sealofprotection", "Сейв", MacroTargetType.FriendlyHelp, holy),
                    Spell("Благословение свободы", "spell_holy_sealofvalor", "Бафф", MacroTargetType.FriendlyHelp, holy),
                    Spell("Благословение жертвенности", "spell_holy_sealofsacrifice", "Сейв", MacroTargetType.FriendlyHelp, holy),
                    Spell("Божественное вмешательство", "spell_holy_divineintervention", "Сейв", MacroTargetType.FriendlyHelp, holy),
                    Spell("Божественный щит", "spell_holy_divineshield", "Сейв", MacroTargetType.FriendlyHelp, holy),
                    Spell("Молот правосудия", "spell_holy_sealofmight", "Контроль", MacroTargetType.EnemyHarm, holy),
                    Spell("Изгнание нежити", "spell_holy_turnundead", "Контроль", MacroTargetType.EnemyHarm, holy)
                }
            });

            // 2. Priest
            list.Add(new WowClassProfile
            {
                Name = "Жрец",
                RolesText = "Хил • Тьма ДД",
                IconName = "classicon_priest",
                ClassColor = Color.FromArgb(242, 242, 242),
                DefaultTarget = MacroTargetType.FriendlyHelp,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Великое исцеление", "spell_holy_greaterheal", "Хил", MacroTargetType.FriendlyHelp, holy),
                    Spell("Быстрое исцеление", "spell_holy_flashheal", "Хил", MacroTargetType.FriendlyHelp, holy),
                    Spell("Исцеление", "spell_holy_heal02", "Хил", MacroTargetType.FriendlyHelp, holy),
                    Spell("Обновление", "spell_holy_renew", "ХоТ", MacroTargetType.FriendlyHelp, holy),
                    Spell("Слово силы: Щит", "spell_holy_powerwordshield", "Щит", MacroTargetType.FriendlyHelp, holy),
                    Spell("Молитва исцеления", "spell_holy_prayerofhealing02", "Группа", MacroTargetType.FriendlyHelp, holy),
                    Spell("Рассеивание заклинаний", "spell_holy_dispelmagic", "Диспел", MacroTargetType.AnyExists, holy),
                    Spell("Устранение болезни", "spell_nature_nullifydisease", "Диспел", MacroTargetType.FriendlyHelp, nat),
                    Spell("Защита от страха", "spell_holy_excorcism", "Бафф", MacroTargetType.FriendlyHelp, holy),
                    Spell("Слово Тьмы: Боль", "spell_shadow_shadowwordpain", "ДоТ", MacroTargetType.EnemyHarm, shad),
                    Spell("Сковывание нежити", "spell_nature_slow", "Контроль", MacroTargetType.EnemyHarm, holy),
                    Spell("Ментальный крик", "spell_shadow_psychicscream", "Контроль", MacroTargetType.EnemyHarm, shad)
                }
            });

            // 3. Shaman
            list.Add(new WowClassProfile
            {
                Name = "Шаман",
                RolesText = "Хил • Стихии • Энх",
                IconName = "classicon_shaman",
                ClassColor = Color.FromArgb(62, 162, 245),
                DefaultTarget = MacroTargetType.FriendlyHelp,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Волна исцеления", "spell_nature_magicimmunity", "Хил", MacroTargetType.FriendlyHelp, nat),
                    Spell("Малая волна исцеления", "spell_nature_healingwavelesser", "Хил", MacroTargetType.FriendlyHelp, nat),
                    Spell("Цепное исцеление", "spell_nature_healingwavegreater", "Рейд-хил", MacroTargetType.FriendlyHelp, nat),
                    Spell("Земной шок", "spell_nature_earthshock", "Сбитие", MacroTargetType.EnemyHarm, nat),
                    Spell("Ледяной шок", "spell_frost_frostshock", "Контроль", MacroTargetType.EnemyHarm, frost),
                    Spell("Огненный шок", "spell_fire_flameshock", "ДоТ", MacroTargetType.EnemyHarm, fire),
                    Spell("Развеяние магии", "spell_nature_purge", "Диспел", MacroTargetType.EnemyHarm, nat),
                    Spell("Выведение яда", "spell_nature_nullifypoison", "Диспел", MacroTargetType.FriendlyHelp, nat),
                    Spell("Излечение болезни", "spell_nature_removedisease", "Диспел", MacroTargetType.FriendlyHelp, nat),
                    Spell("Молния", "spell_nature_lightning", "Урон", MacroTargetType.EnemyHarm, nat),
                    Spell("Тотем заземления", "spell_nature_groundingtotem", "Тотем", MacroTargetType.AnyExists, nat),
                    Spell("Тотем трепета", "spell_nature_tremortotem", "Тотем", MacroTargetType.AnyExists, nat)
                }
            });

            // 4. Druid
            list.Add(new WowClassProfile
            {
                Name = "Друид",
                RolesText = "Хил • Медведь • Кот • Сова",
                IconName = "classicon_druid",
                ClassColor = Color.FromArgb(255, 134, 34),
                DefaultTarget = MacroTargetType.FriendlyHelp,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Целительное прикосновение", "spell_nature_healingtouch", "Хил", MacroTargetType.FriendlyHelp, nat),
                    Spell("Омоложение", "spell_nature_rejuvenation", "ХоТ", MacroTargetType.FriendlyHelp, nat),
                    Spell("Восстановление", "spell_nature_resistnature", "Хил/ХоТ", MacroTargetType.FriendlyHelp, nat),
                    Spell("Быстрое восстановление", "inv_relics_idolofrejuvenation", "Сейв-хил", MacroTargetType.FriendlyHelp, nat),
                    Spell("Снятие проклятия", "spell_holy_removecurse", "Диспел", MacroTargetType.FriendlyHelp, nat),
                    Spell("Устранение яда", "spell_nature_nullifypoison_02", "Диспел", MacroTargetType.FriendlyHelp, nat),
                    Spell("Озарение", "spell_nature_lightning", "Мана", MacroTargetType.FriendlyHelp, nat),
                    Spell("Возрождение", "spell_nature_reincarnation", "БР", MacroTargetType.FriendlyHelp, nat),
                    Spell("Гнев деревьев", "spell_nature_stranglevines", "Контроль", MacroTargetType.EnemyHarm, nat),
                    Spell("Волшебный огонь", "spell_nature_faeriefire", "Дебафф", MacroTargetType.EnemyHarm, nat),
                    Spell("Лунный огонь", "spell_nature_starfall", "ДоТ", MacroTargetType.EnemyHarm, shad),
                    Spell("Спячка", "spell_nature_sleep", "Контроль", MacroTargetType.EnemyHarm, nat)
                }
            });

            // 5. Warrior
            list.Add(new WowClassProfile
            {
                Name = "Воин",
                RolesText = "Танк • Армс • Фури",
                IconName = "classicon_warrior",
                ClassColor = Color.FromArgb(198, 155, 109),
                DefaultTarget = MacroTargetType.EnemyHarm,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Провокация", "spell_nature_reincarnation", "Таунт", MacroTargetType.EnemyHarm, phys),
                    Spell("Дразнящий удар", "ability_warrior_punishingblow", "Таунт", MacroTargetType.EnemyHarm, phys),
                    Spell("Рывок", "ability_warrior_charge", "Мобильн.", MacroTargetType.EnemyHarm, phys),
                    Spell("Перехват", "ability_rogue_sprint", "Мобильн.", MacroTargetType.EnemyHarm, phys),
                    Spell("Удар героя", "ability_rogue_ambush", "Атака", MacroTargetType.EnemyHarm, phys),
                    Spell("Рассекающий удар", "ability_warrior_cleave", "АоЕ", MacroTargetType.EnemyHarm, phys),
                    Spell("Подрезать сухожилия", "ability_shockwave", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Мощный удар щитом", "ability_warrior_shieldbash", "Сбитие", MacroTargetType.EnemyHarm, phys),
                    Spell("Зуботычина", "inv_gauntlets_04", "Сбитие", MacroTargetType.EnemyHarm, phys),
                    Spell("Разоружение", "ability_warrior_disarm", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Казнь", "inv_sword_48", "Финиш", MacroTargetType.EnemyHarm, phys),
                    Spell("Глухая оборона", "ability_warrior_shieldwall", "Сейв", MacroTargetType.AnyExists, phys)
                }
            });

            // 6. Mage
            list.Add(new WowClassProfile
            {
                Name = "Маг",
                RolesText = "Лёд • Огонь • Тайная магия",
                IconName = "classicon_mage",
                ClassColor = Color.FromArgb(63, 199, 235),
                DefaultTarget = MacroTargetType.EnemyHarm,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Антимагия", "spell_frost_iceshock", "Сбитие", MacroTargetType.EnemyHarm, shad),
                    Spell("Превращение", "spell_nature_polymorph", "Контроль", MacroTargetType.EnemyHarm, frost),
                    Spell("Ледяная стрела", "spell_frost_frostbolt02", "Урон", MacroTargetType.EnemyHarm, frost),
                    Spell("Огненный шар", "spell_fire_flamebolt", "Урон", MacroTargetType.EnemyHarm, fire),
                    Spell("Огненный взрыв", "spell_fire_fireball", "Инстант", MacroTargetType.EnemyHarm, fire),
                    Spell("Снятие малого проклятия", "spell_nature_removecurse", "Диспел", MacroTargetType.FriendlyHelp, frost),
                    Spell("Ледяная глыба", "spell_frost_frost", "Сейв", MacroTargetType.AnyExists, frost),
                    Spell("Скачок", "spell_arcane_blink", "Мобильн.", MacroTargetType.AnyExists, frost),
                    Spell("Кольцо льда", "spell_frost_frostnova", "Контроль", MacroTargetType.EnemyHarm, frost),
                    Spell("Конус холода", "spell_frost_glacier", "АоЕ", MacroTargetType.EnemyHarm, frost),
                    Spell("Чародейские стрелы", "spell_nature_wispsplode", "Урон", MacroTargetType.EnemyHarm, frost),
                    Spell("Холодная хватка", "spell_frost_coldhearted", "КД", MacroTargetType.AnyExists, frost)
                }
            });

            // 7. Hunter
            list.Add(new WowClassProfile
            {
                Name = "Охотник",
                RolesText = "Стрельба • Повелитель зверей",
                IconName = "classicon_hunter",
                ClassColor = Color.FromArgb(170, 211, 114),
                DefaultTarget = MacroTargetType.EnemyHarm,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Метка охотника", "ability_hunter_snipershot", "Дебафф", MacroTargetType.EnemyHarm, nat),
                    Spell("Прицельный выстрел", "inv_spear_07", "Урон", MacroTargetType.EnemyHarm, phys),
                    Spell("Залп", "ability_upgrademoonglaive", "Урон", MacroTargetType.EnemyHarm, phys),
                    Spell("Чародейский выстрел", "ability_hunter_quickshot", "Инстант", MacroTargetType.EnemyHarm, shad),
                    Spell("Укус змеи", "ability_hunter_quickshot", "ДоТ", MacroTargetType.EnemyHarm, nat),
                    Spell("Контузящий выстрел", "spell_frost_stun", "Контроль", MacroTargetType.EnemyHarm, nat),
                    Spell("Дезориентирующий выстрел", "ability_golemstormbolt", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Усмиряющий выстрел", "spell_nature_drowsy", "Снятие", MacroTargetType.EnemyHarm, nat),
                    Spell("Притвориться мертвым", "ability_rogue_feigndeath", "Сейв", MacroTargetType.AnyExists, phys),
                    Spell("Быстрая стрельба", "ability_hunter_runningshot", "Бурст", MacroTargetType.AnyExists, phys),
                    Spell("Подрезать крылья", "ability_rogue_trip", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Отвлекающий выстрел", "ability_hunter_aimedshot", "Угроза", MacroTargetType.EnemyHarm, phys)
                }
            });

            // 8. Warlock
            list.Add(new WowClassProfile
            {
                Name = "Чернокнижник",
                RolesText = "Колдовство • Демон • Дестро",
                IconName = "classicon_warlock",
                ClassColor = Color.FromArgb(135, 136, 238),
                DefaultTarget = MacroTargetType.EnemyHarm,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Страх", "spell_shadow_possession", "Контроль", MacroTargetType.EnemyHarm, shad),
                    Spell("Лик смерти", "spell_shadow_deathcoil", "Контроль", MacroTargetType.EnemyHarm, shad),
                    Spell("Порча", "spell_shadow_abominationexplosion", "ДоТ", MacroTargetType.EnemyHarm, shad),
                    Spell("Проклятие агонии", "spell_shadow_curseofsargeras", "ДоТ", MacroTargetType.EnemyHarm, shad),
                    Spell("Проклятие стихий", "spell_shadow_chilltouch", "Дебафф", MacroTargetType.EnemyHarm, shad),
                    Spell("Проклятие косноязычия", "spell_shadow_curseoftounges", "Дебафф", MacroTargetType.EnemyHarm, shad),
                    Spell("Стрела Тьмы", "spell_shadow_shadowbolt", "Урон", MacroTargetType.EnemyHarm, shad),
                    Spell("Жертвенный огонь", "spell_fire_immolation", "ДоТ", MacroTargetType.EnemyHarm, fire),
                    Spell("Вытягивание жизни", "spell_shadow_requiem", "ДоТ", MacroTargetType.EnemyHarm, shad),
                    Spell("Изгнание", "spell_shadow_cripple", "Контроль", MacroTargetType.EnemyHarm, shad),
                    Spell("Вой ужаса", "spell_shadow_deathscream", "Контроль", MacroTargetType.EnemyHarm, shad),
                    Spell("Жизнеотвод", "spell_shadow_burningspirit", "Мана", MacroTargetType.AnyExists, shad)
                }
            });

            // 9. Rogue
            list.Add(new WowClassProfile
            {
                Name = "Разбойник",
                RolesText = "Ликвидация • Бой • Скрытность",
                IconName = "classicon_rogue",
                ClassColor = Color.FromArgb(255, 244, 104),
                DefaultTarget = MacroTargetType.EnemyHarm,
                Spells = new List<ClassSpellEntry>
                {
                    Spell("Пинок", "ability_kick", "Сбитие", MacroTargetType.EnemyHarm, phys),
                    Spell("Ослепление", "spell_shadow_mindsteal", "Контроль", MacroTargetType.EnemyHarm, shad),
                    Spell("Парализующий удар", "ability_gouge", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Ошеломление", "ability_sap", "Контроль", MacroTargetType.EnemyHarm, phys),
                    Spell("Коварный удар", "spell_shadow_ritualofsacrifice", "Атака", MacroTargetType.EnemyHarm, phys),
                    Spell("Удар в спину", "ability_backstab", "Атака", MacroTargetType.EnemyHarm, phys),
                    Spell("Потрошение", "ability_rogue_eviscerate", "Финиш", MacroTargetType.EnemyHarm, phys),
                    Spell("Удар по почкам", "ability_rogue_kidneyshot", "Стан", MacroTargetType.EnemyHarm, phys),
                    Spell("Исчезновение", "ability_vanish", "Сейв", MacroTargetType.AnyExists, shad),
                    Spell("Ускользание", "spell_shadow_shadowward", "Сейв", MacroTargetType.AnyExists, phys),
                    Spell("Спринт", "ability_rogue_sprint", "Мобильн.", MacroTargetType.AnyExists, phys),
                    Spell("Мясорубка", "ability_rogue_slicedice", "Бафф", MacroTargetType.AnyExists, phys)
                }
            });

            return list;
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
                list.Add(SeqPreset("Секвенс: Свет -> Вспышка", "ХилСекв", MacroTargetType.FriendlyHelp, true, true, true, 6, "", false, true, false,
                    new SequenceStep("Свет небес", ""), new SequenceStep("Вспышка света", ""), new SequenceStep("Шок небес", "")));
            }
            else if (c == "Жрец")
            {
                list.Add(Preset("Хил: макс / Shift ур.2", "Хил+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Великое исцеление", "", "Shift", "Исцеление", "2", "", "", "", true, true, false, false, false));
                list.Add(Preset("Обновление + Shift Щит", "ХотЩит", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Обновление", "", "Shift", "Слово силы: Щит", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Рассеивание маусовер", "Диспел", MacroMode.MouseoverAndModifier, MacroTargetType.AnyExists, "Рассеивание заклинаний", "", "Shift", "Устранение болезни", "", "", "", "", true, false, true, false, false));
                list.Add(SeqPreset("Секвенс: Щит -> Обновление", "ЩитХот", MacroTargetType.FriendlyHelp, true, true, true, 0, "", false, true, false,
                    new SequenceStep("Слово силы: Щит", ""), new SequenceStep("Обновление", "")));
            }
            else if (c == "Шаман")
            {
                list.Add(Preset("Цепнуха + Shift Малая", "Чейн+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Цепное исцеление", "", "Shift", "Малая волна исцеления", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Волна: макс / Shift ур.4", "Волна+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Волна исцеления", "", "Shift", "", "4", "", "", "", true, true, false, false, false));
                list.Add(Preset("Шок маусовер + стопкаст", "КикШок", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Земной шок", "1", "Shift", "Ледяной шок", "", "", "", "", true, false, true, false, false));
                list.Add(SeqPreset("Секвенс: Тотемы / Шоки", "ШокСекв", MacroTargetType.EnemyHarm, false, true, true, 6, "", false, false, false,
                    new SequenceStep("Огненный шок", ""), new SequenceStep("Земной шок", ""), new SequenceStep("Молния", "")));
            }
            else if (c == "Друид")
            {
                list.Add(Preset("Омолож + Shift Восст.", "Хот+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Омоложение", "", "Shift", "Восстановление", "", "", "", "", true, true, false, false, false));
                list.Add(Preset("Прикоснов: макс / Shift ур.4", "ХТ+", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Целительное прикосновение", "", "Shift", "", "4", "", "", "", true, true, false, false, false));
                list.Add(Preset("Снятие проклятия + Яд", "Диспел", MacroMode.MouseoverAndModifier, MacroTargetType.FriendlyHelp, "Снятие проклятия", "", "Shift", "Устранение яда", "", "", "", "", true, true, true, false, false));
                list.Add(SeqPreset("Секвенс: Омолож -> Восст.", "Хоты", MacroTargetType.FriendlyHelp, true, true, true, 0, "", false, true, false,
                    new SequenceStep("Омоложение", ""), new SequenceStep("Восстановление", ""), new SequenceStep("Быстрое восстановление", "")));
            }
            else if (c == "Воин")
            {
                list.Add(Preset("Провокация + Дразн. удар", "Таунт+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Провокация", "", "Shift", "Дразнящий удар", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Удар героя + Рассечение", "УГ+Клив", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Удар героя", "", "Shift", "Рассекающий удар", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Перехват / Рывок", "Чардж", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Рывок", "", "Shift", "Перехват", "", "", "", "", true, false, false, true, false));
                list.Add(SeqPreset("Секвенс: Рывок -> Сухожилия", "ОпенВар", MacroTargetType.EnemyHarm, false, true, true, 0, "", true, false, false,
                    new SequenceStep("Рывок", ""), new SequenceStep("Подрезать сухожилия", ""), new SequenceStep("Удар героя", "")));
            }
            else if (c == "Маг")
            {
                list.Add(Preset("Антимагия по маусоверу", "КС", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Антимагия", "", "Shift", "", "", "", "", "", true, false, true, false, false));
                list.Add(Preset("Овца по маусоверу", "Шип", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Превращение", "", "Shift", "", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Стрела: макс / Shift ур.1", "ФБ+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Ледяная стрела", "", "Shift", "", "1", "", "", "", true, false, false, false, false));
                list.Add(SeqPreset("Секвенс: Нова -> Конус -> Взрыв", "АоЕКомбо", MacroTargetType.EnemyHarm, false, true, true, 8, "", false, false, false,
                    new SequenceStep("Кольцо льда", ""), new SequenceStep("Конус холода", ""), new SequenceStep("Огненный взрыв", "")));
            }
            else if (c == "Охотник")
            {
                list.Add(Preset("Метка + Укус змеи", "Метка+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Метка охотника", "", "Shift", "Укус змеи", "", "", "", "", true, false, false, true, false));
                list.Add(Preset("Укус / Контузящий", "Контроль", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Контузящий выстрел", "", "Shift", "Дезориентирующий выстрел", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Залп + Прицельный (+тринк)", "Бурст", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Прицельный выстрел", "", "Shift", "Залп", "", "", "", "", true, false, false, true, true));
                list.Add(SeqPreset("Секвенс: Метка -> Укус -> Залп", "Ротация", MacroTargetType.EnemyHarm, false, true, true, 0, "", true, false, false,
                    new SequenceStep("Метка охотника", ""), new SequenceStep("Укус змеи", ""), new SequenceStep("Залп", "")));
            }
            else if (c == "Чернокнижник")
            {
                list.Add(Preset("Страх / Лик по маусоверу", "Фир", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Страх", "", "Shift", "Лик смерти", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Порча + Проклятие агонии", "Доты", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Порча", "", "Shift", "Проклятие агонии", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Стрела Тьмы + Изгнание", "ШБ+", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Стрела Тьмы", "", "Shift", "Изгнание", "", "", "", "", true, false, false, false, false));
                list.Add(SeqPreset("Секвенс: все ДоТы 1 кнопкой", "ДоТСерия", MacroTargetType.EnemyHarm, true, true, true, 12, "shift", false, false, false,
                    new SequenceStep("Порча", ""), new SequenceStep("Проклятие агонии", ""), new SequenceStep("Жертвенный огонь", ""), new SequenceStep("Вытягивание жизни", "")));
            }
            else // Разбойник
            {
                list.Add(Preset("Пинок по маусоверу", "Кик", MacroMode.MouseoverOnly, MacroTargetType.EnemyHarm, "Пинок", "", "Shift", "", "", "", "", "", true, false, true, true, false));
                list.Add(Preset("Ослепление + Парализ", "Блайнд", MacroMode.MouseoverAndModifier, MacroTargetType.EnemyHarm, "Ослепление", "", "Shift", "Парализующий удар", "", "", "", "", true, false, false, false, false));
                list.Add(Preset("Коварный удар + Потрош.", "Атака+", MacroMode.ModifierOnly, MacroTargetType.EnemyHarm, "Коварный удар", "", "Shift", "Потрошение", "", "", "", "", true, false, false, true, false));
                list.Add(SeqPreset("Секвенс: Коварный -> Потрош.", "Серия", MacroTargetType.EnemyHarm, false, true, true, 0, "", true, false, false,
                    new SequenceStep("Коварный удар", ""), new SequenceStep("Коварный удар", ""), new SequenceStep("Мясорубка", "")));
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

        private static ClassMacroPreset SeqPreset(
            string title, string macroName, MacroTargetType target,
            bool seqMouseover, bool resetTarget, bool resetCombat, int resetSec, string resetMod,
            bool startAttack, bool selfFallback, bool trinkets,
            params SequenceStep[] steps)
        {
            var stepList = new List<SequenceStep>();
            if (steps != null) stepList.AddRange(steps);
            return new ClassMacroPreset
            {
                Title = title,
                MacroName = macroName,
                Spec = new MacroSpec
                {
                    Mode = MacroMode.CastSequence,
                    TargetType = target,
                    RankLocale = MacroRankLocale.RussianUroven,
                    SequenceSteps = stepList,
                    SequenceUseMouseover = seqMouseover,
                    ResetOnTarget = resetTarget,
                    ResetOnCombat = resetCombat,
                    ResetSeconds = resetSec,
                    ResetModKey = resetMod,
                    IncludeShowTooltip = true,
                    FallbackSelfPlayer = selfFallback,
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

            if (spec.Mode == MacroMode.CastSequence)
            {
                return BuildCastSequence(spec);
            }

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
                if (!string.IsNullOrEmpty(mod1Formatted)) branches.Add(string.Format("[mod:{0}] {1}", mod1Key, mod1Formatted));
                if (!string.IsNullOrEmpty(mod2Formatted)) branches.Add(string.Format("[mod:{0}] {1}", mod2Key, mod2Formatted));
                if (!string.IsNullOrEmpty(baseFormatted)) branches.Add(baseFormatted);
            }
            else
            {
                if (!string.IsNullOrEmpty(mod1Formatted)) branches.Add(BuildTargetChain(mod1Key, spec.TargetType, spec.FallbackSelfPlayer) + " " + mod1Formatted);
                if (!string.IsNullOrEmpty(mod2Formatted)) branches.Add(BuildTargetChain(mod2Key, spec.TargetType, spec.FallbackSelfPlayer) + " " + mod2Formatted);
                if (!string.IsNullOrEmpty(baseFormatted)) branches.Add(BuildTargetChain(string.Empty, spec.TargetType, spec.FallbackSelfPlayer) + " " + baseFormatted);
            }

            if (branches.Count == 0)
            {
                return new MacroBuildResult
                {
                    MacroText = string.Empty,
                    CharCount = 0,
                    ExceedsWowLimit = false,
                    StatusHint = "Введите название хотя бы одной способности (или выберите из Книги слева).",
                    ExplanationText = "Кликните по заклинанию в Книге слева или выберите пресет — здесь появится пошаговый разбор поведения макроса."
                };
            }

            var lines = new List<string>();
            if (spec.IncludeShowTooltip) lines.Add("#showtooltip");
            if (spec.IncludeStopCasting) lines.Add("/stopcasting");
            if (spec.IncludeTrinkets)
            {
                lines.Add("/use 13");
                lines.Add("/use 14");
            }
            lines.Add("/cast " + string.Join("; ", branches.ToArray()));
            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm) lines.Add("/startattack");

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
                    : "Макрос готов — укладывается в стандартный лимит 255 символов WoW.",
                ExplanationText = BuildScenarioExplanation(spec, baseFormatted, mod1Key, mod1Formatted, mod2Key, mod2Formatted)
            };
        }

        private static MacroBuildResult BuildCastSequence(MacroSpec spec)
        {
            var formattedSteps = new List<string>();
            if (spec.SequenceSteps != null)
            {
                for (int i = 0; i < spec.SequenceSteps.Count; i++)
                {
                    SequenceStep st = spec.SequenceSteps[i];
                    if (st == null) continue;
                    string f = FormatSpellWithRank(st.Spell, st.Rank, spec.RankLocale);
                    if (!string.IsNullOrEmpty(f)) formattedSteps.Add(f);
                }
            }

            if (formattedSteps.Count == 0)
            {
                return new MacroBuildResult
                {
                    MacroText = string.Empty,
                    CharCount = 0,
                    ExceedsWowLimit = false,
                    StatusHint = "Добавьте заклинания в очередь кастсеквенса (кликом по Книге слева или кнопкой «+»).",
                    ExplanationText = "В режиме Кастсеквенс кнопка по очереди применяет шаги 1 -> 2 -> 3... Добавьте хотя бы 1 шаг."
                };
            }

            var resetParts = new List<string>();
            if (spec.ResetOnTarget) resetParts.Add("target");
            if (spec.ResetOnCombat) resetParts.Add("combat");
            if (spec.ResetSeconds > 0) resetParts.Add(spec.ResetSeconds.ToString(CultureInfo.InvariantCulture));
            string resetMod = NormalizeModKey(spec.ResetModKey);
            if (!string.IsNullOrEmpty(resetMod)) resetParts.Add(resetMod);

            var seqLine = new StringBuilder("/castsequence ");
            if (spec.SequenceUseMouseover)
            {
                seqLine.Append(BuildTargetChain(string.Empty, spec.TargetType, spec.FallbackSelfPlayer)).Append(' ');
            }
            if (resetParts.Count > 0)
            {
                seqLine.Append("reset=").Append(string.Join("/", resetParts.ToArray())).Append(' ');
            }
            seqLine.Append(string.Join(", ", formattedSteps.ToArray()));

            var lines = new List<string>();
            if (spec.IncludeShowTooltip) lines.Add("#showtooltip");
            if (spec.IncludeStopCasting) lines.Add("/stopcasting");
            if (spec.IncludeTrinkets)
            {
                lines.Add("/use 13");
                lines.Add("/use 14");
            }
            lines.Add(seqLine.ToString());
            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm) lines.Add("/startattack");

            string text = string.Join(Environment.NewLine, lines.ToArray());
            int len = text.Length;
            bool over = len > 255;

            var sbExp = new StringBuilder();
            if (spec.IncludeStopCasting) sbExp.AppendLine("• Прерывание: перед шагом отменит текущий каст (/stopcasting).");
            if (spec.IncludeTrinkets) sbExp.AppendLine("• Бурст: активирует оба тринкета (слоты 13 и 14).");

            var numbered = new List<string>();
            for (int i = 0; i < formattedSteps.Count; i++)
            {
                numbered.Add(string.Format("{0}) «{1}»", i + 1, formattedSteps[i]));
            }
            sbExp.AppendLine("• Очередь (1 клик = 1 шаг): " + string.Join(" -> ", numbered.ToArray()) + " -> затем цикл с 1-го шага.");

            var resetDesc = new List<string>();
            if (spec.ResetOnTarget) resetDesc.Add("смене цели");
            if (spec.ResetOnCombat) resetDesc.Add("выходе из боя");
            if (spec.ResetSeconds > 0) resetDesc.Add(string.Format("паузе {0} сек", spec.ResetSeconds));
            if (!string.IsNullOrEmpty(resetMod)) resetDesc.Add("зажатии " + FormatModDisplay(resetMod));

            sbExp.AppendLine(resetDesc.Count > 0
                ? "• Автосброс на 1-й шаг: при " + string.Join(", ", resetDesc.ToArray()) + "."
                : "• Сброс: только после прохождения всей цепочки до конца.");

            sbExp.AppendLine(spec.SequenceUseMouseover
                ? "• Цель: " + DescribeTargetResolution(MacroMode.MouseoverOnly, spec.TargetType, spec.FallbackSelfPlayer)
                : "• Цель: по выбранному таргету в игре.");

            if (spec.IncludeStartAttack && spec.TargetType == MacroTargetType.EnemyHarm)
            {
                sbExp.AppendLine("• Автоатака: включит автоатаку (/startattack) по цели.");
            }
            if (spec.IncludeShowTooltip)
            {
                sbExp.AppendLine("• Иконка (#showtooltip): автоматически меняет значок на СЛЕДУЮЩЕЕ заклинание в очереди.");
            }

            return new MacroBuildResult
            {
                MacroText = text,
                CharCount = len,
                ExceedsWowLimit = over,
                StatusHint = over
                    ? "Внимание: превышен стандартный лимит WoW в 255 символов!"
                    : "Кастсеквенс готов — укладывается в стандартный лимит 255 символов WoW.",
                ExplanationText = sbExp.ToString().TrimEnd()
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
                    ? "1) живой союзник под курсором (без смены таргета) -> 2) иначе союзник в цели -> 3) если никого нет, на вас [@player]."
                    : "1) живой союзник под курсором -> 2) иначе союзник в цели (на себя не кастуется).";
            }
            if (tt == MacroTargetType.EnemyHarm)
            {
                return "1) живой враг под курсором (без смены таргета) -> 2) иначе враг в вашем таргете.";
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
                sb.AppendLine("• Прерывание: мгновенно отменит текущий каст (/stopcasting), чтобы способность вылетела сразу.");
            }
            if (spec.IncludeTrinkets)
            {
                sb.AppendLine("• Бурст: перед заклинанием активирует оба тринкета (слоты 13 и 14).");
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
                sb.AppendLine("• Автоатака: включит автоатаку (/startattack) по цели.");
            }
            if (spec.IncludeShowTooltip)
            {
                bool hasAnyMod = !string.IsNullOrEmpty(mod1Formatted) || !string.IsNullOrEmpty(mod2Formatted);
                sb.AppendLine(hasAnyMod
                    ? "• Иконка (#showtooltip): покажет базовый спелл и автоматически сменится при зажатии Shift/Alt/Ctrl."
                    : "• Иконка (#showtooltip): автоматически подтянет значок и описание при выборе «?» в игре.");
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
