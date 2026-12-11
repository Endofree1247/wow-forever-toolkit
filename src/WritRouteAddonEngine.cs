using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace WowAddonCleanerSuite
{
    public class CharacterAddonState
    {
        public string DisplayName { get; set; }
        public string AddOnsTxtPath { get; set; }
        public bool IsEnabled { get; set; }
    }

    public class WritRouteAddonStatus
    {
        public string WowDir { get; set; }
        public string AddOnsDir { get; set; }
        public bool IsInstalled { get; set; }
        public string InstalledVersion { get; set; }
        public bool NeedsUpdate { get; set; }
        public bool AuctionatorInstalled { get; set; }
        public string AuctionatorVersion { get; set; }
        public bool TomTomInstalled { get; set; }
        public string TomTomVersion { get; set; }
        public List<CharacterAddonState> Characters { get; set; }
        public int EnabledCharsCount { get; set; }
        public int TotalCharsCount { get; set; }

        public WritRouteAddonStatus()
        {
            Characters = new List<CharacterAddonState>();
        }
    }

    public static class WritRouteAddonEngine
    {
        public const string AddonFolderName = "OrgrimmarWritRoute";
        public const string BundledVersion = "1.5.0";
        public const string EmbeddedResourceName = "WowAddonCleanerSuite.OrgrimmarWritRoute.zip";
        public const string AuctionatorReleaseUrl = "https://github.com/Endofree1247/wow-forever-toolkit/releases/latest/download/Auctionator-WoWForever.zip";
        public const string AuctionatorFallbackUrl = "https://github.com/Endofree1247/wow-forever-toolkit/releases/download/v1.6.0/Auctionator-WoWForever.zip";
        public const string TomTomCurseForgeUrl = "https://www.curseforge.com/wow/addons/tomtom";

        public static string NormalizeWowRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            string p = path.Trim().Trim('"').TrimEnd('\\', '/');
            if (!Directory.Exists(p)) return p;

            string cur = p;
            for (int i = 0; i < 3; i++)
            {
                if (Directory.Exists(Path.Combine(cur, "Interface")))
                {
                    return cur;
                }
                string parent = Path.GetDirectoryName(cur);
                if (string.IsNullOrEmpty(parent)) break;
                cur = parent;
            }
            return p;
        }

        public static string ReadTocVersion(string addOnsDir, string folderName)
        {
            if (string.IsNullOrWhiteSpace(addOnsDir) || string.IsNullOrWhiteSpace(folderName))
            {
                return string.Empty;
            }
            string tocPath = Path.Combine(Path.Combine(addOnsDir, folderName), folderName + ".toc");
            if (!File.Exists(tocPath)) return string.Empty;

            try
            {
                string[] lines = File.ReadAllLines(tocPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.StartsWith("## Version:", StringComparison.OrdinalIgnoreCase))
                    {
                        return line.Substring("## Version:".Length).Trim();
                    }
                }
            }
            catch { }
            return string.Empty;
        }

        public static List<string> FindAddOnsTxtFiles(string wowDir)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(wowDir)) return result;

            string accountRoot = Path.Combine(Path.Combine(wowDir, "WTF"), "Account");
            if (!Directory.Exists(accountRoot)) return result;

            try
            {
                string[] accounts = Directory.GetDirectories(accountRoot);
                for (int a = 0; a < accounts.Length; a++)
                {
                    string accDir = accounts[a];
                    string accName = Path.GetFileName(accDir);
                    if (string.Equals(accName, "SavedVariables", StringComparison.OrdinalIgnoreCase)) continue;

                    string flatAcc = Path.Combine(accDir, "AddOns.txt");
                    if (File.Exists(flatAcc)) result.Add(flatAcc);

                    string[] realms = Directory.GetDirectories(accDir);
                    for (int r = 0; r < realms.Length; r++)
                    {
                        string realmDir = realms[r];
                        string realmName = Path.GetFileName(realmDir);
                        if (string.Equals(realmName, "SavedVariables", StringComparison.OrdinalIgnoreCase)) continue;

                        string flatRealm = Path.Combine(realmDir, "AddOns.txt");
                        if (File.Exists(flatRealm)) result.Add(flatRealm);

                        string[] chars = Directory.GetDirectories(realmDir);
                        for (int c = 0; c < chars.Length; c++)
                        {
                            string charDir = chars[c];
                            string charName = Path.GetFileName(charDir);
                            if (string.Equals(charName, "SavedVariables", StringComparison.OrdinalIgnoreCase)) continue;

                            string txtPath = Path.Combine(charDir, "AddOns.txt");
                            if (File.Exists(txtPath)) result.Add(txtPath);
                        }
                    }
                }
            }
            catch { }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private static string FormatCharacterDisplay(string wtfAccountRoot, string addOnsTxtPath)
        {
            try
            {
                string dir = Path.GetDirectoryName(addOnsTxtPath);
                if (!string.IsNullOrEmpty(dir) &&
                    dir.StartsWith(wtfAccountRoot, StringComparison.OrdinalIgnoreCase))
                {
                    string rel = dir.Substring(wtfAccountRoot.Length).Trim('\\', '/');
                    if (!string.IsNullOrEmpty(rel))
                    {
                        return rel.Replace("\\", " / ").Replace("/", " / ");
                    }
                }
            }
            catch { }
            return Path.GetFileName(Path.GetDirectoryName(addOnsTxtPath));
        }

        private static bool IsAddonEnabledInFile(string addOnsTxtPath, string addonName, bool addonInstalled)
        {
            try
            {
                string[] lines = File.ReadAllLines(addOnsTxtPath, Encoding.UTF8);
                var rx = new Regex(@"^\s*" + Regex.Escape(addonName) + @"\s*:\s*(enabled|disabled)\s*$", RegexOptions.IgnoreCase);
                for (int i = 0; i < lines.Length; i++)
                {
                    Match m = rx.Match(lines[i]);
                    if (m.Success)
                    {
                        return string.Equals(m.Groups[1].Value, "enabled", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch { }
            return addonInstalled;
        }

        public static WritRouteAddonStatus GetStatus(string wowDir)
        {
            string normWow = NormalizeWowRoot(wowDir);
            string addOnsDir = Path.Combine(Path.Combine(normWow, "Interface"), "AddOns");
            var st = new WritRouteAddonStatus
            {
                WowDir = normWow,
                AddOnsDir = addOnsDir
            };

            string writToc = Path.Combine(Path.Combine(addOnsDir, AddonFolderName), AddonFolderName + ".toc");
            st.IsInstalled = File.Exists(writToc);
            if (st.IsInstalled)
            {
                st.InstalledVersion = ReadTocVersion(addOnsDir, AddonFolderName);
                Version instV = AppUpdater.ParseTagVersion(st.InstalledVersion);
                Version bundV = AppUpdater.ParseTagVersion(BundledVersion);
                st.NeedsUpdate = (instV < bundV);
            }

            string aucToc = Path.Combine(Path.Combine(addOnsDir, "Auctionator"), "Auctionator.toc");
            st.AuctionatorInstalled = File.Exists(aucToc);
            if (st.AuctionatorInstalled)
            {
                st.AuctionatorVersion = ReadTocVersion(addOnsDir, "Auctionator");
            }

            string tomToc = Path.Combine(Path.Combine(addOnsDir, "TomTom"), "TomTom.toc");
            st.TomTomInstalled = File.Exists(tomToc);
            if (st.TomTomInstalled)
            {
                st.TomTomVersion = ReadTocVersion(addOnsDir, "TomTom");
            }

            string accountRoot = Path.Combine(Path.Combine(normWow, "WTF"), "Account");
            List<string> files = FindAddOnsTxtFiles(normWow);
            for (int i = 0; i < files.Count; i++)
            {
                string f = files[i];
                bool enabled = IsAddonEnabledInFile(f, AddonFolderName, st.IsInstalled);
                st.Characters.Add(new CharacterAddonState
                {
                    DisplayName = FormatCharacterDisplay(accountRoot, f),
                    AddOnsTxtPath = f,
                    IsEnabled = enabled
                });
                st.TotalCharsCount++;
                if (enabled) st.EnabledCharsCount++;
            }

            return st;
        }

        public static int SetAddonEnabled(string wowDir, string addonName, bool enabled, string specificAddOnsTxtPath)
        {
            string normWow = NormalizeWowRoot(wowDir);
            var targets = new List<string>();
            if (!string.IsNullOrWhiteSpace(specificAddOnsTxtPath))
            {
                if (File.Exists(specificAddOnsTxtPath)) targets.Add(specificAddOnsTxtPath);
            }
            else
            {
                targets.AddRange(FindAddOnsTxtFiles(normWow));
            }

            if (targets.Count == 0) return 0;

            string newLine = addonName + ": " + (enabled ? "enabled" : "disabled");
            var rx = new Regex(@"^\s*" + Regex.Escape(addonName) + @"\s*:", RegexOptions.IgnoreCase);
            int updatedCount = 0;

            for (int t = 0; t < targets.Count; t++)
            {
                string path = targets[t];
                List<string> lines = new List<string>(File.ReadAllLines(path, Encoding.UTF8));
                bool found = false;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (rx.IsMatch(lines[i]))
                    {
                        lines[i] = newLine;
                        found = true;
                    }
                }
                if (!found)
                {
                    lines.Add(newLine);
                }

                string joined = string.Join("\r\n", lines.ToArray()) + "\r\n";
                File.WriteAllText(path, joined, new UTF8Encoding(false));
                updatedCount++;
            }

            return updatedCount;
        }

        private static int ExtractZipStreamSafe(Stream zipStream, string addOnsDir, string targetFolderName)
        {
            if (!Directory.Exists(addOnsDir))
            {
                Directory.CreateDirectory(addOnsDir);
            }

            string targetFolderPath = Path.Combine(addOnsDir, targetFolderName);
            if (Directory.Exists(targetFolderPath))
            {
                Directory.Delete(targetFolderPath, true);
            }

            string fullAddOns = Path.GetFullPath(addOnsDir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            int extracted = 0;

            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, true))
            {
                string expectedPrefix = targetFolderName + "/";
                bool hasRootPrefix = false;
                foreach (ZipArchiveEntry e in archive.Entries)
                {
                    string norm = e.FullName.Replace('\\', '/');
                    if (norm.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        hasRootPrefix = true;
                        break;
                    }
                }

                string destBase = hasRootPrefix ? addOnsDir : targetFolderPath;
                if (!Directory.Exists(destBase)) Directory.CreateDirectory(destBase);
                string fullBase = Path.GetFullPath(destBase).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar).TrimStart('\\');
                    if (string.IsNullOrEmpty(rel)) continue;

                    string outPath = Path.GetFullPath(Path.Combine(destBase, rel));
                    if (!outPath.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase) ||
                        !outPath.StartsWith(fullAddOns, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("Обнаружен небезопасный путь в архиве: " + entry.FullName);
                    }

                    if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\"))
                    {
                        if (!Directory.Exists(outPath)) Directory.CreateDirectory(outPath);
                        continue;
                    }

                    string parent = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }

                    using (Stream entryStream = entry.Open())
                    using (var outFs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        entryStream.CopyTo(outFs);
                    }
                    extracted++;
                }
            }

            return extracted;
        }

        public static int InstallOrUpdateBundledAddon(string wowDir, bool enableForAllChars)
        {
            string normWow = NormalizeWowRoot(wowDir);
            if (string.IsNullOrWhiteSpace(normWow) || !Directory.Exists(Path.Combine(normWow, "Interface")))
            {
                throw new DirectoryNotFoundException("Указана некорректная папка WoW (не найдена папка Interface).");
            }

            string addOnsDir = Path.Combine(Path.Combine(normWow, "Interface"), "AddOns");
            int count;
            using (Stream res = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResourceName))
            {
                if (res == null)
                {
                    throw new InvalidOperationException("Встроенный архив аддона не найден в ресурсах приложения.");
                }
                count = ExtractZipStreamSafe(res, addOnsDir, AddonFolderName);
            }

            if (enableForAllChars)
            {
                SetAddonEnabled(normWow, AddonFolderName, true, null);
            }

            return count;
        }

        public static bool UninstallAddon(string wowDir)
        {
            string normWow = NormalizeWowRoot(wowDir);
            string target = Path.Combine(Path.Combine(Path.Combine(normWow, "Interface"), "AddOns"), AddonFolderName);
            if (!Directory.Exists(target)) return false;
            Directory.Delete(target, true);
            return true;
        }

        public static async Task<int> DownloadAndInstallAuctionatorAsync(
            string wowDir,
            CancellationToken ct,
            Action<int, string> onProgress)
        {
            string normWow = NormalizeWowRoot(wowDir);
            if (string.IsNullOrWhiteSpace(normWow) || !Directory.Exists(Path.Combine(normWow, "Interface")))
            {
                throw new DirectoryNotFoundException("Укажите корректную папку World of Warcraft.");
            }

            string addOnsDir = Path.Combine(Path.Combine(normWow, "Interface"), "AddOns");
            string tempZip = Path.Combine(Path.GetTempPath(), "Auctionator_WoWForever_" + Guid.NewGuid().ToString("N") + ".zip");

            try
            {
                string[] urls = new string[] { AuctionatorReleaseUrl, AuctionatorFallbackUrl };
                Exception lastErr = null;
                bool downloaded = false;

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(5);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("WowForeverToolkit/" + AppUpdater.CurrentVersion);

                    for (int u = 0; u < urls.Length; u++)
                    {
                        ct.ThrowIfCancellationRequested();
                        try
                        {
                            if (onProgress != null) onProgress(5, "Подключение к GitHub...");
                            using (HttpResponseMessage resp = await client.GetAsync(urls[u], HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                            {
                                resp.EnsureSuccessStatusCode();
                                long? cl = resp.Content.Headers.ContentLength;
                                long total = (cl.HasValue && cl.Value > 0) ? cl.Value : 0L;

                                byte[] buffer = new byte[64 * 1024];
                                using (Stream net = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                                using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, true))
                                {
                                    long totalRead = 0L;
                                    while (true)
                                    {
                                        int r = await net.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
                                        if (r <= 0) break;
                                        await fs.WriteAsync(buffer, 0, r, ct).ConfigureAwait(false);
                                        totalRead += r;

                                        if (onProgress != null)
                                        {
                                            int pct = total > 0 ? (int)Math.Min(90L, Math.Round((totalRead * 90.0) / total)) : 35;
                                            string msg = total > 0
                                                ? string.Format("Скачивание Auctionator: {0}% ({1:F0} КБ)", pct, totalRead / 1024.0)
                                                : string.Format("Скачивание Auctionator: {0:F0} КБ", totalRead / 1024.0);
                                            onProgress(pct, msg);
                                        }
                                    }
                                    await fs.FlushAsync(ct).ConfigureAwait(false);
                                }
                            }
                            downloaded = true;
                            break;
                        }
                        catch (Exception ex)
                        {
                            lastErr = ex;
                        }
                    }
                }

                if (!downloaded)
                {
                    throw new InvalidOperationException("Не удалось скачать Auctionator с GitHub: " + (lastErr != null ? lastErr.Message : "ошибка сети"));
                }

                var fi = new FileInfo(tempZip);
                if (!fi.Exists || fi.Length < 10 * 1024)
                {
                    throw new InvalidDataException("Скачанный архив Auctionator повреждён.");
                }
                using (var chk = new FileStream(tempZip, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] magic = new byte[2];
                    if (chk.Read(magic, 0, 2) < 2 || magic[0] != 0x50 || magic[1] != 0x4B)
                    {
                        throw new InvalidDataException("Скачанный файл не является корректным ZIP-архивом.");
                    }
                }

                if (onProgress != null) onProgress(95, "Распаковка Auctionator в AddOns...");
                int extracted;
                using (var zipFs = new FileStream(tempZip, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    extracted = ExtractZipStreamSafe(zipFs, addOnsDir, "Auctionator");
                }

                SetAddonEnabled(normWow, "Auctionator", true, null);
                if (onProgress != null) onProgress(100, string.Format("Auctionator установлен ({0} файл.)!", extracted));
                return extracted;
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
            }
        }
    }
}
