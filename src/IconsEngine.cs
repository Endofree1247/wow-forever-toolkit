using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace WowAddonCleanerSuite
{
    public class ReleaseInfo
    {
        public string TagName { get; set; }
        public string BlackFrameUrl { get; set; }
        public long BlackFrameSize { get; set; }
        public string OriginalUrl { get; set; }
        public long OriginalSize { get; set; }
        public bool FromApi { get; set; }
    }

    public static class IconsCore
    {
        public const string DefaultTag = "v1.2.1";
        public const string FallbackBlackFrameUrl =
            "https://github.com/hastecraft/forever-icons/releases/download/v1.2.1/forever-icons-black-frame-WOW-70959patch1.60.1_Retail.zip";
        public const long FallbackBlackFrameSize = 946339840L;
        public const string FallbackOriginalUrl =
            "https://github.com/hastecraft/forever-icons/releases/download/v1.2.1/forever-icons-WOW-70959patch1.60.1_Retail.zip";
        public const long FallbackOriginalSize = 1129209856L;
        private const string LatestReleaseApiUrl =
            "https://api.github.com/repos/hastecraft/forever-icons/releases/latest";

        public static async Task<ReleaseInfo> ResolveReleaseAssetsAsync()
        {
            var info = new ReleaseInfo
            {
                TagName = DefaultTag,
                BlackFrameUrl = FallbackBlackFrameUrl,
                BlackFrameSize = FallbackBlackFrameSize,
                OriginalUrl = FallbackOriginalUrl,
                OriginalSize = FallbackOriginalSize,
                FromApi = false
            };

            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("WowForeverToolkit/1.0");
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

                    HttpResponseMessage resp = await client.GetAsync(LatestReleaseApiUrl).ConfigureAwait(false);
                    resp.EnsureSuccessStatusCode();
                    string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                    var serializer = new JavaScriptSerializer();
                    serializer.MaxJsonLength = 8 * 1024 * 1024;
                    var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
                    if (root == null) return info;

                    object tagObj;
                    if (root.TryGetValue("tag_name", out tagObj) && tagObj is string && !string.IsNullOrEmpty((string)tagObj))
                    {
                        info.TagName = (string)tagObj;
                    }

                    object assetsObj;
                    if (!root.TryGetValue("assets", out assetsObj)) return info;
                    var assetsList = assetsObj as IEnumerable;
                    if (assetsList == null) return info;

                    string foundBlackUrl = null;
                    long foundBlackSize = 0;
                    string foundOrigUrl = null;
                    long foundOrigSize = 0;

                    foreach (object item in assetsList)
                    {
                        var asset = item as Dictionary<string, object>;
                        if (asset == null) continue;

                        string name = asset.ContainsKey("name") ? asset["name"] as string : null;
                        string dlUrl = asset.ContainsKey("browser_download_url") ? asset["browser_download_url"] as string : null;
                        long sz = asset.ContainsKey("size") && asset["size"] != null ? Convert.ToInt64(asset["size"]) : 0L;

                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(dlUrl)) continue;
                        if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;

                        if (name.IndexOf("black-frame", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundBlackUrl = dlUrl;
                            foundBlackSize = sz;
                        }
                        else if (name.IndexOf("forever-icons", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundOrigUrl = dlUrl;
                            foundOrigSize = sz;
                        }
                    }

                    if (!string.IsNullOrEmpty(foundBlackUrl))
                    {
                        info.BlackFrameUrl = foundBlackUrl;
                        if (foundBlackSize > 0) info.BlackFrameSize = foundBlackSize;
                        info.FromApi = true;
                    }
                    if (!string.IsNullOrEmpty(foundOrigUrl))
                    {
                        info.OriginalUrl = foundOrigUrl;
                        if (foundOrigSize > 0) info.OriginalSize = foundOrigSize;
                        info.FromApi = true;
                    }
                }
            }
            catch
            {
                // Keep v1.2.1 defaults when offline or rate-limited
            }

            return info;
        }

        public static string NormalizeWowDir(string raw)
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

            string foreverSub = Path.Combine(clean, "_forever_");
            if (Directory.Exists(foreverSub))
            {
                return foreverSub;
            }

            if (string.Equals(Path.GetFileName(clean), "interface", StringComparison.OrdinalIgnoreCase))
            {
                string parent = Path.GetDirectoryName(clean);
                if (!string.IsNullOrEmpty(parent) && IsValidWowForeverDir(parent))
                {
                    return parent;
                }
            }

            return clean;
        }

        public static bool IsValidWowForeverDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return false;
            return File.Exists(Path.Combine(dir, "Wow.exe")) ||
                   File.Exists(Path.Combine(dir, "WowClassic.exe")) ||
                   Directory.Exists(Path.Combine(dir, "Interface")) ||
                   Directory.Exists(Path.Combine(dir, "WTF"));
        }

        public static string DetectWowForeverDir()
        {
            var candidates = new List<string>();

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
                                if (!string.IsNullOrEmpty(dir)) candidates.Add(dir);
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
                                            candidates.Add(loc);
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

            string[] relPaths = new string[]
            {
                @"World of Warcraft\_forever_",
                @"Games\World of Warcraft\_forever_",
                @"Game\World of Warcraft\_forever_",
                @"WoW\_forever_",
                @"Blizzard\World of Warcraft\_forever_",
                @"Program Files (x86)\World of Warcraft\_forever_",
                @"Program Files\World of Warcraft\_forever_",
                @"WoW Forever\_forever_",
                @"WoW Forever",
                @"World of Warcraft",
                @"Games\World of Warcraft"
            };

            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                for (int d = 0; d < drives.Length; d++)
                {
                    if (!drives[d].IsReady || drives[d].DriveType != DriveType.Fixed) continue;
                    string root = drives[d].RootDirectory.FullName;
                    for (int p = 0; p < relPaths.Length; p++)
                    {
                        candidates.Add(Path.Combine(root, relPaths[p]));
                    }
                }
            }
            catch { }

            for (int i = 0; i < candidates.Count; i++)
            {
                string norm = NormalizeWowDir(candidates[i]);
                if (IsValidWowForeverDir(norm))
                {
                    return norm;
                }
            }

            return null;
        }

        public static int CountInstalledIcons(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return 0;
            string iconsDir = Path.Combine(dir, "Interface\\Icons");
            if (!Directory.Exists(iconsDir)) return 0;
            try
            {
                return Directory.EnumerateFiles(iconsDir, "*.blp", SearchOption.TopDirectoryOnly).Count();
            }
            catch
            {
                return 0;
            }
        }

        public static void CheckWritePermission(string wowDir)
        {
            string targetDir = Path.Combine(wowDir, "Interface");
            if (!Directory.Exists(targetDir))
            {
                targetDir = wowDir;
            }
            string probe = Path.Combine(targetDir, ".fx_write_probe_" + Guid.NewGuid().ToString("N"));
            using (FileStream fs = File.Create(probe, 64, FileOptions.DeleteOnClose))
            {
                fs.WriteByte(0);
            }
        }

        public static async Task DownloadFileAsync(
            string url,
            long expectedBytes,
            string destZipPath,
            CancellationToken ct,
            Action<int, string> onProgress)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromMinutes(90);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("WowForeverToolkit/1.0");

                using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    long? contentLen = response.Content.Headers.ContentLength;
                    long totalBytes = (contentLen.HasValue && contentLen.Value > 0) ? contentLen.Value : expectedBytes;

                    byte[] buffer = new byte[128 * 1024];
                    using (Stream netStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var fileStream = new FileStream(destZipPath, FileMode.Create, FileAccess.Write, FileShare.None, 128 * 1024, true))
                    {
                        var totalWatch = Stopwatch.StartNew();
                        var uiWatch = Stopwatch.StartNew();
                        long totalRead = 0L;

                        while (true)
                        {
                            int read = await netStream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
                            if (read <= 0) break;

                            await fileStream.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                            totalRead += read;

                            if (uiWatch.ElapsedMilliseconds >= 120)
                            {
                                uiWatch.Restart();
                                ReportDownloadProgress(totalRead, totalBytes, totalWatch.Elapsed.TotalSeconds, onProgress);
                            }
                        }

                        await fileStream.FlushAsync(ct).ConfigureAwait(false);
                        ReportDownloadProgress(totalRead, totalBytes > 0 ? totalBytes : totalRead, totalWatch.Elapsed.TotalSeconds, onProgress);
                    }
                }
            }
        }

        private static void ReportDownloadProgress(long downloaded, long total, double elapsedSec, Action<int, string> onProgress)
        {
            if (onProgress == null) return;
            double dlMb = downloaded / (1024.0 * 1024.0);
            double totMb = total > 0 ? (total / (1024.0 * 1024.0)) : 0.0;
            double speedMb = elapsedSec > 0.25 ? (dlMb / elapsedSec) : 0.0;

            int pct = 0;
            int barVal = 0;
            if (total > 0)
            {
                double frac = Math.Min(1.0, Math.Max(0.0, (double)downloaded / (double)total));
                pct = (int)Math.Round(frac * 100.0);
                barVal = (int)Math.Round(frac * 550.0);
            }

            string text = total > 0
                ? string.Format("Скачивание: {0:F1} / {1:F1} МБ ({2}%) — {3:F1} МБ/с", dlMb, totMb, pct, speedMb)
                : string.Format("Скачивание: {0:F1} МБ — {1:F1} МБ/с", dlMb, speedMb);

            onProgress(barVal, text);
        }

        public static Task<int> ExtractZipSafeAsync(
            string zipPath,
            string wowDir,
            CancellationToken ct,
            Action<int, int, string> onProgress)
        {
            return Task.Run<int>(() =>
            {
                string fullWowRoot = Path.GetFullPath(wowDir).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                int extracted = 0;

                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    int totalEntries = archive.Entries.Count;
                    var createdDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    for (int i = 0; i < totalEntries; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        ZipArchiveEntry entry = archive.Entries[i];
                        string rel = MapEntryToRelativeInterfacePath(entry.FullName);
                        if (rel == null) continue;

                        string destPath = Path.GetFullPath(Path.Combine(wowDir, rel));
                        if (!destPath.StartsWith(fullWowRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string destDir = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(destDir) && createdDirs.Add(destDir))
                        {
                            Directory.CreateDirectory(destDir);
                        }

                        entry.ExtractToFile(destPath, true);
                        extracted++;

                        if (onProgress != null && (extracted % 40 == 0 || i == totalEntries - 1))
                        {
                            double frac = totalEntries > 0 ? ((double)(i + 1) / (double)totalEntries) : 1.0;
                            int barVal = 550 + (int)Math.Round(frac * 450.0);
                            if (barVal > 1000) barVal = 1000;
                            int pct = (int)Math.Round(frac * 100.0);
                            onProgress(barVal, extracted,
                                string.Format("Распаковка: {0} / {1} ({2}%)", i + 1, totalEntries, pct));
                        }
                    }

                    if (onProgress != null)
                    {
                        onProgress(1000, extracted, string.Format("Распаковано файлов: {0}", extracted));
                    }
                }

                return extracted;
            }, ct);
        }

        private static string MapEntryToRelativeInterfacePath(string rawFullName)
        {
            if (string.IsNullOrEmpty(rawFullName)) return null;
            if (rawFullName.EndsWith("/") || rawFullName.EndsWith("\\")) return null;

            string norm = rawFullName.Replace('/', '\\');
            if (norm.IndexOf('\0') >= 0) return null;

            string[] parts = norm.Split(new char[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return null;

            int ifaceIdx = -1;
            for (int i = 0; i < parts.Length; i++)
            {
                string seg = parts[i];
                if (seg == "." || seg == ".." || seg.IndexOf(':') >= 0) return null;
                if (ifaceIdx < 0 && string.Equals(seg, "Interface", StringComparison.OrdinalIgnoreCase))
                {
                    ifaceIdx = i;
                }
            }

            if (ifaceIdx < 0 || ifaceIdx + 1 >= parts.Length) return null;
            if (string.Equals(parts[ifaceIdx + 1], "AddOns", StringComparison.OrdinalIgnoreCase)) return null;

            var sb = new StringBuilder();
            for (int i = ifaceIdx; i < parts.Length; i++)
            {
                if (sb.Length > 0) sb.Append(Path.DirectorySeparatorChar);
                sb.Append(parts[i]);
            }
            return sb.ToString();
        }

        public static bool EnsureHighTextures(string wowDir, bool ignoreRunningWow, out string note)
        {
            if (!ignoreRunningWow && BackupManager.IsWowRunning())
            {
                note = "Config.wtf пропущен (игра запущена; перезапустите и поставьте высокое качество текстур в настройках графики).";
                return false;
            }

            string configPath = Path.Combine(wowDir, "WTF\\Config.wtf");
            if (!File.Exists(configPath))
            {
                note = "WTF\\Config.wtf ещё не создан (появится после первого запуска игры).";
                return false;
            }

            string original = File.ReadAllText(configPath, Encoding.UTF8);
            var rxExact = new Regex(@"^\s*SET\s+graphicsTextureResolution\s+""2""\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            if (rxExact.IsMatch(original))
            {
                note = "В Config.wtf уже включено высокое качество текстур.";
                return true;
            }

            string newline = original.Contains("\r\n") ? "\r\n" : "\n";
            var rxAny = new Regex(@"^(\s*SET\s+graphicsTextureResolution\s+)""[^""]*""(.*)$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            string updated;
            if (rxAny.IsMatch(original))
            {
                updated = rxAny.Replace(original, "${1}\"2\"${2}");
            }
            else
            {
                string trimmed = original.TrimEnd('\r', '\n');
                updated = (trimmed.Length > 0 ? trimmed + newline : string.Empty) +
                          "SET graphicsTextureResolution \"2\"" + newline;
            }

            string backupPath = configPath + ".bak";
            File.WriteAllText(backupPath, original, new UTF8Encoding(false));
            File.WriteAllText(configPath, updated, new UTF8Encoding(false));

            note = "Config.wtf обновлён (graphicsTextureResolution = 2, резервная копия Config.wtf.bak).";
            return true;
        }

        public static int UninstallIcons(string wowDir)
        {
            int removed = 0;

            string iconsDir = Path.Combine(wowDir, "Interface\\Icons");
            if (Directory.Exists(iconsDir))
            {
                try
                {
                    removed += Directory.EnumerateFiles(iconsDir, "*", SearchOption.AllDirectories).Count();
                }
                catch { }
                Directory.Delete(iconsDir, true);
            }

            string hudDir = Path.Combine(wowDir, "Interface\\HUD");
            removed += DeleteIfExists(Path.Combine(hudDir, "UIActionBarC60.blp"));
            removed += DeleteIfExists(Path.Combine(hudDir, "UIActionBar2xC60.blp"));
            DeleteDirIfEmpty(hudDir);

            string buttonsDir = Path.Combine(wowDir, "Interface\\Buttons");
            if (Directory.Exists(buttonsDir))
            {
                string[] keyRingFiles = Directory.GetFiles(buttonsDir, "UI-Button-KeyRing*.blp", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < keyRingFiles.Length; i++)
                {
                    removed += DeleteIfExists(keyRingFiles[i]);
                }
                DeleteDirIfEmpty(buttonsDir);
            }

            string containerDir = Path.Combine(wowDir, "Interface\\ContainerFrame");
            removed += DeleteIfExists(Path.Combine(containerDir, "KeyRing-Bag-Icon.blp"));
            DeleteDirIfEmpty(containerDir);

            return removed;
        }

        private static int DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                return 1;
            }
            return 0;
        }

        private static void DeleteDirIfEmpty(string dir)
        {
            if (!Directory.Exists(dir)) return;
            try
            {
                if (!Directory.EnumerateFileSystemEntries(dir).Any())
                {
                    Directory.Delete(dir, false);
                }
            }
            catch { }
        }
    }
}
