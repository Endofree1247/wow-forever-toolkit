using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WowAddonCleanerSuite
{
    public class JunkStats
    {
        public long CacheBytes { get; set; }
        public int CacheFiles { get; set; }
        public long ErrorsBytes { get; set; }
        public int ErrorsFiles { get; set; }
        public long LogsBytes { get; set; }
        public int LogsFiles { get; set; }

        public long TotalBytes
        {
            get { return CacheBytes + ErrorsBytes + LogsBytes; }
        }
    }

    public class OrphanSvItem
    {
        public string FullPath { get; set; }
        public string AccountName { get; set; }
        public string FileName { get; set; }
        public long SizeBytes { get; set; }
        public bool Selected { get; set; }

        public OrphanSvItem()
        {
            Selected = true;
        }

        public override string ToString()
        {
            return string.Format("[{0}] {1}  ({2:F1} КБ)", AccountName, FileName, SizeBytes / 1024.0);
        }
    }

    public class WtfBackupInfo
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public DateTime CreatedAt { get; set; }
        public long SizeBytes { get; set; }

        public override string ToString()
        {
            return string.Format("{0:dd.MM.yyyy HH:mm:ss}  —  {1}  ({2:F2} МБ)",
                CreatedAt, FileName, SizeBytes / (1024.0 * 1024.0));
        }
    }

    public class CyrillicFontOption
    {
        public string DisplayName { get; set; }
        public string SourceTag { get; set; }
        public string FilePath { get; set; }

        public override string ToString()
        {
            return string.Format("{0}  [{1}]", DisplayName, SourceTag);
        }
    }

    public static class ConfigWtfManager
    {
        private static readonly Regex RxSetLine = new Regex(
            @"^\s*SET\s+([^\s""]+)\s+""([^""]*)""\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string GetConfigPath(string wowDir)
        {
            return Path.Combine(Path.Combine(wowDir, "WTF"), "Config.wtf");
        }

        public static string GetBackupsDir(string wowDir)
        {
            return Path.Combine(Path.Combine(wowDir, "WTF"), "_ConfigBackups");
        }

        public static Dictionary<string, string> ReadCVars(string wowDir)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(wowDir)) return dict;

            string cfgPath = GetConfigPath(wowDir);
            if (!File.Exists(cfgPath)) return dict;

            string[] lines = File.ReadAllLines(cfgPath, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                Match m = RxSetLine.Match(lines[i]);
                if (m.Success)
                {
                    dict[m.Groups[1].Value.Trim()] = m.Groups[2].Value;
                }
            }
            return dict;
        }

        public static void ApplyCVars(string wowDir, Dictionary<string, string> updates, out string backupPath)
        {
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir))
            {
                throw new DirectoryNotFoundException("Папка клиента WoW не найдена.");
            }
            if (updates == null || updates.Count == 0)
            {
                backupPath = string.Empty;
                return;
            }

            string wtfDir = Path.Combine(wowDir, "WTF");
            if (!Directory.Exists(wtfDir)) Directory.CreateDirectory(wtfDir);

            string cfgPath = GetConfigPath(wowDir);
            backupPath = string.Empty;
            var existingLines = new List<string>();

            if (File.Exists(cfgPath))
            {
                string backupsDir = GetBackupsDir(wowDir);
                if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);
                backupPath = Path.Combine(backupsDir, "Config_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".wtf");
                File.Copy(cfgPath, backupPath, true);
                existingLines.AddRange(File.ReadAllLines(cfgPath, Encoding.UTF8));
            }

            var appliedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < existingLines.Count; i++)
            {
                Match m = RxSetLine.Match(existingLines[i]);
                if (m.Success)
                {
                    string key = m.Groups[1].Value.Trim();
                    string newVal;
                    if (updates.TryGetValue(key, out newVal))
                    {
                        existingLines[i] = string.Format("SET {0} \"{1}\"", key, (newVal ?? string.Empty).Replace("\"", ""));
                        appliedKeys.Add(key);
                    }
                }
            }

            foreach (KeyValuePair<string, string> kv in updates)
            {
                if (!appliedKeys.Contains(kv.Key))
                {
                    existingLines.Add(string.Format("SET {0} \"{1}\"", kv.Key, (kv.Value ?? string.Empty).Replace("\"", "")));
                }
            }

            File.WriteAllLines(cfgPath, existingLines.ToArray(), new UTF8Encoding(false));
        }

        public static List<string> ListConfigBackups(string wowDir)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(wowDir)) return list;
            string dir = GetBackupsDir(wowDir);
            if (!Directory.Exists(dir)) return list;
            string[] files = Directory.GetFiles(dir, "Config_*.wtf");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(files);
            list.AddRange(files);
            return list;
        }

        public static void RestoreConfigBackup(string wowDir, string backupFile)
        {
            if (string.IsNullOrEmpty(backupFile) || !File.Exists(backupFile))
            {
                throw new FileNotFoundException("Файл резервной копии Config.wtf не найден.");
            }
            string wtfDir = Path.Combine(wowDir, "WTF");
            if (!Directory.Exists(wtfDir)) Directory.CreateDirectory(wtfDir);
            File.Copy(backupFile, GetConfigPath(wowDir), true);
        }
    }

    public static class MaintenanceManager
    {
        public static JunkStats ScanJunk(string wowDir)
        {
            var stats = new JunkStats();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir)) return stats;

            long b; int c;
            MeasureDir(Path.Combine(wowDir, "Cache"), out b, out c);
            stats.CacheBytes = b; stats.CacheFiles = c;

            MeasureDir(Path.Combine(wowDir, "Errors"), out b, out c);
            stats.ErrorsBytes = b; stats.ErrorsFiles = c;

            MeasureDir(Path.Combine(wowDir, "Logs"), out b, out c);
            stats.LogsBytes = b; stats.LogsFiles = c;

            return stats;
        }

        private static void MeasureDir(string dirPath, out long totalBytes, out int totalFiles)
        {
            totalBytes = 0L;
            totalFiles = 0;
            if (!Directory.Exists(dirPath)) return;

            var stack = new Stack<string>();
            stack.Push(dirPath);
            while (stack.Count > 0)
            {
                string cur = stack.Pop();
                try
                {
                    var di = new DirectoryInfo(cur);
                    foreach (FileInfo fi in di.EnumerateFiles())
                    {
                        totalBytes += fi.Length;
                        totalFiles++;
                    }
                    foreach (DirectoryInfo sub in di.EnumerateDirectories())
                    {
                        stack.Push(sub.FullName);
                    }
                }
                catch { }
            }
        }

        public static int CleanJunk(string wowDir, bool cleanCache, bool cleanErrors, bool cleanLogs, out long freedBytes)
        {
            freedBytes = 0L;
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir)) return 0;

            int deletedFiles = 0;
            if (cleanCache) deletedFiles += CleanFolderContents(Path.Combine(wowDir, "Cache"), ref freedBytes);
            if (cleanErrors) deletedFiles += CleanFolderContents(Path.Combine(wowDir, "Errors"), ref freedBytes);
            if (cleanLogs) deletedFiles += CleanFolderContents(Path.Combine(wowDir, "Logs"), ref freedBytes);
            return deletedFiles;
        }

        private static int CleanFolderContents(string dirPath, ref long freedBytes)
        {
            if (!Directory.Exists(dirPath)) return 0;
            int count = 0;
            var stack = new Stack<string>();
            stack.Push(dirPath);

            while (stack.Count > 0)
            {
                string cur = stack.Pop();
                try
                {
                    var di = new DirectoryInfo(cur);
                    foreach (FileInfo fi in di.EnumerateFiles())
                    {
                        try
                        {
                            long len = fi.Length;
                            fi.Attributes = FileAttributes.Normal;
                            fi.Delete();
                            freedBytes += len;
                            count++;
                        }
                        catch { }
                    }
                    foreach (DirectoryInfo sub in di.EnumerateDirectories())
                    {
                        stack.Push(sub.FullName);
                    }
                }
                catch { }
            }

            try
            {
                string[] subDirs = Directory.GetDirectories(dirPath);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    try { Directory.Delete(subDirs[i], true); } catch { }
                }
            }
            catch { }

            return count;
        }

        public static List<OrphanSvItem> FindOrphanSavedVariables(string wowDir)
        {
            var result = new List<OrphanSvItem>();
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir)) return result;

            var activeTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string addonsDir = Path.Combine(Path.Combine(wowDir, "Interface"), "AddOns");

            if (Directory.Exists(addonsDir))
            {
                string[] dirs = Directory.GetDirectories(addonsDir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string folderName = Path.GetFileName(dirs[i]);
                    if (string.IsNullOrEmpty(folderName)) continue;
                    activeTokens.Add(folderName);

                    try
                    {
                        string[] tocs = Directory.GetFiles(dirs[i], "*.toc", SearchOption.TopDirectoryOnly);
                        for (int t = 0; t < tocs.Length; t++)
                        {
                            ParseTocSavedVariables(tocs[t], activeTokens);
                        }
                    }
                    catch { }
                }
            }

            string accountRoot = Path.Combine(Path.Combine(wowDir, "WTF"), "Account");
            if (!Directory.Exists(accountRoot)) return result;

            string[] accDirs = Directory.GetDirectories(accountRoot);
            Array.Sort(accDirs, StringComparer.OrdinalIgnoreCase);

            for (int a = 0; a < accDirs.Length; a++)
            {
                string accName = Path.GetFileName(accDirs[a]);
                if (string.IsNullOrEmpty(accName) ||
                    accName.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string svDir = Path.Combine(accDirs[a], "SavedVariables");
                if (!Directory.Exists(svDir)) continue;

                try
                {
                    var di = new DirectoryInfo(svDir);
                    foreach (FileInfo fi in di.EnumerateFiles("*.lua"))
                    {
                        string baseName = Path.GetFileNameWithoutExtension(fi.Name);
                        if (string.IsNullOrEmpty(baseName)) continue;
                        if (baseName.StartsWith("Blizzard_", StringComparison.OrdinalIgnoreCase) ||
                            baseName.Equals("FrameXML", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (!activeTokens.Contains(baseName))
                        {
                            result.Add(new OrphanSvItem
                            {
                                FullPath = fi.FullName,
                                AccountName = accName,
                                FileName = fi.Name,
                                SizeBytes = fi.Length,
                                Selected = true
                            });
                        }
                    }
                }
                catch { }
            }

            result.Sort(delegate(OrphanSvItem x, OrphanSvItem y)
            {
                return y.SizeBytes.CompareTo(x.SizeBytes);
            });
            return result;
        }

        private static void ParseTocSavedVariables(string tocPath, HashSet<string> tokens)
        {
            try
            {
                string[] lines = File.ReadAllLines(tocPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line) || !line.StartsWith("##")) continue;

                    int colon = line.IndexOf(':');
                    if (colon <= 2) continue;

                    string key = line.Substring(2, colon - 2).Trim();
                    if (key.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) ||
                        key.Equals("SavedVariablesPerCharacter", StringComparison.OrdinalIgnoreCase))
                    {
                        string val = line.Substring(colon + 1);
                        string[] parts = val.Split(',');
                        for (int p = 0; p < parts.Length; p++)
                        {
                            string tok = parts[p].Trim();
                            if (!string.IsNullOrEmpty(tok)) tokens.Add(tok);
                        }
                    }
                }
            }
            catch { }
        }

        public static int BackupAndRemoveOrphans(string wowDir, List<OrphanSvItem> selected, out string backupDir)
        {
            if (selected == null || selected.Count == 0)
            {
                backupDir = string.Empty;
                return 0;
            }

            string wtfDir = Path.Combine(wowDir, "WTF");
            backupDir = Path.Combine(wtfDir, "_OrphanSVBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupDir);

            int moved = 0;
            for (int i = 0; i < selected.Count; i++)
            {
                OrphanSvItem item = selected[i];
                if (!File.Exists(item.FullPath)) continue;

                string accDest = Path.Combine(backupDir, item.AccountName);
                if (!Directory.Exists(accDest)) Directory.CreateDirectory(accDest);

                string destFile = Path.Combine(accDest, item.FileName);
                if (File.Exists(destFile)) File.Delete(destFile);
                File.Move(item.FullPath, destFile);
                moved++;

                string bakSrc = item.FullPath + ".bak";
                if (File.Exists(bakSrc))
                {
                    string bakDst = Path.Combine(accDest, item.FileName + ".bak");
                    if (File.Exists(bakDst)) File.Delete(bakDst);
                    File.Move(bakSrc, bakDst);
                    moved++;
                }
            }

            return moved;
        }

        public static string GetWtfBackupsDir(string wowDir)
        {
            return Path.Combine(wowDir, "_WTFBackups");
        }

        public static string CreateWtfSnapshot(string wowDir, Action<int, string> onProgress)
        {
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir))
            {
                throw new DirectoryNotFoundException("Папка клиента WoW не найдена.");
            }
            string wtfDir = Path.Combine(wowDir, "WTF");
            if (!Directory.Exists(wtfDir))
            {
                throw new DirectoryNotFoundException("Папка WTF не найдена.");
            }

            string backupsDir = GetWtfBackupsDir(wowDir);
            if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);

            string zipPath = Path.Combine(backupsDir, "WTF_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip");
            var filesToPack = new List<string>();
            CollectWtfFilesRecursive(wtfDir, wtfDir, filesToPack);

            if (filesToPack.Count == 0)
            {
                throw new InvalidOperationException("В папке WTF не найдено файлов для резервной копии.");
            }

            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                int total = filesToPack.Count;
                for (int i = 0; i < total; i++)
                {
                    string full = filesToPack[i];
                    string rel = full.Substring(wtfDir.TrimEnd('\\').Length + 1).Replace('\\', '/');
                    zip.CreateEntryFromFile(full, rel, CompressionLevel.Optimal);
                    if (onProgress != null && (i == 0 || i == total - 1 || i % 25 == 0))
                    {
                        int pct = (int)Math.Round(((i + 1) * 100.0) / total);
                        onProgress(pct, string.Format("Архивирование WTF: {0}/{1}...", i + 1, total));
                    }
                }
            }

            return zipPath;
        }

        private static void CollectWtfFilesRecursive(string rootWtf, string curDir, List<string> target)
        {
            try
            {
                var di = new DirectoryInfo(curDir);
                foreach (FileInfo fi in di.EnumerateFiles())
                {
                    if (!fi.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        target.Add(fi.FullName);
                    }
                }
                foreach (DirectoryInfo sub in di.EnumerateDirectories())
                {
                    string name = sub.Name;
                    if (name.StartsWith("_ConfigBackups", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("_OrphanSVBackup", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("_ClientFontsBackup", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    CollectWtfFilesRecursive(rootWtf, sub.FullName, target);
                }
            }
            catch { }
        }

        public static List<WtfBackupInfo> ListWtfSnapshots(string wowDir)
        {
            var list = new List<WtfBackupInfo>();
            if (string.IsNullOrWhiteSpace(wowDir)) return list;
            string dir = GetWtfBackupsDir(wowDir);
            if (!Directory.Exists(dir)) return list;

            string[] zips = Directory.GetFiles(dir, "WTF_Backup_*.zip");
            Array.Sort(zips, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(zips);

            for (int i = 0; i < zips.Length; i++)
            {
                var fi = new FileInfo(zips[i]);
                DateTime dt = fi.CreationTime;
                string stamp = Path.GetFileNameWithoutExtension(fi.Name).Replace("WTF_Backup_", string.Empty);
                DateTime parsed;
                if (DateTime.TryParseExact(stamp, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                {
                    dt = parsed;
                }
                list.Add(new WtfBackupInfo
                {
                    FileName = fi.Name,
                    FullPath = fi.FullName,
                    CreatedAt = dt,
                    SizeBytes = fi.Length
                });
            }
            return list;
        }

        public static int RestoreWtfSnapshot(string wowDir, string zipPath)
        {
            if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
            {
                throw new FileNotFoundException("Архив бэкапа WTF не найден.");
            }
            string wtfDir = Path.GetFullPath(Path.Combine(wowDir, "WTF")).TrimEnd('\\') + "\\";
            if (!Directory.Exists(wtfDir)) Directory.CreateDirectory(wtfDir);

            int count = 0;
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string rel = entry.FullName.Replace('/', '\\').TrimStart('\\');
                    string dest = Path.GetFullPath(Path.Combine(wtfDir, rel));
                    if (!dest.StartsWith(wtfDir, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string parent = Path.GetDirectoryName(dest);
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    entry.ExtractToFile(dest, true);
                    count++;
                }
            }
            return count;
        }
    }

    public static class ClientFontManager
    {
        // Strictly managed TTF targets ONLY. Never touch *.slug / *.slugo files!
        public static readonly string[] ManagedFontFiles = new string[]
        {
            "FRIZQT___CYR.TTF",
            "ARIALN.TTF",
            "MORPHEUS_CYR.TTF",
            "SKURRI_CYR.TTF",
            "FRIZQT__.TTF",
            "MORPHEUS.TTF",
            "SKURRI.TTF"
        };

        private static readonly string[] WindowsPreferredFonts = new string[]
        {
            "arialn.ttf",
            "tahoma.ttf",
            "segoeui.ttf",
            "calibri.ttf",
            "trebuc.ttf",
            "verdana.ttf",
            "georgia.ttf",
            "consola.ttf",
            "arial.ttf"
        };

        public static List<CyrillicFontOption> DiscoverCyrillicFonts(string wowDir)
        {
            var options = new List<CyrillicFontOption>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Addon bundled Cyrillic TTFs first (often gaming / WoW friendly like PTSansNarrow, FiraSans, Montserrat, Expressway)
            if (!string.IsNullOrWhiteSpace(wowDir))
            {
                string addonsDir = Path.Combine(Path.Combine(wowDir, "Interface"), "AddOns");
                if (Directory.Exists(addonsDir))
                {
                    string[] dirs = Directory.GetDirectories(addonsDir);
                    Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                    for (int d = 0; d < dirs.Length; d++)
                    {
                        string addonName = Path.GetFileName(dirs[d]);
                        if (string.IsNullOrEmpty(addonName) || addonName.StartsWith("_")) continue;

                        try
                        {
                            var stack = new Stack<string>();
                            stack.Push(dirs[d]);
                            while (stack.Count > 0)
                            {
                                string cur = stack.Pop();
                                var di = new DirectoryInfo(cur);
                                foreach (FileInfo fi in di.EnumerateFiles())
                                {
                                    if (fi.Name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) &&
                                        FontFixEngine.InspectFontFile(fi.FullName) == TtfGlyphStatus.SupportsCyrillic &&
                                        seenPaths.Add(fi.FullName))
                                    {
                                        options.Add(new CyrillicFontOption
                                        {
                                            DisplayName = Path.GetFileNameWithoutExtension(fi.Name),
                                            SourceTag = "Аддон: " + addonName,
                                            FilePath = fi.FullName
                                        });
                                    }
                                }
                                foreach (DirectoryInfo sub in di.EnumerateDirectories())
                                {
                                    stack.Push(sub.FullName);
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            // 2. Windows system Cyrillic TTF fonts
            try
            {
                string winFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts");
                if (Directory.Exists(winFonts))
                {
                    for (int i = 0; i < WindowsPreferredFonts.Length; i++)
                    {
                        string p = Path.Combine(winFonts, WindowsPreferredFonts[i]);
                        if (File.Exists(p) &&
                            FontFixEngine.InspectFontFile(p) == TtfGlyphStatus.SupportsCyrillic &&
                            seenPaths.Add(p))
                        {
                            options.Add(new CyrillicFontOption
                            {
                                DisplayName = Path.GetFileNameWithoutExtension(p),
                                SourceTag = "Windows",
                                FilePath = p
                            });
                        }
                    }
                }
            }
            catch { }

            return options;
        }

        public static string GetStatusText(string wowDir)
        {
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir))
            {
                return "Папка клиента не выбрана.";
            }

            string fontsDir = Path.Combine(wowDir, "Fonts");
            if (!Directory.Exists(fontsDir))
            {
                return "Установлены стандартные шрифты Blizzard (переопределений в Fonts\\ нет).";
            }

            int presentCount = 0;
            long mainSize = 0;
            for (int i = 0; i < ManagedFontFiles.Length; i++)
            {
                string p = Path.Combine(fontsDir, ManagedFontFiles[i]);
                if (File.Exists(p))
                {
                    presentCount++;
                    if (i == 0) mainSize = new FileInfo(p).Length;
                }
            }

            if (presentCount > 0)
            {
                return string.Format("Активен пользовательский шрифт (файлов замены: {0}, FRIZQT___CYR: {1:F0} КБ).",
                    presentCount, mainSize / 1024.0);
            }
            return "Установлены стандартные шрифты Blizzard (переопределений в Fonts\\ нет).";
        }

        public static int ApplyGlobalFont(string wowDir, string sourceTtfPath, out string backupDir)
        {
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir))
            {
                throw new DirectoryNotFoundException("Папка клиента WoW не найдена.");
            }
            if (string.IsNullOrEmpty(sourceTtfPath) || !File.Exists(sourceTtfPath))
            {
                throw new FileNotFoundException("Выбранный файл шрифта не найден.");
            }
            if (FontFixEngine.InspectFontFile(sourceTtfPath) != TtfGlyphStatus.SupportsCyrillic)
            {
                throw new InvalidOperationException("Выбранный .ttf шрифт не поддерживает кириллицу — установка отклонена во избежание квадратиков.");
            }

            string fontsDir = Path.Combine(wowDir, "Fonts");
            if (!Directory.Exists(fontsDir)) Directory.CreateDirectory(fontsDir);

            backupDir = string.Empty;
            string wtfDir = Path.Combine(wowDir, "WTF");
            string potentialBackup = Path.Combine(wtfDir, "_ClientFontsBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));

            for (int i = 0; i < ManagedFontFiles.Length; i++)
            {
                string dst = Path.Combine(fontsDir, ManagedFontFiles[i]);
                if (File.Exists(dst))
                {
                    if (!Directory.Exists(potentialBackup)) Directory.CreateDirectory(potentialBackup);
                    backupDir = potentialBackup;
                    File.Copy(dst, Path.Combine(potentialBackup, ManagedFontFiles[i]), true);
                }
            }

            int copied = 0;
            for (int i = 0; i < ManagedFontFiles.Length; i++)
            {
                string dst = Path.Combine(fontsDir, ManagedFontFiles[i]);
                File.Copy(sourceTtfPath, dst, true);
                copied++;
            }
            return copied;
        }

        public static int ResetToBlizzardDefault(string wowDir)
        {
            if (string.IsNullOrWhiteSpace(wowDir) || !Directory.Exists(wowDir)) return 0;
            string fontsDir = Path.Combine(wowDir, "Fonts");
            if (!Directory.Exists(fontsDir)) return 0;

            int removed = 0;
            for (int i = 0; i < ManagedFontFiles.Length; i++)
            {
                string p = Path.Combine(fontsDir, ManagedFontFiles[i]);
                if (File.Exists(p))
                {
                    File.Delete(p);
                    removed++;
                }
            }
            return removed;
        }
    }
}
