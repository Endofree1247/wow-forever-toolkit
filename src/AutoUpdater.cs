using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WowAddonCleanerSuite
{
    public class AppUpdateInfo
    {
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string TagName { get; set; }
        public string HtmlUrl { get; set; }
        public string DownloadUrl { get; set; }
        public long DownloadSize { get; set; }
        public string ReleaseNotes { get; set; }
        public bool IsUpdateAvailable { get; set; }
        public bool CheckSucceeded { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class AppUpdater
    {
        public const string CurrentVersion = "1.6.0";
        public const string RepoOwner = "Endofree1247";
        public const string RepoName = "wow-forever-toolkit";
        public const string RepoUrl = "https://github.com/Endofree1247/wow-forever-toolkit";
        public const string ExeAssetName = "WowForeverToolkit.exe";
        private const string LatestApiUrl =
            "https://api.github.com/repos/Endofree1247/wow-forever-toolkit/releases/latest";

        public static Version ParseTagVersion(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return new Version(0, 0, 0, 0);
            Match m = Regex.Match(tag.Trim(), @"(\d+\.\d+(?:\.\d+){0,2})");
            if (m.Success)
            {
                Version parsed;
                if (Version.TryParse(m.Groups[1].Value, out parsed))
                {
                    return parsed;
                }
            }
            return new Version(0, 0, 0, 0);
        }

        public static async Task<AppUpdateInfo> CheckLatestReleaseAsync()
        {
            var info = new AppUpdateInfo
            {
                CurrentVersion = CurrentVersion,
                LatestVersion = CurrentVersion,
                TagName = "v" + CurrentVersion,
                HtmlUrl = RepoUrl + "/releases",
                CheckSucceeded = false
            };

            try
            {
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(12);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("WowForeverToolkit/" + CurrentVersion);
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

                    HttpResponseMessage resp = await client.GetAsync(LatestApiUrl).ConfigureAwait(false);
                    resp.EnsureSuccessStatusCode();
                    string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                    var serializer = new JavaScriptSerializer();
                    serializer.MaxJsonLength = 4 * 1024 * 1024;
                    var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
                    if (root == null)
                    {
                        info.ErrorMessage = "Пустой ответ от GitHub API.";
                        return info;
                    }

                    object tagObj;
                    if (root.TryGetValue("tag_name", out tagObj) && tagObj is string && !string.IsNullOrEmpty((string)tagObj))
                    {
                        info.TagName = (string)tagObj;
                        info.LatestVersion = info.TagName.TrimStart('v', 'V');
                    }

                    object htmlObj;
                    if (root.TryGetValue("html_url", out htmlObj) && htmlObj is string && !string.IsNullOrEmpty((string)htmlObj))
                    {
                        info.HtmlUrl = (string)htmlObj;
                    }

                    object bodyObj;
                    if (root.TryGetValue("body", out bodyObj) && bodyObj is string)
                    {
                        info.ReleaseNotes = (string)bodyObj;
                    }

                    object assetsObj;
                    if (root.TryGetValue("assets", out assetsObj) && assetsObj is IEnumerable)
                    {
                        string preferredUrl = null;
                        long preferredSize = 0;
                        string anyExeUrl = null;
                        long anyExeSize = 0;

                        foreach (object item in (IEnumerable)assetsObj)
                        {
                            var asset = item as Dictionary<string, object>;
                            if (asset == null) continue;
                            string name = asset.ContainsKey("name") ? asset["name"] as string : null;
                            string url = asset.ContainsKey("browser_download_url") ? asset["browser_download_url"] as string : null;
                            long sz = asset.ContainsKey("size") && asset["size"] != null ? Convert.ToInt64(asset["size"]) : 0L;
                            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) continue;

                            if (string.Equals(name, ExeAssetName, StringComparison.OrdinalIgnoreCase))
                            {
                                preferredUrl = url;
                                preferredSize = sz;
                                break;
                            }
                            if (anyExeUrl == null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                anyExeUrl = url;
                                anyExeSize = sz;
                            }
                        }

                        if (!string.IsNullOrEmpty(preferredUrl))
                        {
                            info.DownloadUrl = preferredUrl;
                            info.DownloadSize = preferredSize;
                        }
                        else if (!string.IsNullOrEmpty(anyExeUrl))
                        {
                            info.DownloadUrl = anyExeUrl;
                            info.DownloadSize = anyExeSize;
                        }
                    }

                    Version curVer = ParseTagVersion(CurrentVersion);
                    Version remVer = ParseTagVersion(info.TagName);
                    info.IsUpdateAvailable = remVer > curVer && !string.IsNullOrEmpty(info.DownloadUrl);
                    info.CheckSucceeded = true;
                }
            }
            catch (Exception ex)
            {
                info.ErrorMessage = ex.Message;
            }

            return info;
        }

        public static async Task DownloadAndApplyUpdateAsync(
            AppUpdateInfo info,
            string currentExePath,
            CancellationToken ct,
            Action<int, string> onProgress)
        {
            if (info == null || string.IsNullOrEmpty(info.DownloadUrl))
            {
                throw new InvalidOperationException("Ссылка на скачивание новой версии не найдена в релизе.");
            }

            string newExePath = currentExePath + ".new";
            string oldExePath = currentExePath + ".old";

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromMinutes(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("WowForeverToolkit/" + CurrentVersion);

                using (HttpResponseMessage resp = await client.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
                {
                    resp.EnsureSuccessStatusCode();
                    long? cl = resp.Content.Headers.ContentLength;
                    long total = (cl.HasValue && cl.Value > 0) ? cl.Value : info.DownloadSize;

                    byte[] buffer = new byte[64 * 1024];
                    using (Stream netStream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var fs = new FileStream(newExePath, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, true))
                    {
                        long totalRead = 0L;
                        while (true)
                        {
                            int read = await netStream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
                            if (read <= 0) break;
                            await fs.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                            totalRead += read;

                            if (onProgress != null)
                            {
                                int pct = total > 0 ? (int)Math.Min(100L, Math.Round((totalRead * 100.0) / total)) : 0;
                                string msg = total > 0
                                    ? string.Format("Скачивание обновления {0}: {1}% ({2:F1} / {3:F1} КБ)",
                                        info.TagName, pct, totalRead / 1024.0, total / 1024.0)
                                    : string.Format("Скачивание обновления {0}: {1:F1} КБ", info.TagName, totalRead / 1024.0);
                                onProgress(pct, msg);
                            }
                        }
                        await fs.FlushAsync(ct).ConfigureAwait(false);
                    }
                }
            }

            // Verify PE DOS MZ header and minimum size
            var fi = new FileInfo(newExePath);
            if (!fi.Exists || fi.Length < 30 * 1024)
            {
                try { File.Delete(newExePath); } catch { }
                throw new InvalidDataException("Скачанный файл обновления повреждён или слишком мал.");
            }
            using (var checkFs = new FileStream(newExePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] magic = new byte[2];
                int r = checkFs.Read(magic, 0, 2);
                if (r < 2 || magic[0] != 0x4D || magic[1] != 0x5A)
                {
                    try { File.Delete(newExePath); } catch { }
                    throw new InvalidDataException("Скачанный файл не является корректным Windows .exe.");
                }
            }

            int pid = Process.GetCurrentProcess().Id;
            string psScript = BuildPowerShellSwapScript(pid, currentExePath, newExePath, oldExePath, info.TagName, true);
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));

            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded,
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }

        private static string EscapePsSingle(string s)
        {
            return (s ?? string.Empty).Replace("'", "''");
        }

        internal static string BuildPowerShellSwapScript(int pid, string curExe, string newExe, string oldExe, string tag)
        {
            return BuildPowerShellSwapScript(pid, curExe, newExe, oldExe, tag, true);
        }

        internal static string BuildPowerShellSwapScript(int pid, string curExe, string newExe, string oldExe, string tag, bool launchAfter)
        {
            var sb = new StringBuilder();
            sb.Append("$ErrorActionPreference = 'Stop';");
            sb.AppendFormat("$pidToWait = {0};", pid);
            sb.AppendFormat("$cur = '{0}';", EscapePsSingle(curExe));
            sb.AppendFormat("$new = '{0}';", EscapePsSingle(newExe));
            sb.AppendFormat("$old = '{0}';", EscapePsSingle(oldExe));
            sb.AppendFormat("$tag = '{0}';", EscapePsSingle(tag));
            sb.Append("if ($pidToWait -gt 0) { for ($i = 0; $i -lt 60; $i++) { if (-not (Get-Process -Id $pidToWait -ErrorAction SilentlyContinue)) { break }; Start-Sleep -Milliseconds 250 }; Start-Sleep -Milliseconds 300 };");
            sb.Append("$swapped = $false;");
            sb.Append("for ($j = 0; $j -lt 40; $j++) { try { if ([System.IO.File]::Exists($old)) { [System.IO.File]::Delete($old) }; if ([System.IO.File]::Exists($cur)) { [System.IO.File]::Move($cur, $old) }; [System.IO.File]::Move($new, $cur); $swapped = $true; break } catch { try { if ((-not [System.IO.File]::Exists($cur)) -and [System.IO.File]::Exists($old)) { [System.IO.File]::Move($old, $cur) } } catch {}; Start-Sleep -Milliseconds 300 } };");
            sb.Append("if ((-not $swapped) -and [System.IO.File]::Exists($new)) { for ($k = 0; $k -lt 5; $k++) { try { [System.IO.File]::Copy($new, $cur, $true); try { [System.IO.File]::Delete($new) } catch {}; $swapped = $true; break } catch { Start-Sleep -Milliseconds 300 } } };");
            if (launchAfter)
            {
                sb.Append("if ([System.IO.File]::Exists($cur)) { if ($swapped) { Start-Process -FilePath $cur -ArgumentList ('--just-updated=' + $tag) } else { Start-Process -FilePath $cur } };");
            }
            sb.Append("Start-Sleep -Milliseconds 800; try { if ([System.IO.File]::Exists($old)) { [System.IO.File]::Delete($old) } } catch {}");
            return sb.ToString();
        }
    }
}
