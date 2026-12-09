using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("WoW Forever Toolkit")]
[assembly: AssemblyDescription("Очистка дублей/конфликтов аддонов и установка HD-иконок для WoW Forever")]
[assembly: AssemblyProduct("WoW Forever Toolkit")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace WowAddonCleanerSuite
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 8;

            string initialPath = null;
            string initialAddOns = null;
            int initialTab = 0;
            string justUpdatedTag = null;
            bool runSelfTest = false;
            string selfTestOut = null;
            string scanReportSpec = null;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i] ?? string.Empty;
                    if (arg.StartsWith("--path=", StringComparison.OrdinalIgnoreCase))
                    {
                        initialPath = arg.Substring("--path=".Length).Trim('"');
                    }
                    else if (arg.StartsWith("--addons=", StringComparison.OrdinalIgnoreCase))
                    {
                        initialAddOns = arg.Substring("--addons=".Length).Trim('"');
                    }
                    else if (arg.StartsWith("--tab=", StringComparison.OrdinalIgnoreCase))
                    {
                        string t = arg.Substring("--tab=".Length).Trim('"');
                        if (string.Equals(t, "icons", StringComparison.OrdinalIgnoreCase)) initialTab = 1;
                    }
                    else if (arg.StartsWith("--just-updated=", StringComparison.OrdinalIgnoreCase))
                    {
                        justUpdatedTag = arg.Substring("--just-updated=".Length).Trim('"');
                    }
                    else if (string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        runSelfTest = true;
                    }
                    else if (arg.StartsWith("--self-test=", StringComparison.OrdinalIgnoreCase))
                    {
                        runSelfTest = true;
                        selfTestOut = arg.Substring("--self-test=".Length).Trim('"');
                    }
                    else if (arg.StartsWith("--scan-report=", StringComparison.OrdinalIgnoreCase))
                    {
                        scanReportSpec = arg.Substring("--scan-report=".Length).Trim('"');
                    }
                }
            }

            if (runSelfTest)
            {
                return SelfTestRunner.Run(selfTestOut) ? 0 : 1;
            }

            if (!string.IsNullOrEmpty(scanReportSpec))
            {
                return SelfTestRunner.RunScanReport(scanReportSpec) ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(initialPath, initialAddOns, initialTab, justUpdatedTag));
            return 0;
        }
    }

    internal static class SelfTestRunner
    {
        public static bool Run(string outPath)
        {
            var log = new List<string>();
            bool allPass = true;
            string tempRoot = Path.Combine(Path.GetTempPath(), "WowToolkitSelfTest_" + Guid.NewGuid().ToString("N"));

            try
            {
                // --- AutoUpdater version parsing + GitHub check ---
                Version v1 = AppUpdater.ParseTagVersion("v1.0.0");
                Version v2 = AppUpdater.ParseTagVersion("v1.2.3-beta");
                bool verOk = (v1 == new Version(1, 0, 0) && v2 == new Version(1, 2, 3) && v2 > v1);
                log.Add((verOk ? "PASS" : "FAIL") + ": AutoUpdater.ParseTagVersion()");
                if (!verOk) allPass = false;

                AppUpdateInfo upd = AppUpdater.CheckLatestReleaseAsync().GetAwaiter().GetResult();
                log.Add(string.Format("INFO: AppUpdater.CheckLatestReleaseAsync() -> ok={0}, tag={1}, asset={2}, err={3}",
                    upd.CheckSucceeded, upd.TagName, upd.DownloadUrl ?? "<none>", upd.ErrorMessage ?? ""));

                // --- IconsEngine detection + release resolution + extract/config/uninstall ---
                string detectedWow = IconsCore.DetectWowForeverDir();
                log.Add(string.Format("PASS: IconsCore.DetectWowForeverDir() -> {0}", detectedWow ?? "<not found>"));

                ReleaseInfo rel = IconsCore.ResolveReleaseAssetsAsync().GetAwaiter().GetResult();
                bool relOk = rel != null &&
                             !string.IsNullOrEmpty(rel.BlackFrameUrl) && rel.BlackFrameUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                             !string.IsNullOrEmpty(rel.OriginalUrl) && rel.OriginalUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                log.Add((relOk ? "PASS" : "FAIL") + string.Format(": IconsCore.ResolveReleaseAssetsAsync() -> tag={0}, fromApi={1}", rel.TagName, rel.FromApi));
                if (!relOk) allPass = false;

                // --- Synthetic Icons + Addons test directory ---
                string aoDir = Path.Combine(tempRoot, "Interface\\AddOns");
                string keepDir = Path.Combine(aoDir, "KeepMe");
                string wtfDir = Path.Combine(tempRoot, "WTF");
                Directory.CreateDirectory(keepDir);
                Directory.CreateDirectory(wtfDir);

                string keepLua = Path.Combine(keepDir, "test.lua");
                File.WriteAllText(keepLua, "print('keep')", new UTF8Encoding(false));
                string configPath = Path.Combine(wtfDir, "Config.wtf");
                File.WriteAllText(configPath, "SET graphicsTextureResolution \"1\"\r\nSET sound \"1\"\r\n", new UTF8Encoding(false));

                string zipPath = Path.Combine(tempRoot, "icons_test.zip");
                using (ZipArchive z = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    WriteZipEntry(z, "INSTALL.md", "readme");
                    WriteZipEntry(z, "wrapper/Interface/Icons/spell_holy.blp", "ICON");
                    WriteZipEntry(z, "Interface/HUD/UIActionBarC60.blp", "HUD1");
                    WriteZipEntry(z, "Interface/Buttons/UI-Button-KeyRing.blp", "BTN1");
                    WriteZipEntry(z, "Interface/ContainerFrame/KeyRing-Bag-Icon.blp", "BAG1");
                    WriteZipEntry(z, "Interface/AddOns/Bad/evil.lua", "bad");
                    WriteZipEntry(z, "../outside.txt", "traversal");
                }

                int extracted = IconsCore.ExtractZipSafeAsync(zipPath, tempRoot, CancellationToken.None, null).GetAwaiter().GetResult();
                bool extOk = extracted == 4 &&
                             File.Exists(Path.Combine(tempRoot, "Interface\\Icons\\spell_holy.blp")) &&
                             File.Exists(Path.Combine(tempRoot, "Interface\\HUD\\UIActionBarC60.blp")) &&
                             File.Exists(Path.Combine(tempRoot, "Interface\\Buttons\\UI-Button-KeyRing.blp")) &&
                             File.Exists(Path.Combine(tempRoot, "Interface\\ContainerFrame\\KeyRing-Bag-Icon.blp")) &&
                             !File.Exists(Path.Combine(tempRoot, "INSTALL.md")) &&
                             !File.Exists(Path.Combine(aoDir, "Bad\\evil.lua")) &&
                             File.Exists(keepLua);
                log.Add((extOk ? "PASS" : "FAIL") + string.Format(": IconsCore.ExtractZipSafeAsync() extracted={0}", extracted));
                if (!extOk) allPass = false;

                string texNote;
                bool texOk = IconsCore.EnsureHighTextures(tempRoot, true, out texNote) &&
                             File.ReadAllText(configPath).IndexOf("SET graphicsTextureResolution \"2\"", StringComparison.OrdinalIgnoreCase) >= 0 &&
                             File.Exists(configPath + ".bak");
                log.Add((texOk ? "PASS" : "FAIL") + ": IconsCore.EnsureHighTextures()");
                if (!texOk) allPass = false;

                IconsCore.UninstallIcons(tempRoot);
                bool unOk = !Directory.Exists(Path.Combine(tempRoot, "Interface\\Icons")) &&
                            !Directory.Exists(Path.Combine(tempRoot, "Interface\\HUD")) &&
                            File.Exists(keepLua) &&
                            File.Exists(configPath);
                log.Add((unOk ? "PASS" : "FAIL") + ": IconsCore.UninstallIcons()");
                if (!unOk) allPass = false;

                // --- AddonAnalyzer + BackupManager synthetic tests ---
                CreateSyntheticAddon(aoDir, "FooAddon", "Foo Title", "Copy 1", null, null);
                CreateSyntheticAddon(aoDir, "FooAddon-main", "Foo Title", "Copy 2", null, null);
                CreateSyntheticAddon(aoDir, "WaylaidCrateHelper", "Waylaid Crate Helper", "waylaid crate cost", null, "SLASH_W1 = \"/waylaid\"");
                CreateSyntheticAddon(aoDir, "WaylaidHelper", "Waylaid Helper", "waylaid crate price", null, "SLASH_W2 = \"/waylaid\"");
                CreateSyntheticAddon(aoDir, "BigMod", "Big Mod", "core", null, null);
                CreateSyntheticAddon(aoDir, "BigMod_Data", "Big Mod Data", "data", "BigMod", null);
                CreateSyntheticAddon(aoDir, "VoicePack", "Voice EN", "en audio", null, null);
                CreateSyntheticAddon(aoDir, "VoicePack_ruRU", "Voice RU", "ru audio", null, null);
                CreateSyntheticAddon(aoDir, "OldStub", "Old Stub", "This folder never loads.", null, null);

                List<AddonInfo> scanned = AnalyzerEngine.ScanAddOns(aoDir);
                List<ConflictGroup> groups = AnalyzerEngine.AnalyzeConflicts(scanned);

                bool hasExact = groups.Any(g => g.Severity == ConflictSeverity.ExactDuplicate && g.Members.Any(m => m.FolderName == "FooAddon") && g.Members.Any(m => m.FolderName == "FooAddon-main"));
                bool hasSlash = groups.Any(g => g.Severity == ConflictSeverity.DirectConflict && g.Reason.IndexOf("/waylaid", StringComparison.OrdinalIgnoreCase) >= 0);
                AddonInfo bigMod = scanned.FirstOrDefault(a => a.FolderName == "BigMod");
                AddonInfo bigChild = scanned.FirstOrDefault(a => a.FolderName == "BigMod_Data");
                bool childOk = bigMod != null && bigChild != null && bigChild.ParentAddon == bigMod &&
                               !groups.Any(g => g.Members.Any(m => m.FolderName == "BigMod") && g.Members.Any(m => m.FolderName == "BigMod_Data"));
                bool hasLocale = groups.Any(g => g.IsBilingualPack && g.Members.Any(m => m.FolderName == "VoicePack_ruRU"));
                bool hasStub = groups.Any(g => !g.IsBilingualPack && g.Severity == ConflictSeverity.LocaleOrCleanup && g.Members.Any(m => m.FolderName == "OldStub"));

                int moved;
                string batchDir = BackupManager.BackupAndRemove(aoDir, new List<AddonInfo> { bigMod }, true, out moved);
                List<BackupBatch> batches = BackupManager.ListBackups(aoDir);
                int restored = batches.Count == 1 ? BackupManager.RestoreBatch(aoDir, batches[0], batches[0].AddonFolders) : 0;
                bool backupOk = (moved == 2 && restored == 2 && Directory.Exists(Path.Combine(aoDir, "BigMod_Data")));

                bool analyzerOk = hasExact && hasSlash && childOk && hasLocale && hasStub && backupOk;
                log.Add((analyzerOk ? "PASS" : "FAIL") + string.Format(
                    ": AnalyzerEngine & BackupManager (exact={0}, slash={1}, child={2}, locale={3}, stub={4}, backup={5})",
                    hasExact, hasSlash, childOk, hasLocale, hasStub, backupOk));
                if (!analyzerOk) allPass = false;
            }
            catch (Exception ex)
            {
                allPass = false;
                log.Add("EXCEPTION: " + ex.ToString());
            }
            finally
            {
                try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
            }

            log.Add(allPass ? "RESULT: ALL SELF-TESTS PASSED" : "RESULT: FAILED");
            string report = string.Join(Environment.NewLine, log.ToArray()) + Environment.NewLine;

            if (!string.IsNullOrEmpty(outPath))
            {
                string dir = Path.GetDirectoryName(outPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(outPath, report, new UTF8Encoding(true));
            }
            else
            {
                Console.Write(report);
            }
            return allPass;
        }

        public static bool RunScanReport(string spec)
        {
            string[] parts = spec.Split(new char[] { '|' }, 2);
            string addonsDir = AnalyzerEngine.NormalizeAddOnsDir(parts[0]);
            string outPath = parts.Length > 1 ? parts[1] : null;

            List<AddonInfo> addons = AnalyzerEngine.ScanAddOns(addonsDir);
            List<ConflictGroup> groups = AnalyzerEngine.AnalyzeConflicts(addons);

            var sb = new StringBuilder();
            sb.AppendLine(string.Format("AddOnsDir: {0}", addonsDir));
            sb.AppendLine(string.Format("Total: {0}, Top-level: {1}, Groups: {2}", addons.Count, addons.Count(a => a.ParentAddon == null), groups.Count));
            for (int i = 0; i < groups.Count; i++)
            {
                sb.AppendLine(string.Format("  [{0}] {1} ({2})", groups[i].Severity, groups[i].Title, groups[i].Members.Count));
            }
            if (!string.IsNullOrEmpty(outPath)) File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));
            else Console.Write(sb.ToString());
            return true;
        }

        private static void WriteZipEntry(ZipArchive archive, string name, string content)
        {
            ZipArchiveEntry e = archive.CreateEntry(name);
            using (Stream s = e.Open())
            using (var w = new StreamWriter(s, new UTF8Encoding(false))) w.Write(content);
        }

        private static void CreateSyntheticAddon(string aoDir, string folder, string title, string notes, string deps, string lua)
        {
            string dir = Path.Combine(aoDir, folder);
            Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            sb.AppendLine("## Interface: 16001");
            sb.AppendLine("## Title: " + title);
            if (!string.IsNullOrEmpty(notes)) sb.AppendLine("## Notes: " + notes);
            if (!string.IsNullOrEmpty(deps)) sb.AppendLine("## Dependencies: " + deps);
            sb.AppendLine(folder + ".lua");
            File.WriteAllText(Path.Combine(dir, folder + ".toc"), sb.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, folder + ".lua"), lua ?? string.Empty, new UTF8Encoding(false));
        }
    }
}
