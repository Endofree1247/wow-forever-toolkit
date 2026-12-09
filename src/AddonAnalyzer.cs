using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WowAddonCleanerSuite
{
    public enum ConflictSeverity
    {
        ExactDuplicate = 0,
        DirectConflict = 1,
        FunctionalOverlap = 2,
        LocaleOrCleanup = 3
    }

    public class AddonInfo
    {
        public string FolderName { get; set; }
        public string FolderPath { get; set; }
        public long SizeBytes { get; set; }
        public int LuaFileCount { get; set; }
        public string Title { get; set; }
        public string Notes { get; set; }
        public string Author { get; set; }
        public string Version { get; set; }
        public string Category { get; set; }
        public string CurseId { get; set; }
        public string WagoId { get; set; }
        public List<string> RequiredDeps { get; set; }
        public List<string> OptionalDeps { get; set; }
        public HashSet<string> SlashCommands { get; set; }
        public HashSet<string> HookSurfaces { get; set; }
        public AddonInfo ParentAddon { get; set; }
        public List<AddonInfo> ChildModules { get; set; }
        public bool IsObsoleteStub { get; set; }
        public string ObsoleteReason { get; set; }
        public List<string> MissingDeps { get; set; }
        public bool MarkedForRemoval { get; set; }

        public AddonInfo()
        {
            RequiredDeps = new List<string>();
            OptionalDeps = new List<string>();
            SlashCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HookSurfaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ChildModules = new List<AddonInfo>();
            MissingDeps = new List<string>();
        }

        public long GetTotalSizeWithChildren()
        {
            long sum = SizeBytes;
            for (int i = 0; i < ChildModules.Count; i++)
            {
                sum += ChildModules[i].SizeBytes;
            }
            return sum;
        }
    }

    public class ConflictGroup
    {
        public string Id { get; set; }
        public ConflictSeverity Severity { get; set; }
        public string Title { get; set; }
        public string Reason { get; set; }
        public string CategoryKey { get; set; }
        public List<AddonInfo> Members { get; set; }
        public bool IsBilingualPack { get; set; }
        public string BilingualKeepSuffix { get; set; }

        public ConflictGroup()
        {
            Members = new List<AddonInfo>();
        }
    }

    public class BackupBatch
    {
        public string BatchDir { get; set; }
        public string BatchName { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> AddonFolders { get; set; }
        public long TotalBytes { get; set; }

        public BackupBatch()
        {
            AddonFolders = new List<string>();
        }
    }

    public static class AnalyzerEngine
    {
        private sealed class CuratedRule
        {
            public string Key { get; set; }
            public string Title { get; set; }
            public string Description { get; set; }
            public string[] FolderNames { get; set; }
            public string[] NotePatterns { get; set; }
        }

        private static readonly HashSet<string> SkippedLuaSubdirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "libs", "lib", "external", "externallibs", "locales", "locale"
        };

        private static readonly Regex RxSlashCmd = new Regex(@"SLASH_[A-Za-z0-9_]+\d*\s*=\s*[""'](/[^""'\s\r\n]+)[""']", RegexOptions.Compiled);
        private static readonly Regex RxGlowHook = new Regex(@"ActionButton_ShowOverlayGlow|ActionButton_HideOverlayGlow|LibButtonGlow|AutoCastShine", RegexOptions.Compiled);
        private static readonly Regex RxUnitHook = new Regex(@"(PlayerFrame|TargetFrame|CompactRaidFrame\w*)\s*(:HookScript|:SetPoint|:SetScale|:Hide)", RegexOptions.Compiled);
        private static readonly Regex RxPlateHook = new Regex(@"NAME_PLATE_UNIT_ADDED|C_NamePlate\.GetNamePlate", RegexOptions.Compiled);
        private static readonly Regex RxObjHook = new Regex(@"(ObjectiveTrackerFrame|QuestWatchFrame|WatchFrame)\s*(:HookScript|:SetPoint|:Hide)", RegexOptions.Compiled);
        private static readonly Regex RxBagHook = new Regex(@"hooksecurefunc\s*\(\s*[""']?(ToggleAllBags|OpenAllBags|ToggleBackpack|CloseAllBags)|ContainerFrame\d+[^\r\n]{0,80}HookScript", RegexOptions.Compiled);
        private static readonly Regex RxChatHook = new Regex(@"ChatFrame1\b|ChatFrame_AddMessageEventFilter", RegexOptions.Compiled);
        private static readonly Regex RxCharHook = new Regex(@"CharacterFrame\b|PaperDollFrame\b", RegexOptions.Compiled);
        private static readonly Regex RxTipHook = new Regex(@"GameTooltip\b|TooltipDataProcessor|OnTooltipSetItem", RegexOptions.Compiled);
        private static readonly Regex RxMapHook = new Regex(@"MinimapCluster|Minimap:", RegexOptions.Compiled);

        private static readonly string[] LocaleSuffixes = new string[]
        {
            "ruRU", "enUS", "enGB", "deDE", "frFR", "esES", "esMX", "koKR", "zhCN", "zhTW", "ptBR", "itIT"
        };

        private static readonly CuratedRule[] ExclusiveConflictRules = new CuratedRule[]
        {
            new CuratedRule
            {
                Key = "UnitFrames",
                Title = "Фреймы игрока и цели (Unit Frames)",
                Description = "Оба аддона полностью перерисовывают рамки портретов и здоровья (PlayerFrame/TargetFrame). При совместной работе перекрывают и ломают друг друга.",
                FolderNames = new string[] { "ElvUI", "BetterBlizzFrames", "ShadowedUnitFrames", "PitBull4", "ZPerl", "XPerl", "LunaUnitFrames", "Tukui", "EasyFrames" }
            },
            new CuratedRule
            {
                Key = "RaidFrames",
                Title = "Рейдовые/групповые фреймы (Raid & Party Frames)",
                Description = "Два разных движка рейдовых фреймов одновременно перехватывают отображение группы/рейда и клик-хилинг.",
                FolderNames = new string[] { "Cell", "Grid2", "VuhDo", "HealBot", "Aptecheka" }
            },
            new CuratedRule
            {
                Key = "Nameplates",
                Title = "Индикаторы здоровья над головами (Nameplates)",
                Description = "Конфликт на уровне C_NamePlate: два аддона одновременно пытаются стилизовать и перестраивать полоски здоровья над мобами и игроками.",
                FolderNames = new string[] { "Plater", "BetterBlizzPlates", "TidyPlates", "ThreatPlates", "Kui_Nameplates", "NeatPlates", "PlateBuffs" }
            },
            new CuratedRule
            {
                Key = "ActionBars",
                Title = "Панели команд (Action Bars)",
                Description = "Оба аддона перехватывают стандартные кнопки панелей команд (ActionButton1..12) и их раскладку.",
                FolderNames = new string[] { "Bartender4", "Dominos", "ElvUI", "Tukui", "Neuron", "ConsolePort" }
            },
            new CuratedRule
            {
                Key = "Bags",
                Title = "Менеджеры сумок и банка (Bags)",
                Description = "Два заменителя сумок перехватывают открытие инвентаря (ToggleAllBags) и конфликтуют друг с другом.",
                FolderNames = new string[] { "VoidBags", "Bagnon", "Baganator", "ArkInventory", "AdiBags", "BetterBags", "Combuctor", "LiteBag", "OneBag3" }
            },
            new CuratedRule
            {
                Key = "Minimap",
                Title = "Модификации миникарты (Minimap)",
                Description = "Два аддона одновременно управляют формой, рамкой и кнопками MinimapCluster.",
                FolderNames = new string[] { "SexyMap", "Chinchilla", "BasicMinimap", "Carbonite" }
            },
            new CuratedRule
            {
                Key = "Chat",
                Title = "Менеджеры чата (Chat)",
                Description = "Оба аддона модифицируют одни и те же фреймы и фильтры сообщений ChatFrame.",
                FolderNames = new string[] { "Prat-3.0", "Chatter", "Glass", "BasicChatMods" }
            },
            new CuratedRule
            {
                Key = "BossMods",
                Title = "Босс-моды и таймеры подземелий",
                Description = "DBM и BigWigs дублируют анонсы, полосы таймеров и звуковые предупреждения на боссах.",
                FolderNames = new string[] { "DBM-Core", "BigWigs" }
            },
            new CuratedRule
            {
                Key = "DamageMeters",
                Title = "Счётчики урона и лечения (Damage Meters)",
                Description = "Два счётчика боя одновременно парсят журнал боя (COMBAT_LOG_EVENT), нагружают CPU и дублируют окна статистики.",
                FolderNames = new string[] { "Details", "Recount", "Skada", "TinyDPS" }
            },
            new CuratedRule
            {
                Key = "AuctionHouse",
                Title = "Аддоны аукциона",
                Description = "Два крупных аукционных аддона конфликтуют за вкладки аукциона и сканирование цен.",
                FolderNames = new string[] { "Auctionator", "Auctioneer", "TradeSkillMaster", "TSM", "Aux-Addon" }
            },
            new CuratedRule
            {
                Key = "CooldownText",
                Title = "Таймеры перезарядки (КД текстом на иконках)",
                Description = "Оба аддона накладывают собственный счётчик секунд поверх иконок перезарядки, из-за чего цифры двоятся.",
                FolderNames = new string[] { "OmniCC", "tullaCC", "MinimalistCooldownEdge" }
            },
            new CuratedRule
            {
                Key = "Tooltips",
                Title = "Стилизация всплывающих подсказок (Tooltips)",
                Description = "Два аддона одновременно меняют оформление, позицию и наполнение GameTooltip.",
                FolderNames = new string[] { "TipTac", "TinyTooltip", "TinyTooltip-Reforged", "CowTip" }
            },
            new CuratedRule
            {
                Key = "VoiceoverEngines",
                Title = "Озвучка квестов и диалогов",
                Description = "Два разных движка озвучки одновременно запускают голос при открытии квестов и диалогов.",
                FolderNames = new string[] { "Spoken", "AI_VoiceOver" }
            }
        };

        private static readonly CuratedRule[] FunctionalOverlapRules = new CuratedRule[]
        {
            new CuratedRule
            {
                Key = "WaylaidCrates",
                Title = "Посылки с припасами (Waylaid Crates)",
                Description = "Выполняют одну и ту же задачу — оценивают стоимость заполнения посылок (Waylaid Crates) по аукциону/профессиям и добавляют данные в тултип.",
                FolderNames = new string[] { "CrateCostHelper", "WaylaidCrateHelper", "WaylaidHelper" },
                NotePatterns = new string[] { "waylaid crate", "waylaid supplies" }
            },
            new CuratedRule
            {
                Key = "GearBiSComparison",
                Title = "Сравнение экипировки, апгрейды и BiS",
                Description = "Похожая функция: оценивают экипировку, показывают процент улучшения или подсказки Best-in-Slot в тултипах, сумках и окне персонажа.",
                FolderNames = new string[] { "Pawn", "TankwerkGear", "ForeverLevelingBiS", "GearQuests", "AtlasBIStooltips" },
                NotePatterns = new string[] { "compare items", "compare gear", "best-in-slot", "next upgrade", "bis tooltip" }
            },
            new CuratedRule
            {
                Key = "ActionBarProcsGlow",
                Title = "Подсветка кнопок на панелях (проки и баффы)",
                Description = "Оба аддона подсвечивают кнопки на панелях команд при срабатывании проков, нехватке баффов или доступности заклинаний.",
                FolderNames = new string[] { "GlowingBars", "SpellActivationOverlay" },
                NotePatterns = new string[] { "lights up your action bars", "glow buttons" }
            },
            new CuratedRule
            {
                Key = "PaladinBlessingBuffs",
                Title = "Управление баффами/благословениями Паладина",
                Description = "Частичное пересечение: оба аддона помогают отслеживать и обновлять благословения/баффы Паладина (при желании можно оставить оба, если используются разные функции).",
                FolderNames = new string[] { "PallyPower", "PallyPulse", "SmartHeal" }
            },
            new CuratedRule
            {
                Key = "QuestTrackers",
                Title = "Трекер и список заданий (квесты)",
                Description = "Все эти аддоны дорабатывают трекер заданий, список квестов, цепочки или шансы дропа — проверьте, нужны ли все одновременно.",
                FolderNames = new string[] { "CompactQuests", "QuestListShortcut", "QuestDropRates", "QuestChainLite", "KalielsTracker", "MonkeyQuest", "ButterQuestTracker" }
            },
            new CuratedRule
            {
                Key = "LevelingGuides",
                Title = "Гайды прокачки и квест-помощники",
                Description = "Выполняют схожую задачу ведения по квестам и маршрутам прокачки.",
                FolderNames = new string[] { "RXPGuides", "Questie", "ZygorGuidesViewer", "Guidelime", "PfQuest" }
            },
            new CuratedRule
            {
                Key = "DungeonLootJournal",
                Title = "Справочник добычи и боссов подземелий",
                Description = "Оба аддона показывают боссов подземелий и список добычи с них.",
                FolderNames = new string[] { "AtlasLootClassic", "ForeverDungeonJournal", "Atlas" }
            },
            new CuratedRule
            {
                Key = "XpBar",
                Title = "Полоса опыта (XP Bar)",
                Description = "Два аддона замены стандартной полосы опыта.",
                FolderNames = new string[] { "ForeverXPbar", "LuxthosXP", "ClassicXPBar" }
            },
            new CuratedRule
            {
                Key = "RareScanners",
                Title = "Сканеры редких существ (рарников)",
                Description = "Дублируют оповещения о редких мобах на миникарте и экране.",
                FolderNames = new string[] { "RareScanner", "SilverDragon", "NPCScan" }
            },
            new CuratedRule
            {
                Key = "WorldMap",
                Title = "Улучшения карты мира и путевых точек",
                Description = "Выполняют схожую задачу — добавляют значки, маршруты и координаты на карту мира.",
                FolderNames = new string[] { "MapUtils", "Leatrix_Maps", "Mapster", "HandyNotes" }
            },
            new CuratedRule
            {
                Key = "CrowdControlDebuffs",
                Title = "Отображение важных дебаффов и контроля (CC)",
                Description = "Оба аддона выводят увеличенные иконки контроля и важных баффов/дебаффов на фреймах или у персонажа.",
                FolderNames = new string[] { "BigDebuffs", "LoseControl", "EnjoyLoseControl", "OmniAuras", "BiggerDebuffsForever" }
            }
        };

        private static readonly string[] ExclusiveHookSurfaces = new string[]
        {
            "ActionBarGlow", "Bags", "NamePlates", "UnitFrames", "ObjectiveTracker"
        };

        private static readonly Dictionary<string, string> HookLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "ActionBarGlow", "подсветка кнопок панелей (ShowOverlayGlow / LibButtonGlow)" },
            { "Bags", "перехват открытия/окон сумок (ToggleAllBags / ContainerFrame)" },
            { "NamePlates", "неймплейты (C_NamePlate / NAME_PLATE_UNIT_ADDED)" },
            { "UnitFrames", "рамки игрока/цели/рейда (PlayerFrame / TargetFrame)" },
            { "ObjectiveTracker", "трекер заданий (ObjectiveTracker / QuestWatch)" },
            { "Chat", "фреймы чата (ChatFrame)" },
            { "CharacterFrame", "окно персонажа (CharacterFrame)" },
            { "Tooltip", "подсказки (GameTooltip)" },
            { "Minimap", "миникарта (Minimap)" }
        };

        public static string NormalizeAddOnsDir(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            string clean = raw.Trim().Trim('"').TrimEnd('\\', '/');
            if (clean.Length == 2 && clean[1] == ':') clean += "\\";

            try
            {
                clean = Path.GetFullPath(clean).TrimEnd('\\');
            }
            catch
            {
                return raw.Trim();
            }

            if (!Directory.Exists(clean)) return clean;

            string folderName = Path.GetFileName(clean) ?? string.Empty;
            if (string.Equals(folderName, "AddOns", StringComparison.OrdinalIgnoreCase))
            {
                return clean;
            }

            if (string.Equals(folderName, "Interface", StringComparison.OrdinalIgnoreCase))
            {
                string ao = Path.Combine(clean, "AddOns");
                if (Directory.Exists(ao)) return ao;
            }

            string directAo = Path.Combine(clean, "Interface\\AddOns");
            if (Directory.Exists(directAo)) return directAo;

            string[] subClients = new string[] { "_forever_", "_classic_", "_classic_era_", "_anniversary_", "_retail_" };
            for (int i = 0; i < subClients.Length; i++)
            {
                string candidate = Path.Combine(clean, subClients[i] + "\\Interface\\AddOns");
                if (Directory.Exists(candidate)) return candidate;
            }

            return clean;
        }

        public static List<string> DetectWowAddOnsDirs()
        {
            var rawRoots = new List<string>();

            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string pname = procs[i].ProcessName ?? string.Empty;
                        if (pname.StartsWith("Wow", StringComparison.OrdinalIgnoreCase))
                        {
                            ProcessModule mod = procs[i].MainModule;
                            if (mod != null && !string.IsNullOrEmpty(mod.FileName))
                            {
                                string dir = Path.GetDirectoryName(mod.FileName);
                                if (!string.IsNullOrEmpty(dir)) rawRoots.Add(dir);
                            }
                        }
                    }
                    catch { }
                    finally
                    {
                        procs[i].Dispose();
                    }
                }
            }
            catch { }

            RegistryKey[] hives = new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser };
            string[] uninstallRoots = new string[]
            {
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            for (int h = 0; h < hives.Length; h++)
            {
                for (int r = 0; r < uninstallRoots.Length; r++)
                {
                    try
                    {
                        using (RegistryKey rk = hives[h].OpenSubKey(uninstallRoots[r]))
                        {
                            if (rk == null) continue;
                            string[] subNames = rk.GetSubKeyNames();
                            for (int s = 0; s < subNames.Length; s++)
                            {
                                try
                                {
                                    using (RegistryKey sub = rk.OpenSubKey(subNames[s]))
                                    {
                                        if (sub == null) continue;
                                        string disp = sub.GetValue("DisplayName") as string ?? string.Empty;
                                        string loc = sub.GetValue("InstallLocation") as string ?? string.Empty;
                                        if (loc.Length > 0 &&
                                            (disp.IndexOf("World of Warcraft", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                             loc.IndexOf("World of Warcraft", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                             loc.IndexOf("forever", StringComparison.OrdinalIgnoreCase) >= 0))
                                        {
                                            rawRoots.Add(loc);
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }

            string[] subVariants = new string[] { "_forever_", "_classic_", "_classic_era_", "_anniversary_", "_retail_", "" };
            string[] wowBaseNames = new string[]
            {
                @"World of Warcraft",
                @"Games\World of Warcraft",
                @"Game\World of Warcraft",
                @"WoW",
                @"Blizzard\World of Warcraft",
                @"Program Files (x86)\World of Warcraft",
                @"Program Files\World of Warcraft",
                @"WoW Forever"
            };

            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                for (int d = 0; d < drives.Length; d++)
                {
                    if (!drives[d].IsReady || drives[d].DriveType != DriveType.Fixed) continue;
                    string root = drives[d].RootDirectory.FullName;
                    for (int b = 0; b < wowBaseNames.Length; b++)
                    {
                        string baseDir = Path.Combine(root, wowBaseNames[b]);
                        for (int v = 0; v < subVariants.Length; v++)
                        {
                            string candidate = string.IsNullOrEmpty(subVariants[v])
                                ? baseDir
                                : Path.Combine(baseDir, subVariants[v]);
                            rawRoots.Add(candidate);
                        }
                    }
                }
            }
            catch { }

            var results = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < rawRoots.Count; i++)
            {
                string ao = NormalizeAddOnsDir(rawRoots[i]);
                if (!string.IsNullOrEmpty(ao) &&
                    string.Equals(Path.GetFileName(ao), "AddOns", StringComparison.OrdinalIgnoreCase) &&
                    Directory.Exists(ao) &&
                    seen.Add(ao))
                {
                    results.Add(ao);
                }
            }

            return results;
        }

        public static List<AddonInfo> ScanAddOns(string addOnsDir)
        {
            return ScanAddOns(addOnsDir, null);
        }

        public static List<AddonInfo> ScanAddOns(string addOnsDir, Action<int, int, string> onProgress)
        {
            var addons = new List<AddonInfo>();
            if (string.IsNullOrWhiteSpace(addOnsDir) || !Directory.Exists(addOnsDir))
            {
                return addons;
            }

            string[] dirs = Directory.GetDirectories(addOnsDir);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);

            var validDirs = new List<string>(dirs.Length);
            for (int i = 0; i < dirs.Length; i++)
            {
                string folderName = Path.GetFileName(dirs[i]);
                if (string.IsNullOrEmpty(folderName) ||
                    folderName.StartsWith(".") ||
                    folderName.StartsWith("_") ||
                    folderName.StartsWith("Blizzard_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                validDirs.Add(dirs[i]);
            }

            int total = validDirs.Count;
            for (int i = 0; i < total; i++)
            {
                string dir = validDirs[i];
                string folderName = Path.GetFileName(dir);
                if (onProgress != null) onProgress(i + 1, total, folderName);

                string tocPath = FindBestToc(dir, folderName);
                var info = new AddonInfo
                {
                    FolderName = folderName,
                    FolderPath = dir,
                    Title = folderName,
                    Notes = string.Empty,
                    Author = string.Empty,
                    Version = string.Empty,
                    Category = string.Empty,
                    CurseId = string.Empty,
                    WagoId = string.Empty
                };

                if (!string.IsNullOrEmpty(tocPath))
                {
                    ParseTocFile(tocPath, info);
                }

                ScanFolderStatsAndLua(dir, info);
                addons.Add(info);
            }

            LinkParentsAndDependencies(addons);
            return addons;
        }

        private static string FindBestToc(string dir, string folderName)
        {
            string[] candidates = new string[]
            {
                Path.Combine(dir, folderName + ".toc"),
                Path.Combine(dir, folderName + "_Vanilla.toc"),
                Path.Combine(dir, folderName + "_TBC.toc"),
                Path.Combine(dir, folderName + "_Mainline.toc")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) return candidates[i];
            }

            string[] anyTocs = Directory.GetFiles(dir, "*.toc", SearchOption.TopDirectoryOnly);
            return anyTocs.Length > 0 ? anyTocs[0] : null;
        }

        private static string CleanWowText(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            string s = Regex.Replace(input, @"\|c[0-9a-fA-F]{8}", string.Empty);
            s = s.Replace("|r", string.Empty);
            s = Regex.Replace(s, @"\|T[^|]*\|t", string.Empty);
            s = s.Replace("|n", " ");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            return s;
        }

        private static void ParseTocFile(string tocPath, AddonInfo info)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(tocPath, Encoding.UTF8);
            }
            catch
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line) || !line.StartsWith("##")) continue;

                Match m = Regex.Match(line, @"^##\s*([^:]+):\s*(.*)$");
                if (!m.Success) continue;

                string key = m.Groups[1].Value.Trim();
                string val = CleanWowText(m.Groups[2].Value.Trim());

                if (key.Equals("Title", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(val)) info.Title = val;
                }
                else if (key.Equals("Notes", StringComparison.OrdinalIgnoreCase))
                {
                    info.Notes = val;
                    if (Regex.IsMatch(val, @"never loads|can be safely deleted|now part of|deprecated|replaced by|obsolete", RegexOptions.IgnoreCase))
                    {
                        info.IsObsoleteStub = true;
                        info.ObsoleteReason = "Заметка в .toc указывает, что папка устарела / не загружается / включена в другой аддон.";
                    }
                }
                else if (key.Equals("Author", StringComparison.OrdinalIgnoreCase))
                {
                    info.Author = val;
                }
                else if (key.Equals("Version", StringComparison.OrdinalIgnoreCase))
                {
                    info.Version = val;
                }
                else if (key.Equals("X-Category", StringComparison.OrdinalIgnoreCase))
                {
                    info.Category = val;
                }
                else if (key.Equals("X-Curse-Project-ID", StringComparison.OrdinalIgnoreCase))
                {
                    info.CurseId = val;
                }
                else if (key.Equals("X-Wago-ID", StringComparison.OrdinalIgnoreCase))
                {
                    info.WagoId = val;
                }
                else if (key.Equals("Dependencies", StringComparison.OrdinalIgnoreCase) ||
                         key.Equals("RequiredDeps", StringComparison.OrdinalIgnoreCase))
                {
                    AddCommaSeparatedDeps(val, info.RequiredDeps);
                }
                else if (key.Equals("OptionalDeps", StringComparison.OrdinalIgnoreCase))
                {
                    AddCommaSeparatedDeps(val, info.OptionalDeps);
                }
            }
        }

        private static void AddCommaSeparatedDeps(string val, List<string> target)
        {
            if (string.IsNullOrEmpty(val)) return;
            string[] parts = val.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string dep = parts[i].Trim();
                if (!string.IsNullOrEmpty(dep) && !target.Contains(dep, StringComparer.OrdinalIgnoreCase))
                {
                    target.Add(dep);
                }
            }
        }

        private static void ScanFolderStatsAndLua(string folderPath, AddonInfo info)
        {
            long totalSize = 0;
            int luaCount = 0;

            var stack = new Stack<string>();
            stack.Push(folderPath);

            while (stack.Count > 0)
            {
                string cur = stack.Pop();
                bool isLibDir = false;
                if (!string.Equals(cur, folderPath, StringComparison.OrdinalIgnoreCase))
                {
                    string rel = cur.Substring(folderPath.Length).TrimStart('\\');
                    string[] segs = rel.Split('\\');
                    for (int s = 0; s < segs.Length; s++)
                    {
                        if (SkippedLuaSubdirs.Contains(segs[s]))
                        {
                            isLibDir = true;
                            break;
                        }
                    }
                }

                try
                {
                    var di = new DirectoryInfo(cur);
                    foreach (FileInfo fi in di.EnumerateFiles())
                    {
                        totalSize += fi.Length;

                        if (!isLibDir && fi.Name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
                        {
                            luaCount++;
                            InspectLuaFile(fi.FullName, fi.Length, info);
                        }
                    }

                    foreach (DirectoryInfo sub in di.EnumerateDirectories())
                    {
                        stack.Push(sub.FullName);
                    }
                }
                catch { }
            }

            info.SizeBytes = totalSize;
            info.LuaFileCount = luaCount;
        }

        private static void InspectLuaFile(string luaPath, long len, AddonInfo info)
        {
            try
            {
                if (len <= 0 || len > 1024 * 1024) return;

                string text;
                int maxBytes = 512 * 1024;
                if (len > maxBytes)
                {
                    using (var fs = new FileStream(luaPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        byte[] buf = new byte[maxBytes];
                        int read = fs.Read(buf, 0, maxBytes);
                        text = Encoding.UTF8.GetString(buf, 0, read);
                    }
                }
                else
                {
                    text = File.ReadAllText(luaPath, Encoding.UTF8);
                }

                if (text.IndexOf("SLASH_", StringComparison.Ordinal) >= 0)
                {
                    MatchCollection slashMatches = RxSlashCmd.Matches(text);
                    for (int i = 0; i < slashMatches.Count; i++)
                    {
                        string cmd = slashMatches[i].Groups[1].Value.Trim().ToLowerInvariant();
                        if (cmd.Length >= 2)
                        {
                            info.SlashCommands.Add(cmd);
                        }
                    }
                }

                if (!info.HookSurfaces.Contains("ActionBarGlow") && RxGlowHook.IsMatch(text))
                    info.HookSurfaces.Add("ActionBarGlow");
                if (!info.HookSurfaces.Contains("UnitFrames") && text.IndexOf("Frame", StringComparison.Ordinal) >= 0 && RxUnitHook.IsMatch(text))
                    info.HookSurfaces.Add("UnitFrames");
                if (!info.HookSurfaces.Contains("NamePlates") && text.IndexOf("Plate", StringComparison.OrdinalIgnoreCase) >= 0 && RxPlateHook.IsMatch(text))
                    info.HookSurfaces.Add("NamePlates");
                if (!info.HookSurfaces.Contains("ObjectiveTracker") && text.IndexOf("Frame", StringComparison.Ordinal) >= 0 && RxObjHook.IsMatch(text))
                    info.HookSurfaces.Add("ObjectiveTracker");
                if (!info.HookSurfaces.Contains("Bags") && (text.IndexOf("Bags", StringComparison.Ordinal) >= 0 || text.IndexOf("ContainerFrame", StringComparison.Ordinal) >= 0) && RxBagHook.IsMatch(text))
                    info.HookSurfaces.Add("Bags");
                if (!info.HookSurfaces.Contains("Chat") && text.IndexOf("ChatFrame", StringComparison.Ordinal) >= 0 && RxChatHook.IsMatch(text))
                    info.HookSurfaces.Add("Chat");
                if (!info.HookSurfaces.Contains("CharacterFrame") && (text.IndexOf("CharacterFrame", StringComparison.Ordinal) >= 0 || text.IndexOf("PaperDollFrame", StringComparison.Ordinal) >= 0) && RxCharHook.IsMatch(text))
                    info.HookSurfaces.Add("CharacterFrame");
                if (!info.HookSurfaces.Contains("Tooltip") && (text.IndexOf("Tooltip", StringComparison.Ordinal) >= 0) && RxTipHook.IsMatch(text))
                    info.HookSurfaces.Add("Tooltip");
                if (!info.HookSurfaces.Contains("Minimap") && text.IndexOf("Minimap", StringComparison.Ordinal) >= 0 && RxMapHook.IsMatch(text))
                    info.HookSurfaces.Add("Minimap");
            }
            catch { }
        }

        private static void LinkParentsAndDependencies(List<AddonInfo> addons)
        {
            var byFolder = new Dictionary<string, AddonInfo>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < addons.Count; i++)
            {
                byFolder[addons[i].FolderName] = addons[i];
            }

            for (int i = 0; i < addons.Count; i++)
            {
                AddonInfo a = addons[i];
                for (int d = 0; d < a.RequiredDeps.Count; d++)
                {
                    string dep = a.RequiredDeps[d];
                    if (dep.StartsWith("Blizzard_", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!byFolder.ContainsKey(dep))
                    {
                        a.MissingDeps.Add(dep);
                    }
                }
            }

            var independentPlugins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "AtlasBIStooltips"
            };

            for (int i = 0; i < addons.Count; i++)
            {
                AddonInfo child = addons[i];
                if (independentPlugins.Contains(child.FolderName)) continue;

                if (StripLocaleSuffixOnly(child.FolderName) != null) continue;

                bool isSpokenAudioPack = child.FolderName.StartsWith("Spoken", StringComparison.OrdinalIgnoreCase) &&
                                         child.FolderName.IndexOf("Audio", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isSpokenAudioPack) continue;

                AddonInfo parent = null;
                string childNormBase = NormalizeFolderBase(child.FolderName);

                for (int p = 0; p < addons.Count; p++)
                {
                    AddonInfo cand = addons[p];
                    if (object.ReferenceEquals(cand, child)) continue;
                    if (string.Equals(childNormBase, NormalizeFolderBase(cand.FolderName), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (child.FolderName.StartsWith(cand.FolderName + "_", StringComparison.OrdinalIgnoreCase) ||
                        child.FolderName.StartsWith(cand.FolderName + "-", StringComparison.OrdinalIgnoreCase))
                    {
                        if (parent == null || cand.FolderName.Length > parent.FolderName.Length)
                        {
                            parent = cand;
                        }
                    }
                }

                if (parent == null && child.RequiredDeps.Count == 1)
                {
                    AddonInfo depAddon;
                    if (byFolder.TryGetValue(child.RequiredDeps[0], out depAddon) && !object.ReferenceEquals(depAddon, child))
                    {
                        parent = depAddon;
                    }
                }

                if (parent != null)
                {
                    child.ParentAddon = parent;
                }
            }

            for (int i = 0; i < addons.Count; i++)
            {
                AddonInfo a = addons[i];
                if (a.ParentAddon == null) continue;
                AddonInfo root = a.ParentAddon;
                int guard = 0;
                while (root.ParentAddon != null && guard < 10)
                {
                    root = root.ParentAddon;
                    guard++;
                }
                a.ParentAddon = root;
                if (!root.ChildModules.Contains(a))
                {
                    root.ChildModules.Add(a);
                }
            }
        }

        public static List<ConflictGroup> AnalyzeConflicts(List<AddonInfo> allAddons)
        {
            var groups = new List<ConflictGroup>();
            var topLevel = allAddons.Where(a => a.ParentAddon == null).ToList();
            var exactOrConflictPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Tier A: Exact Duplicates
            var byBaseName = new Dictionary<string, List<AddonInfo>>(StringComparer.OrdinalIgnoreCase);
            var byCurseId = new Dictionary<string, List<AddonInfo>>(StringComparer.OrdinalIgnoreCase);
            var byTitle = new Dictionary<string, List<AddonInfo>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < topLevel.Count; i++)
            {
                AddonInfo a = topLevel[i];
                AddToBucket(byBaseName, NormalizeFolderBase(a.FolderName), a);
                if (!string.IsNullOrEmpty(a.CurseId)) AddToBucket(byCurseId, a.CurseId, a);
                string normTitle = NormalizeTitle(a.Title);
                if (normTitle.Length >= 3) AddToBucket(byTitle, normTitle, a);
            }

            var exactClusters = MergeOverlappingClusters(new[] { byBaseName, byCurseId, byTitle });
            for (int i = 0; i < exactClusters.Count; i++)
            {
                List<AddonInfo> cl = exactClusters[i];
                if (cl.Count < 2) continue;

                groups.Add(new ConflictGroup
                {
                    Id = "EXACT_" + i,
                    Severity = ConflictSeverity.ExactDuplicate,
                    Title = string.Format("Точный дубль: {0}", cl[0].Title),
                    Reason = "Найдены две (или более) копии одного и того же аддона (совпадает базовое имя папки, Title или Curse ID). Оставьте одну актуальную версию.",
                    CategoryKey = "ExactDuplicate",
                    Members = cl
                });
                MarkPairSet(exactOrConflictPairs, cl);
            }

            // Tier B1: Slash command buckets
            var slashBuckets = new Dictionary<string, List<AddonInfo>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < topLevel.Count; i++)
            {
                foreach (string cmd in topLevel[i].SlashCommands)
                {
                    AddToBucket(slashBuckets, cmd, topLevel[i]);
                }
            }

            var slashPairsToCmds = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, List<AddonInfo>> kv in slashBuckets)
            {
                if (kv.Value.Count < 2) continue;
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    for (int j = i + 1; j < kv.Value.Count; j++)
                    {
                        string pk = PairKey(kv.Value[i], kv.Value[j]);
                        List<string> cmdList;
                        if (!slashPairsToCmds.TryGetValue(pk, out cmdList))
                        {
                            cmdList = new List<string>();
                            slashPairsToCmds[pk] = cmdList;
                        }
                        if (!cmdList.Contains(kv.Key)) cmdList.Add(kv.Key);
                    }
                }
            }

            // Tier B2: Exclusive UI categories
            for (int r = 0; r < ExclusiveConflictRules.Length; r++)
            {
                CuratedRule rule = ExclusiveConflictRules[r];
                var matched = new List<AddonInfo>();
                for (int i = 0; i < topLevel.Count; i++)
                {
                    if (MatchesRule(topLevel[i], rule)) matched.Add(topLevel[i]);
                }

                if (matched.Count >= 2)
                {
                    string extra = CollectSharedSlashNote(matched, slashPairsToCmds);
                    groups.Add(new ConflictGroup
                    {
                        Id = "CONF_" + rule.Key,
                        Severity = ConflictSeverity.DirectConflict,
                        Title = rule.Title,
                        Reason = rule.Description + (extra.Length > 0 ? " Коллизия команд чата: " + extra + "." : string.Empty),
                        CategoryKey = rule.Key,
                        Members = matched
                    });
                    MarkPairSet(exactOrConflictPairs, matched);
                }
            }

            // Tier C (+ slash promotion): Functional overlaps
            for (int r = 0; r < FunctionalOverlapRules.Length; r++)
            {
                CuratedRule rule = FunctionalOverlapRules[r];
                var matched = new List<AddonInfo>();
                for (int i = 0; i < topLevel.Count; i++)
                {
                    if (MatchesRule(topLevel[i], rule)) matched.Add(topLevel[i]);
                }

                if (matched.Count >= 2)
                {
                    if (AreAllPairsCovered(matched, exactOrConflictPairs)) continue;

                    string sharedCmds = CollectSharedSlashNote(matched, slashPairsToCmds);
                    bool hasSlashConflict = sharedCmds.Length > 0;
                    ConflictSeverity sev = hasSlashConflict ? ConflictSeverity.DirectConflict : ConflictSeverity.FunctionalOverlap;
                    string reason = rule.Description;
                    if (hasSlashConflict)
                    {
                        reason += string.Format(" Плюс прямой конфликт слэш-команды {0} (вызов команды перехватывается последним загруженным аддоном).", sharedCmds);
                    }

                    groups.Add(new ConflictGroup
                    {
                        Id = (hasSlashConflict ? "SLASHFUNC_" : "FUNC_") + rule.Key,
                        Severity = sev,
                        Title = rule.Title,
                        Reason = reason,
                        CategoryKey = rule.Key,
                        Members = matched
                    });
                    MarkPairSet(exactOrConflictPairs, matched);
                }
            }

            // Any remaining uncovered slash collisions
            var slashClusterDone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, List<AddonInfo>> kv in slashBuckets)
            {
                if (kv.Value.Count < 2) continue;
                if (AreAllPairsCovered(kv.Value, exactOrConflictPairs)) continue;
                string keySig = string.Join("|", kv.Value.Select(a => a.FolderName).OrderBy(s => s).ToArray());
                if (!slashClusterDone.Add(keySig)) continue;

                string cmds = CollectSharedSlashNote(kv.Value, slashPairsToCmds);
                groups.Add(new ConflictGroup
                {
                    Id = "SLASH_" + kv.Key.TrimStart('/'),
                    Severity = ConflictSeverity.DirectConflict,
                    Title = string.Format("Конфликт слэш-команды {0}", cmds.Length > 0 ? cmds : kv.Key),
                    Reason = string.Format("Несколько аддонов регистрируют одинаковую команду {0} в чате WoW — работать будет только один из них.", cmds.Length > 0 ? cmds : kv.Key),
                    CategoryKey = "SlashCollision",
                    Members = new List<AddonInfo>(kv.Value)
                });
                MarkPairSet(exactOrConflictPairs, kv.Value);
            }

            // Tier B3: Static Lua exclusive surfaces
            for (int s = 0; s < ExclusiveHookSurfaces.Length; s++)
            {
                string surf = ExclusiveHookSurfaces[s];
                var hooked = new List<AddonInfo>();
                for (int i = 0; i < topLevel.Count; i++)
                {
                    if (topLevel[i].HookSurfaces.Contains(surf)) hooked.Add(topLevel[i]);
                }

                if (hooked.Count < 2 || hooked.Count > 6) continue;
                if (AreAllPairsCovered(hooked, exactOrConflictPairs)) continue;

                string label = HookLabels.ContainsKey(surf) ? HookLabels[surf] : surf;
                ConflictSeverity sev = string.Equals(surf, "ObjectiveTracker", StringComparison.OrdinalIgnoreCase)
                    ? ConflictSeverity.FunctionalOverlap
                    : ConflictSeverity.DirectConflict;

                groups.Add(new ConflictGroup
                {
                    Id = "HOOK_" + surf,
                    Severity = sev,
                    Title = string.Format("Пересечение хуков: {0}", surf),
                    Reason = string.Format("Статический анализ Lua показал, что эти аддоны обращаются к одной и той же области интерфейса: {0}. Возможны наложения или дублирование.", label),
                    CategoryKey = "Hook_" + surf,
                    Members = hooked
                });
                MarkPairSet(exactOrConflictPairs, hooked);
            }

            // Tier D1: Bilingual packs
            var spokenAudioGroup = new List<AddonInfo>();
            var localePairMap = new Dictionary<string, List<AddonInfo>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < topLevel.Count; i++)
            {
                AddonInfo a = topLevel[i];
                if (a.FolderName.StartsWith("Spoken", StringComparison.OrdinalIgnoreCase) &&
                    (a.FolderName.IndexOf("Audio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     a.FolderName.StartsWith("SpokenAll_", StringComparison.OrdinalIgnoreCase)))
                {
                    spokenAudioGroup.Add(a);
                    continue;
                }

                string locSuffix;
                string stripped = StripLocaleSuffix(a.FolderName, out locSuffix);
                AddToBucket(localePairMap, stripped, a);
            }

            if (spokenAudioGroup.Count >= 2)
            {
                bool hasEn = spokenAudioGroup.Any(x => StripLocaleSuffixOnly(x.FolderName) == null);
                bool hasRu = spokenAudioGroup.Any(x => x.FolderName.EndsWith("_ruRU", StringComparison.OrdinalIgnoreCase));
                if (hasEn && hasRu)
                {
                    long enBytes = spokenAudioGroup.Where(x => StripLocaleSuffixOnly(x.FolderName) == null).Sum(x => x.SizeBytes);
                    long ruBytes = spokenAudioGroup.Where(x => x.FolderName.EndsWith("_ruRU", StringComparison.OrdinalIgnoreCase)).Sum(x => x.SizeBytes);
                    groups.Add(new ConflictGroup
                    {
                        Id = "LOCALE_SPOKEN",
                        Severity = ConflictSeverity.LocaleOrCleanup,
                        Title = "Языковые пакеты озвучки Spoken (EN и ruRU)",
                        Reason = string.Format("Установлены одновременно английские ({0:F1} МБ) и русские ({1:F1} МБ) пакеты озвучки Spoken. Если вы играете на русском языке, английские пакеты занимают место впустую.",
                            enBytes / (1024.0 * 1024.0), ruBytes / (1024.0 * 1024.0)),
                        CategoryKey = "LocaleSpoken",
                        Members = spokenAudioGroup,
                        IsBilingualPack = true,
                        BilingualKeepSuffix = "_ruRU"
                    });
                }
            }

            foreach (KeyValuePair<string, List<AddonInfo>> kv in localePairMap)
            {
                if (kv.Value.Count < 2) continue;
                bool hasDiffSuffix = kv.Value.Select(x => StripLocaleSuffixOnly(x.FolderName) ?? "DEFAULT").Distinct(StringComparer.OrdinalIgnoreCase).Count() >= 2;
                if (!hasDiffSuffix) continue;

                groups.Add(new ConflictGroup
                {
                    Id = "LOCALE_" + kv.Key,
                    Severity = ConflictSeverity.LocaleOrCleanup,
                    Title = string.Format("Языковые версии: {0}", kv.Key),
                    Reason = "Найдены параллельные языковые варианты одного пакета — обычно нужен только один язык (например, ruRU).",
                    CategoryKey = "LocalePair",
                    Members = kv.Value,
                    IsBilingualPack = true,
                    BilingualKeepSuffix = "_ruRU"
                });
            }

            // Tier D2: Obsolete & missing deps
            var brokenOrObsolete = new List<AddonInfo>();
            for (int i = 0; i < topLevel.Count; i++)
            {
                AddonInfo a = topLevel[i];
                if (a.IsObsoleteStub || a.MissingDeps.Count > 0) brokenOrObsolete.Add(a);
            }

            if (brokenOrObsolete.Count > 0)
            {
                groups.Add(new ConflictGroup
                {
                    Id = "CLEANUP_BROKEN_OBSOLETE",
                    Severity = ConflictSeverity.LocaleOrCleanup,
                    Title = "Устаревшие заглушки и сломанные зависимости",
                    Reason = "Эти аддоны либо помечены автором как устаревшие/незагружаемые, либо требуют отсутствующие библиотеки/ядро (RequiredDeps) и не будут работать корректно.",
                    CategoryKey = "CleanupBroken",
                    Members = brokenOrObsolete
                });
            }

            groups.Sort(delegate(ConflictGroup a, ConflictGroup b)
            {
                int s = ((int)a.Severity).CompareTo((int)b.Severity);
                if (s != 0) return s;
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });

            return groups;
        }

        private static bool MatchesRule(AddonInfo a, CuratedRule rule)
        {
            if (rule.FolderNames != null)
            {
                for (int i = 0; i < rule.FolderNames.Length; i++)
                {
                    if (string.Equals(a.FolderName, rule.FolderNames[i], StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            if (rule.NotePatterns != null && !string.IsNullOrEmpty(a.Notes))
            {
                string hay = (a.Title + " " + a.Notes).ToLowerInvariant();
                for (int i = 0; i < rule.NotePatterns.Length; i++)
                {
                    if (hay.IndexOf(rule.NotePatterns[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            return false;
        }

        private static string CollectSharedSlashNote(List<AddonInfo> members, Dictionary<string, List<string>> pairCmds)
        {
            var cmds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < members.Count; i++)
            {
                for (int j = i + 1; j < members.Count; j++)
                {
                    List<string> list;
                    if (pairCmds.TryGetValue(PairKey(members[i], members[j]), out list))
                    {
                        for (int k = 0; k < list.Count; k++) cmds.Add(list[k]);
                    }
                }
            }
            return string.Join(", ", cmds.OrderBy(c => c).ToArray());
        }

        private static string PairKey(AddonInfo a, AddonInfo b)
        {
            int cmp = string.Compare(a.FolderName, b.FolderName, StringComparison.OrdinalIgnoreCase);
            return cmp <= 0 ? (a.FolderName + "||" + b.FolderName) : (b.FolderName + "||" + a.FolderName);
        }

        private static void MarkPairSet(HashSet<string> set, List<AddonInfo> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    set.Add(PairKey(list[i], list[j]));
                }
            }
        }

        private static bool AreAllPairsCovered(List<AddonInfo> list, HashSet<string> set)
        {
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (!set.Contains(PairKey(list[i], list[j]))) return false;
                }
            }
            return true;
        }

        private static void AddToBucket(Dictionary<string, List<AddonInfo>> map, string key, AddonInfo addon)
        {
            if (string.IsNullOrEmpty(key)) return;
            List<AddonInfo> list;
            if (!map.TryGetValue(key, out list))
            {
                list = new List<AddonInfo>();
                map[key] = list;
            }
            if (!list.Contains(addon)) list.Add(addon);
        }

        private static List<List<AddonInfo>> MergeOverlappingClusters(Dictionary<string, List<AddonInfo>>[] maps)
        {
            var adj = new Dictionary<AddonInfo, HashSet<AddonInfo>>();
            for (int m = 0; m < maps.Length; m++)
            {
                foreach (KeyValuePair<string, List<AddonInfo>> kv in maps[m])
                {
                    if (kv.Value.Count < 2) continue;
                    for (int i = 0; i < kv.Value.Count; i++)
                    {
                        for (int j = i + 1; j < kv.Value.Count; j++)
                        {
                            AddonInfo a = kv.Value[i];
                            AddonInfo b = kv.Value[j];
                            if (!adj.ContainsKey(a)) adj[a] = new HashSet<AddonInfo>();
                            if (!adj.ContainsKey(b)) adj[b] = new HashSet<AddonInfo>();
                            adj[a].Add(b);
                            adj[b].Add(a);
                        }
                    }
                }
            }

            var visited = new HashSet<AddonInfo>();
            var clusters = new List<List<AddonInfo>>();
            foreach (AddonInfo node in adj.Keys)
            {
                if (!visited.Add(node)) continue;
                var comp = new List<AddonInfo>();
                var q = new Queue<AddonInfo>();
                q.Enqueue(node);
                while (q.Count > 0)
                {
                    AddonInfo cur = q.Dequeue();
                    comp.Add(cur);
                    foreach (AddonInfo nxt in adj[cur])
                    {
                        if (visited.Add(nxt)) q.Enqueue(nxt);
                    }
                }
                comp.Sort(delegate(AddonInfo x, AddonInfo y) { return string.Compare(x.FolderName, y.FolderName, StringComparison.OrdinalIgnoreCase); });
                clusters.Add(comp);
            }
            return clusters;
        }

        private static string NormalizeFolderBase(string folderName)
        {
            string s = (folderName ?? string.Empty).Trim();
            s = Regex.Replace(s, @"\s*\(\d+\)$", string.Empty);
            s = Regex.Replace(s, @"[-_](main|master|classic|vanilla|tbc|retail|forever|old|backup|bak|copy)$", string.Empty, RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"[-_ ]v?\d+(\.\d+)*$", string.Empty, RegexOptions.IgnoreCase);
            return s.Trim();
        }

        private static string NormalizeTitle(string title)
        {
            string s = CleanWowText(title ?? string.Empty).ToLowerInvariant();
            s = Regex.Replace(s, @"[^a-z0-9а-яё]+", " ");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        private static string StripLocaleSuffix(string folderName, out string suffix)
        {
            for (int i = 0; i < LocaleSuffixes.Length; i++)
            {
                string tag = "_" + LocaleSuffixes[i];
                if (folderName.EndsWith(tag, StringComparison.OrdinalIgnoreCase))
                {
                    suffix = LocaleSuffixes[i];
                    return folderName.Substring(0, folderName.Length - tag.Length);
                }
            }
            suffix = null;
            return folderName;
        }

        private static string StripLocaleSuffixOnly(string folderName)
        {
            string s;
            StripLocaleSuffix(folderName, out s);
            return s;
        }
    }

    public static class BackupManager
    {
        public static bool IsWowRunning()
        {
            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        string name = procs[i].ProcessName ?? string.Empty;
                        if (name.Equals("Wow", StringComparison.OrdinalIgnoreCase) ||
                            name.Equals("WowClassic", StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith("WowB", StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                    catch { }
                    finally
                    {
                        procs[i].Dispose();
                    }
                }
            }
            catch { }
            return false;
        }

        public static List<AddonInfo> ExpandWithChildren(List<AddonInfo> selectedTopLevel)
        {
            var result = new List<AddonInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < selectedTopLevel.Count; i++)
            {
                AddonInfo a = selectedTopLevel[i];
                if (seen.Add(a.FolderName)) result.Add(a);
                for (int c = 0; c < a.ChildModules.Count; c++)
                {
                    AddonInfo child = a.ChildModules[c];
                    if (seen.Add(child.FolderName)) result.Add(child);
                }
            }
            return result;
        }

        public static string BackupAndRemove(string addOnsDir, List<AddonInfo> selectedTopLevel, bool moveToBackup, out int movedCount)
        {
            List<AddonInfo> allTargets = ExpandWithChildren(selectedTopLevel);
            movedCount = 0;
            if (allTargets.Count == 0) return null;

            string interfaceDir = Path.GetDirectoryName(Path.GetFullPath(addOnsDir).TrimEnd('\\'));
            string backupBatchDir = null;

            if (moveToBackup)
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                backupBatchDir = Path.Combine(interfaceDir, "_AddOnsBackup_" + stamp);
                if (Directory.Exists(backupBatchDir))
                {
                    backupBatchDir = Path.Combine(interfaceDir, "_AddOnsBackup_" + stamp + "_" + Guid.NewGuid().ToString("N").Substring(0, 4));
                }
                Directory.CreateDirectory(backupBatchDir);
            }

            for (int i = 0; i < allTargets.Count; i++)
            {
                AddonInfo a = allTargets[i];
                if (!Directory.Exists(a.FolderPath)) continue;

                if (moveToBackup)
                {
                    Directory.Move(a.FolderPath, Path.Combine(backupBatchDir, a.FolderName));
                }
                else
                {
                    Directory.Delete(a.FolderPath, true);
                }
                movedCount++;
            }

            return backupBatchDir;
        }

        public static List<BackupBatch> ListBackups(string addOnsDir)
        {
            var list = new List<BackupBatch>();
            if (string.IsNullOrEmpty(addOnsDir) || !Directory.Exists(addOnsDir)) return list;

            string interfaceDir = Path.GetDirectoryName(Path.GetFullPath(addOnsDir).TrimEnd('\\'));
            if (string.IsNullOrEmpty(interfaceDir) || !Directory.Exists(interfaceDir)) return list;

            string[] dirs = Directory.GetDirectories(interfaceDir, "_AddOnsBackup_*");
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(dirs);

            for (int i = 0; i < dirs.Length; i++)
            {
                string bDir = dirs[i];
                var batch = new BackupBatch
                {
                    BatchDir = bDir,
                    BatchName = Path.GetFileName(bDir),
                    CreatedAt = Directory.GetCreationTime(bDir)
                };

                string[] subDirs = Directory.GetDirectories(bDir);
                for (int s = 0; s < subDirs.Length; s++)
                {
                    batch.AddonFolders.Add(Path.GetFileName(subDirs[s]));
                    try
                    {
                        batch.TotalBytes += Directory.GetFiles(subDirs[s], "*", SearchOption.AllDirectories)
                            .Sum(f => new FileInfo(f).Length);
                    }
                    catch { }
                }

                if (batch.AddonFolders.Count > 0) list.Add(batch);
            }
            return list;
        }

        public static int RestoreBatch(string addOnsDir, BackupBatch batch, IEnumerable<string> folderNamesToRestore)
        {
            if (batch == null || !Directory.Exists(batch.BatchDir)) return 0;
            if (!Directory.Exists(addOnsDir)) Directory.CreateDirectory(addOnsDir);

            int restored = 0;
            foreach (string folder in folderNamesToRestore)
            {
                string src = Path.Combine(batch.BatchDir, folder);
                string dst = Path.Combine(addOnsDir, folder);
                if (!Directory.Exists(src)) continue;
                if (Directory.Exists(dst))
                {
                    throw new IOException(string.Format("Папка {0} уже существует в Interface\\AddOns — сначала удалите или переименуйте её.", folder));
                }
                Directory.Move(src, dst);
                restored++;
            }

            try
            {
                if (!Directory.EnumerateFileSystemEntries(batch.BatchDir).Any())
                {
                    Directory.Delete(batch.BatchDir, false);
                }
            }
            catch { }

            return restored;
        }
    }
}
