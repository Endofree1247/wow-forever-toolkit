using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Близкие Тралла")]
[assembly: AssemblyDescription("Набор утилит гильдии «Близкие Тралла» для WoW Forever: очистка аддонов, шрифты и кириллица, калькулятор макросов, твикер FPS/CVar/WTF, HD-иконки и кликер")]
[assembly: AssemblyProduct("Близкие Тралла")]
[assembly: AssemblyVersion("1.6.1.0")]
[assembly: AssemblyFileVersion("1.6.1.0")]

namespace WowAddonCleanerSuite
{
    public enum AppView
    {
        Home,
        Addons,
        Fonts,
        Macros,
        Tweaks,
        Icons,
        Clicker,
        WritRoute
    }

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
            AppView initialView = AppView.Home;
            int initialSubTab = 0;
            string initialMacroScreen = null;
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
                    else if (arg.StartsWith("--view=", StringComparison.OrdinalIgnoreCase))
                    {
                        string v = arg.Substring("--view=".Length).Trim('"').ToLowerInvariant();
                        if (v == "addons") initialView = AppView.Addons;
                        else if (v == "fonts") { initialView = AppView.Fonts; initialSubTab = 0; }
                        else if (v == "clientfonts") { initialView = AppView.Fonts; initialSubTab = 1; }
                        else if (v == "macros") { initialView = AppView.Macros; initialMacroScreen = null; }
                        else if (v == "macros-paladin") { initialView = AppView.Macros; initialMacroScreen = "paladin"; }
                        else if (v == "macros-paladin-list") { initialView = AppView.Macros; initialMacroScreen = "paladin-list"; }
                        else if (v == "macros-paladin-popular") { initialView = AppView.Macros; initialMacroScreen = "paladin-popular"; }
                        else if (v == "macros-seq") { initialView = AppView.Macros; initialMacroScreen = "seq"; }
                        else if (v == "tweaks") { initialView = AppView.Tweaks; initialSubTab = 0; }
                        else if (v == "maintenance") { initialView = AppView.Tweaks; initialSubTab = 1; }
                        else if (v == "icons") initialView = AppView.Icons;
                        else if (v == "clicker") initialView = AppView.Clicker;
                        else if (v == "writroute") initialView = AppView.WritRoute;
                        else initialView = AppView.Home;
                    }
                    else if (arg.StartsWith("--tab=", StringComparison.OrdinalIgnoreCase))
                    {
                        string t = arg.Substring("--tab=".Length).Trim('"').ToLowerInvariant();
                        if (t == "icons") initialView = AppView.Icons;
                        else if (t == "addons") initialView = AppView.Addons;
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

            try
            {
                string leftoverOld = Application.ExecutablePath + ".old";
                if (File.Exists(leftoverOld)) File.Delete(leftoverOld);
            }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(initialPath, initialAddOns, initialView, initialSubTab, initialMacroScreen, justUpdatedTag));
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
                // 1. AutoUpdater version parsing + live GitHub release check
                Version v1 = AppUpdater.ParseTagVersion("v1.0.0");
                Version v2 = AppUpdater.ParseTagVersion("v1.1.0");
                Version v3 = AppUpdater.ParseTagVersion("v1.2.3-beta");
                bool verOk = (v1 == new Version(1, 0, 0) && v2 == new Version(1, 1, 0) && v2 > v1 && v3 > v2);
                log.Add((verOk ? "PASS" : "FAIL") + ": AutoUpdater.ParseTagVersion()");
                if (!verOk) allPass = false;

                AppUpdateInfo upd = AppUpdater.CheckLatestReleaseAsync().GetAwaiter().GetResult();
                log.Add(string.Format("INFO: AppUpdater.CheckLatestReleaseAsync() -> ok={0}, tag={1}, asset={2}, err={3}",
                    upd.CheckSucceeded, upd.TagName, upd.DownloadUrl ?? "<none>", upd.ErrorMessage ?? ""));

                // 1b. Self-updater locked-exe + Cyrillic+brackets swap test
                string swapDir = Path.Combine(tempRoot, "Тест Обновления [v1]");
                Directory.CreateDirectory(swapDir);
                string curSwapExe = Path.Combine(swapDir, "app.exe");
                string newSwapExe = curSwapExe + ".new";
                string oldSwapExe = curSwapExe + ".old";
                File.WriteAllText(curSwapExe, "OLD", Encoding.UTF8);
                File.WriteAllText(newSwapExe, "NEW", Encoding.UTF8);

                var lockStream = new FileStream(curSwapExe, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                var lockReady = new ManualResetEventSlim(false);
                var lockReleaser = new Thread(delegate()
                {
                    lockReady.Set();
                    Thread.Sleep(450);
                    try { lockStream.Dispose(); } catch { }
                });
                lockReleaser.IsBackground = true;
                lockReleaser.Start();
                lockReady.Wait();

                string swapPs = AppUpdater.BuildPowerShellSwapScript(0, curSwapExe, newSwapExe, oldSwapExe, "v1.3.1", false);
                string swapEncoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(swapPs));
                var swapPsi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + swapEncoded,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                int swapExit = -1;
                using (Process swapProc = Process.Start(swapPsi))
                {
                    if (swapProc != null && swapProc.WaitForExit(15000)) swapExit = swapProc.ExitCode;
                }
                lockReleaser.Join(2000);
                bool swapOk = (swapExit == 0) &&
                              File.Exists(curSwapExe) &&
                              string.Equals(File.ReadAllText(curSwapExe, Encoding.UTF8), "NEW", StringComparison.Ordinal) &&
                              !File.Exists(newSwapExe) &&
                              !File.Exists(oldSwapExe);
                log.Add((swapOk ? "PASS" : "FAIL") + string.Format(": AutoUpdater.SwapLockedCyrillicPath() (exit={0})", swapExit));
                if (!swapOk) allPass = false;

                // 2. ClickerEngine unit checks
                bool wowWinOk = Win32.IsWowWindow("World of Warcraft", "GxWindowClass", "Wow.exe") &&
                                !Win32.IsWowWindow("Блокнот", "Notepad", "notepad.exe");
                bool lparamOk = Win32.MakeLParam(0x1Cu, false) == new IntPtr(0x001C0001) &&
                                Win32.MakeLParam(0x1Cu, true) == new IntPtr(unchecked((int)0xC01C0001));
                List<WindowInfo> listed = Win32.ListWindows((uint)Process.GetCurrentProcess().Id);
                bool clickerOk = wowWinOk && lparamOk && listed != null;
                log.Add((clickerOk ? "PASS" : "FAIL") + string.Format(
                    ": ClickerEngine (wowWin={0}, lparam={1}, windows={2})",
                    wowWinOk, lparamOk, listed != null ? listed.Count : -1));
                if (!clickerOk) allPass = false;

                // 2b. MacroBuilder unit checks (Mouseover, Modifier+Rank, Mouseover+Modifier)
                MacroBuildResult m1 = MacroBuilder.Build(new MacroSpec
                {
                    Mode = MacroMode.MouseoverOnly,
                    TargetType = MacroTargetType.FriendlyHelp,
                    BaseSpell = "Очищение",
                    IncludeShowTooltip = true,
                    IncludeStopCasting = true,
                    FallbackSelfPlayer = true
                });
                bool m1Ok = m1.MacroText.IndexOf("#showtooltip", StringComparison.Ordinal) >= 0 &&
                            m1.MacroText.IndexOf("/stopcasting", StringComparison.Ordinal) >= 0 &&
                            m1.MacroText.IndexOf("[@mouseover,help,nodead][help,nodead][@player] Очищение", StringComparison.Ordinal) >= 0;

                MacroBuildResult m2 = MacroBuilder.Build(new MacroSpec
                {
                    Mode = MacroMode.ModifierOnly,
                    RankLocale = MacroRankLocale.RussianUroven,
                    BaseSpell = "Свет небес",
                    BaseRank = "4",
                    Mod1Key = "shift",
                    Mod1Spell = "",
                    Mod1Rank = "1",
                    IncludeShowTooltip = true
                });
                bool m2Ok = m2.MacroText.IndexOf("[mod:shift] Свет небес(Уровень 1); Свет небес(Уровень 4)", StringComparison.Ordinal) >= 0;

                MacroBuildResult m3 = MacroBuilder.Build(new MacroSpec
                {
                    Mode = MacroMode.MouseoverAndModifier,
                    TargetType = MacroTargetType.FriendlyHelp,
                    RankLocale = MacroRankLocale.RussianUroven,
                    BaseSpell = "Вспышка света",
                    Mod1Key = "shift",
                    Mod1Spell = "Свет небес",
                    Mod2Key = "alt",
                    Mod2Spell = "Очищение",
                    IncludeShowTooltip = true,
                    FallbackSelfPlayer = true
                });
                MacroBuildResult m4 = MacroBuilder.Build(new MacroSpec
                {
                    Mode = MacroMode.MouseoverAndModifier,
                    TargetType = MacroTargetType.FriendlyHelp,
                    RankLocale = MacroRankLocale.RussianUroven,
                    BaseSpell = "Свет небес",
                    Mod1Key = "shift",
                    Mod1Spell = "",
                    Mod1Rank = "1",
                    IncludeShowTooltip = true,
                    FallbackSelfPlayer = true
                });
                bool m3Ok = m3.CharCount <= 255 && !m3.ExceedsWowLimit &&
                            !string.IsNullOrEmpty(m3.ExplanationText) &&
                            m3.ExplanationText.IndexOf("Shift", StringComparison.Ordinal) >= 0 &&
                            m3.MacroText.IndexOf("[mod:shift,@mouseover,help,nodead][mod:shift,help,nodead][mod:shift,@player] Свет небес", StringComparison.Ordinal) >= 0 &&
                            m3.MacroText.IndexOf("[mod:alt,@mouseover,help,nodead][mod:alt,help,nodead][mod:alt,@player] Очищение", StringComparison.Ordinal) >= 0 &&
                            m4.CharCount <= 255 && !m4.ExceedsWowLimit &&
                            m4.MacroText.IndexOf("[mod:shift,@mouseover,help,nodead][mod:shift,help,nodead][mod:shift,@player] Свет небес(Уровень 1)", StringComparison.Ordinal) >= 0;

                // Validate CastSequence mode + explanation
                MacroBuildResult mSeq = MacroBuilder.Build(new MacroSpec
                {
                    Mode = MacroMode.CastSequence,
                    TargetType = MacroTargetType.EnemyHarm,
                    RankLocale = MacroRankLocale.RussianUroven,
                    SequenceSteps = new List<SequenceStep>
                    {
                        new SequenceStep("Порча", ""),
                        new SequenceStep("Проклятие агонии", "2")
                    },
                    ResetOnTarget = true,
                    ResetOnCombat = true,
                    ResetSeconds = 10,
                    ResetModKey = "shift",
                    SequenceUseMouseover = true,
                    IncludeShowTooltip = true
                });
                bool seqOk = mSeq.CharCount <= 255 && !mSeq.ExceedsWowLimit &&
                             mSeq.MacroText.IndexOf("/castsequence [@mouseover,harm,nodead][harm,nodead] reset=target/combat/10/shift Порча, Проклятие агонии(Уровень 2)", StringComparison.Ordinal) >= 0 &&
                             !string.IsNullOrEmpty(mSeq.ExplanationText) &&
                             mSeq.ExplanationText.IndexOf("Очередь", StringComparison.Ordinal) >= 0;

                // Validate all 9 classes (12 spells + 4 presets each <= 255 chars + scenario explanation)
                List<WowClassProfile> profiles = MacroBuilder.GetAllClassProfiles();
                string[] classNames = MacroBuilder.GetClassNames();
                bool presetsOk = (classNames.Length == 9 && profiles.Count == 9);
                for (int ci = 0; ci < classNames.Length; ci++)
                {
                    if (ci < profiles.Count && profiles[ci].Spells.Count < 10) presetsOk = false;
                    List<ClassMacroPreset> cps = MacroBuilder.GetPresetsForClass(classNames[ci]);
                    if (cps.Count < 4) presetsOk = false;
                    for (int pi = 0; pi < cps.Count; pi++)
                    {
                        MacroBuildResult pr = MacroBuilder.Build(cps[pi].Spec);
                        if (string.IsNullOrEmpty(pr.MacroText) || pr.ExceedsWowLimit || string.IsNullOrEmpty(pr.ExplanationText))
                        {
                            presetsOk = false;
                        }
                    }
                }

                bool macroOk = m1Ok && m2Ok && m3Ok && seqOk && presetsOk;
                log.Add((macroOk ? "PASS" : "FAIL") + string.Format(
                    ": MacroBuilder (mouseover={0}, modRank={1}, combo={2}, castSeq={3}, spellbook9={4}, seqLen={5})",
                    m1Ok, m2Ok, m3Ok, seqOk, presetsOk, mSeq.CharCount));
                if (!macroOk) allPass = false;

                int popCount;
                string popErr;
                bool popOk = PopularMacrosCatalog.ValidateAll(out popCount, out popErr) && popCount == 63 && string.IsNullOrEmpty(popErr);
                log.Add((popOk ? "PASS" : "FAIL") + string.Format(": PopularMacrosCatalog.ValidateAll() (count={0}, err={1})", popCount, popErr ?? ""));
                if (!popOk) allPass = false;

                // 2c. BlpDecoder synthetic BLP2 + real file check
                byte[] synBlp = new byte[148 + 1024 + 64];
                synBlp[0] = (byte)'B'; synBlp[1] = (byte)'L'; synBlp[2] = (byte)'P'; synBlp[3] = (byte)'2';
                synBlp[4] = 1; // version 1 LE
                synBlp[8] = 3; // uncompressed BGRA
                synBlp[9] = 8; // alphaDepth 8
                synBlp[12] = 4; synBlp[16] = 4; // 4x4
                // mip0 offset = 1172 (0x0494), size = 64
                synBlp[20] = 0x94; synBlp[21] = 0x04;
                synBlp[84] = 64;
                synBlp[1172] = 10; synBlp[1173] = 20; synBlp[1174] = 200; synBlp[1175] = 255;

                bool blpOk = false;
                using (System.Drawing.Bitmap b = BlpDecoder.DecodeBlpBytes(synBlp, 32))
                {
                    if (b != null && b.Width == 32 && b.Height == 32) blpOk = true;
                }
                log.Add((blpOk ? "PASS" : "FAIL") + ": BlpDecoder.DecodeBlpBytes()");
                if (!blpOk) allPass = false;

                // 3. IconsEngine detection + release resolution + synthetic zip extract/config/uninstall
                string detectedWow = IconsCore.DetectWowForeverDir();
                log.Add(string.Format("PASS: IconsCore.DetectWowForeverDir() -> {0}", detectedWow ?? "<not found>"));
                if (!string.IsNullOrEmpty(detectedWow))
                {
                    string realBlp = Path.Combine(detectedWow, "Interface\\Icons\\spell_holy_holybolt.blp");
                    if (File.Exists(realBlp))
                    {
                        using (System.Drawing.Bitmap rb = BlpDecoder.DecodeBlpFile(realBlp, 48))
                        {
                            bool realOk = (rb != null && rb.Width == 48 && rb.Height == 48);
                            log.Add((realOk ? "PASS" : "FAIL") + ": BlpDecoder.DecodeBlpFile(spell_holy_holybolt.blp)");
                            if (!realOk) allPass = false;
                        }
                    }
                }

                ReleaseInfo rel = IconsCore.ResolveReleaseAssetsAsync().GetAwaiter().GetResult();
                bool relOk = rel != null &&
                             !string.IsNullOrEmpty(rel.BlackFrameUrl) && rel.BlackFrameUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                             !string.IsNullOrEmpty(rel.OriginalUrl) && rel.OriginalUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                log.Add((relOk ? "PASS" : "FAIL") + string.Format(": IconsCore.ResolveReleaseAssetsAsync() -> tag={0}, fromApi={1}", rel.TagName, rel.FromApi));
                if (!relOk) allPass = false;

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

                // 4. FontFixEngine synthetic TrueType cmap + patch + selective rollback tests
                byte[] ttfLatinOnly = BuildSyntheticTtfCmap(new int[] { 0x0041, 0x0061, 0xFFFF }, new int[] { 0x005A, 0x007A, 0xFFFF });
                byte[] ttfLatinAndCyr = BuildSyntheticTtfCmap(new int[] { 0x0041, 0x0061, 0x0410, 0xFFFF }, new int[] { 0x005A, 0x007A, 0x044F, 0xFFFF });
                byte[] ttfIconsOnly = BuildSyntheticTtfCmap(new int[] { 0xE000, 0xFFFF }, new int[] { 0xE050, 0xFFFF });

                bool cmapOk = FontFixEngine.InspectFontBytes(ttfLatinOnly, "CustomFont.ttf") == TtfGlyphStatus.MissingCyrillic &&
                              FontFixEngine.InspectFontBytes(ttfLatinAndCyr, "NormalFont.ttf") == TtfGlyphStatus.SupportsCyrillic &&
                              FontFixEngine.InspectFontBytes(ttfIconsOnly, "Glyphs.ttf") == TtfGlyphStatus.IconOrSymbol;

                string fontAddonDir = Path.Combine(aoDir, "FontTestMod");
                Directory.CreateDirectory(fontAddonDir);
                string ttfPath = Path.Combine(fontAddonDir, "LatinOnly.ttf");
                File.WriteAllBytes(ttfPath, ttfLatinOnly);
                string fontLuaPath = Path.Combine(fontAddonDir, "FontTestMod.lua");
                string origLua =
                    "local f1 = \"Fonts\\\\FRIZQT__.TTF\"\r\n" +
                    "local f2 = \"Fonts\\\\MORPHEUS.TTF\"\r\n" +
                    "local f3 = \"Fonts\\\\FRIZQT___CYR.TTF\"\r\n" +
                    "local f4 = \"Interface\\\\AddOns\\\\FontTestMod\\\\LatinOnly.ttf\"\r\n";
                File.WriteAllText(fontLuaPath, origLua, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(fontAddonDir, "FontTestMod.toc"), "## Interface: 16001\r\n## Title: FontTestMod\r\nFontTestMod.lua\r\n", new UTF8Encoding(false));

                List<AddonFontReport> fontReports = FontFixEngine.ScanForFontIssues(aoDir, null);
                AddonFontReport fRep = fontReports.FirstOrDefault(r => r.AddonFolder == "FontTestMod");
                bool scanFontOk = fRep != null && fRep.MissingCyrillicFonts.Count == 1 && fRep.TotalBuiltinHits == 2 && fRep.TotalCustomHits == 1;

                var fOpts = new FontFixOptions
                {
                    TargetMode = FontTargetMode.WowCyrillicDefault,
                    PatchLuaXml = true,
                    ReplaceTtfBinaries = true
                };
                FontFixResult fixRes = FontFixEngine.ApplyFixes(aoDir, new List<AddonFontReport> { fRep }, fOpts, null);
                string patchedLua = File.ReadAllText(fontLuaPath, new UTF8Encoding(false));
                bool patchFontOk = fixRes != null && fixRes.FixedAddonsCount == 1 &&
                                   patchedLua.IndexOf("Fonts\\\\FRIZQT___CYR.TTF", StringComparison.Ordinal) >= 0 &&
                                   patchedLua.IndexOf("Fonts\\\\MORPHEUS_CYR.TTF", StringComparison.Ordinal) >= 0 &&
                                   patchedLua.IndexOf("Fonts\\\\FRIZQT__.TTF", StringComparison.Ordinal) < 0 &&
                                   patchedLua.IndexOf("LatinOnly.ttf", StringComparison.Ordinal) < 0 &&
                                   patchedLua.IndexOf("FRIZQT___CYR_CYR", StringComparison.Ordinal) < 0;

                List<FontBackupBatch> fontBackups = FontFixEngine.ListBackups(aoDir);
                int fRestored = fontBackups.Count == 1 ? FontFixEngine.RestoreBackup(aoDir, fontBackups[0], fontBackups[0].AddonFolders) : 0;
                string restoredLua = File.ReadAllText(fontLuaPath, new UTF8Encoding(false));
                byte[] restoredTtf = File.ReadAllBytes(ttfPath);
                bool restoreFontOk = fRestored > 0 && restoredLua == origLua && restoredTtf.SequenceEqual(ttfLatinOnly);

                // 4b. Lua Unicode symbol scan/patch/CJK+comment skip/rollback test
                string symAddonDir = Path.Combine(aoDir, "SymTestMod");
                Directory.CreateDirectory(symAddonDir);
                string symLuaPath = Path.Combine(symAddonDir, "SymTestMod.lua");
                string origSymLua =
                    "-- Comment with \u00B7 and \u2192 must stay\r\n" +
                    "--[[ Block comment \u2605 \u2713 must stay ]]\r\n" +
                    "local ui1 = \"A \u00B7 B \u2192 C \u2212 5 \u2248 6\"\r\n" +
                    "local ui2 = '\u2605 ok \u2713'\r\n" +
                    "local ui3 = [[long \u2190 \u2717]]\r\n" +
                    "local cjk = \"\u683c\u62c9\u592b\u00b7\u75be\u9f7f\"\r\n";
                File.WriteAllText(symLuaPath, origSymLua, new UTF8Encoding(false));
                string symZhPath = Path.Combine(symAddonDir, "zhCN.lua");
                string origSymZh = "L[\"\u7d22\u5c14\u82ac\u00b7\u77f3\u76fe\"] = true\r\n";
                File.WriteAllText(symZhPath, origSymZh, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(symAddonDir, "SymTestMod.toc"), "## Interface: 16001\r\n## Title: SymTestMod\r\nSymTestMod.lua\r\nzhCN.lua\r\n", new UTF8Encoding(false));

                List<AddonFontReport> symReports = FontFixEngine.ScanForFontIssues(aoDir, null);
                AddonFontReport symRep = symReports.FirstOrDefault(r => r.AddonFolder == "SymTestMod");
                bool symScanOk = symRep != null && symRep.TotalSymbolHits == 8 && symRep.AffectedCodeFiles.Count == 1;

                var symOpts = new FontFixOptions
                {
                    TargetMode = FontTargetMode.WowCyrillicDefault,
                    PatchLuaXml = false,
                    ReplaceTtfBinaries = false,
                    ReplaceUnsupportedSymbols = true
                };
                FontFixResult symFixRes = FontFixEngine.ApplyFixes(aoDir, new List<AddonFontReport> { symRep }, symOpts, null);
                string patchedSymLua = File.ReadAllText(symLuaPath, new UTF8Encoding(false));
                string untouchedSymZh = File.ReadAllText(symZhPath, new UTF8Encoding(false));
                bool symPatchOk = symFixRes != null && symFixRes.FixedAddonsCount == 1 && symFixRes.ReplacedSymbolsCount == 8 &&
                                  patchedSymLua.IndexOf("-- Comment with \u00B7 and \u2192", StringComparison.Ordinal) >= 0 &&
                                  patchedSymLua.IndexOf("--[[ Block comment \u2605 \u2713", StringComparison.Ordinal) >= 0 &&
                                  patchedSymLua.IndexOf("local ui1 = \"A \u2022 B -> C - 5 ~ 6\"", StringComparison.Ordinal) >= 0 &&
                                  patchedSymLua.IndexOf("local ui2 = '* ok OK'", StringComparison.Ordinal) >= 0 &&
                                  patchedSymLua.IndexOf("local ui3 = [[long <- X]]", StringComparison.Ordinal) >= 0 &&
                                  patchedSymLua.IndexOf("local cjk = \"\u683c\u62c9\u592b\u00b7\u75be\u9f7f\"", StringComparison.Ordinal) >= 0 &&
                                  untouchedSymZh == origSymZh;

                List<FontBackupBatch> symBackups = FontFixEngine.ListBackups(aoDir);
                int symRestored = symBackups.Count >= 1 ? FontFixEngine.RestoreBackup(aoDir, symBackups[0], new List<string> { "SymTestMod" }) : 0;
                bool symRestoreOk = symRestored > 0 && File.ReadAllText(symLuaPath, new UTF8Encoding(false)) == origSymLua;

                bool fontAllOk = cmapOk && scanFontOk && patchFontOk && restoreFontOk && symScanOk && symPatchOk && symRestoreOk;
                log.Add((fontAllOk ? "PASS" : "FAIL") + string.Format(
                    ": FontFixEngine (cmap={0}, scan={1}, patch={2}, restore={3}, symScan={4}, symPatch={5}, symRestore={6})",
                    cmapOk, scanFontOk, patchFontOk, restoreFontOk, symScanOk, symPatchOk, symRestoreOk));
                if (!fontAllOk) allPass = false;

                // 5. AddonAnalyzer + progress callback + BackupManager synthetic tests
                CreateSyntheticAddon(aoDir, "FooAddon", "Foo Title", "Copy 1", null, null);
                CreateSyntheticAddon(aoDir, "FooAddon-main", "Foo Title", "Copy 2", null, null);
                CreateSyntheticAddon(aoDir, "WaylaidCrateHelper", "Waylaid Crate Helper", "waylaid crate cost", null, "SLASH_W1 = \"/waylaid\"");
                CreateSyntheticAddon(aoDir, "WaylaidHelper", "Waylaid Helper", "waylaid crate price", null, "SLASH_W2 = \"/waylaid\"");
                CreateSyntheticAddon(aoDir, "BigMod", "Big Mod", "core", null, null);
                CreateSyntheticAddon(aoDir, "BigMod_Data", "Big Mod Data", "data", "BigMod", null);
                CreateSyntheticAddon(aoDir, "VoicePack", "Voice EN", "en audio", null, null);
                CreateSyntheticAddon(aoDir, "VoicePack_ruRU", "Voice RU", "ru audio", null, null);
                CreateSyntheticAddon(aoDir, "OldStub", "Old Stub", "This folder never loads.", null, null);

                int progressHits = 0;
                List<AddonInfo> scanned = AnalyzerEngine.ScanAddOns(aoDir, delegate(int cur, int tot, string name) { progressHits++; });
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

                bool analyzerOk = progressHits == scanned.Count && hasExact && hasSlash && childOk && hasLocale && hasStub && backupOk;
                log.Add((analyzerOk ? "PASS" : "FAIL") + string.Format(
                    ": AnalyzerEngine & BackupManager (progress={0}, exact={1}, slash={2}, child={3}, locale={4}, stub={5}, backup={6})",
                    progressHits, hasExact, hasSlash, childOk, hasLocale, hasStub, backupOk));
                if (!analyzerOk) allPass = false;

                // 6. SettingsStore, ConfigWtfManager, MaintenanceManager, ClientFontManager, MacroFileStore synthetic tests
                string cfgJsonPath = Path.Combine(tempRoot, "settings.json");
                var sOrig = new UserSettings
                {
                    ClickerIntervalMs = 777,
                    ClickerHotkey = "F9",
                    ClickerMinimizeToTray = false,
                    MacroClassIndex = 3
                };
                SettingsStore.Save(sOrig, cfgJsonPath);
                UserSettings sLoaded = SettingsStore.Load(cfgJsonPath);
                bool settingsOk = sLoaded.ClickerIntervalMs == 777 && sLoaded.ClickerHotkey == "F9" && !sLoaded.ClickerMinimizeToTray && sLoaded.MacroClassIndex == 3;

                string cfgBak;
                var cvUpdates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                cvUpdates["maxFPS"] = "240";
                cvUpdates["SpellQueueWindow"] = "120";
                ConfigWtfManager.ApplyCVars(tempRoot, cvUpdates, out cfgBak);
                Dictionary<string, string> cvRead = ConfigWtfManager.ReadCVars(tempRoot);
                bool cvarPatchOk = !string.IsNullOrEmpty(cfgBak) && File.Exists(cfgBak) &&
                                   cvRead.ContainsKey("maxFPS") && cvRead["maxFPS"] == "240" &&
                                   cvRead.ContainsKey("SpellQueueWindow") && cvRead["SpellQueueWindow"] == "120" &&
                                   cvRead.ContainsKey("sound") && cvRead["sound"] == "1";
                ConfigWtfManager.RestoreConfigBackup(tempRoot, cfgBak);
                Dictionary<string, string> cvRestored = ConfigWtfManager.ReadCVars(tempRoot);
                bool cvarRestoreOk = !cvRestored.ContainsKey("SpellQueueWindow") && cvarPatchOk;

                // Maintenance: Junk + Orphan SavedVariables + ZIP Snapshot + Restore
                string cacheDir = Path.Combine(tempRoot, "Cache");
                Directory.CreateDirectory(cacheDir);
                File.WriteAllText(Path.Combine(cacheDir, "wdb.tmp"), "123456", new UTF8Encoding(false));
                JunkStats jsBefore = MaintenanceManager.ScanJunk(tempRoot);
                long freedBytes;
                int cleanedFiles = MaintenanceManager.CleanJunk(tempRoot, true, false, false, out freedBytes);
                bool junkOk = jsBefore.CacheFiles == 1 && cleanedFiles == 1 && freedBytes == 6 && !File.Exists(Path.Combine(cacheDir, "wdb.tmp"));

                string svTestDir = Path.Combine(wtfDir, "Account\\12345#1\\SavedVariables");
                Directory.CreateDirectory(svTestDir);
                File.WriteAllText(Path.Combine(keepDir, "KeepMe.toc"), "## Interface: 16001\r\n## SavedVariables: KeptCustomDB\r\n", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(svTestDir, "KeptCustomDB.lua"), "KeptCustomDB = {}", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(svTestDir, "DeadDeletedAddon.lua"), "DeadDB = {}", new UTF8Encoding(false));
                List<OrphanSvItem> orphans = MaintenanceManager.FindOrphanSavedVariables(tempRoot);
                string orphanBak;
                int movedOrph = MaintenanceManager.BackupAndRemoveOrphans(tempRoot, orphans, out orphanBak);
                bool orphanOk = orphans.Count == 1 && orphans[0].FileName == "DeadDeletedAddon.lua" &&
                                File.Exists(Path.Combine(svTestDir, "KeptCustomDB.lua")) &&
                                !File.Exists(Path.Combine(svTestDir, "DeadDeletedAddon.lua")) && movedOrph == 1;

                string zipSnap = MaintenanceManager.CreateWtfSnapshot(tempRoot, null);
                List<WtfBackupInfo> snaps = MaintenanceManager.ListWtfSnapshots(tempRoot);
                File.Delete(Path.Combine(svTestDir, "KeptCustomDB.lua"));
                int zipRestored = MaintenanceManager.RestoreWtfSnapshot(tempRoot, zipSnap);
                bool wtfSnapOk = snaps.Count == 1 && zipRestored >= 1 && File.Exists(Path.Combine(svTestDir, "KeptCustomDB.lua"));

                // ClientFontManager: apply + slug protection + reset
                string fontsDir = Path.Combine(tempRoot, "Fonts");
                Directory.CreateDirectory(fontsDir);
                string slugPath = Path.Combine(fontsDir, "615960.slug");
                File.WriteAllText(slugPath, "SLUGDATA", new UTF8Encoding(false));
                string srcCyrTtf = Path.Combine(tempRoot, "CyrSource.ttf");
                File.WriteAllBytes(srcCyrTtf, ttfLatinAndCyr);
                string fontBak;
                int fontCopied = ClientFontManager.ApplyGlobalFont(tempRoot, srcCyrTtf, out fontBak);
                bool cfApplyOk = fontCopied == ClientFontManager.ManagedFontFiles.Length &&
                                 File.Exists(Path.Combine(fontsDir, "FRIZQT___CYR.TTF")) &&
                                 File.Exists(slugPath);
                int fontReset = ClientFontManager.ResetToBlizzardDefault(tempRoot);
                bool cfResetOk = fontReset == ClientFontManager.ManagedFontFiles.Length &&
                                 !File.Exists(Path.Combine(fontsDir, "FRIZQT___CYR.TTF")) &&
                                 File.Exists(slugPath);

                // MacroFileStore: create & update VER 3 macros-cache.txt
                string accDir = Path.Combine(wtfDir, "Account\\12345#1");
                string mCachePath = Path.Combine(accDir, "macros-cache.txt");
                File.WriteAllText(mCachePath, "VER 3 0000000000000001 \"OldMacro\" \"Ability_Seal\"\n/say hi\nEND\n", new UTF8Encoding(false));
                bool upd1, upd2; string bak1, bak2;
                MacroFileStore.SaveMacroToFile(mCachePath, "ХилМаусовер", "#showtooltip\n/cast [@mouseover,help] Вспышка света", false, out upd1, out bak1);
                MacroFileStore.SaveMacroToFile(mCachePath, "ХилМаусовер", "#showtooltip\n/cast [@mouseover,help] Свет небес", false, out upd2, out bak2);
                string mFinal = File.ReadAllText(mCachePath, new UTF8Encoding(false));
                bool mStoreOk = !upd1 && upd2 && File.Exists(bak1) &&
                                mFinal.IndexOf("OldMacro", StringComparison.Ordinal) >= 0 &&
                                mFinal.IndexOf("Свет небес", StringComparison.Ordinal) >= 0 &&
                                mFinal.IndexOf("Вспышка света", StringComparison.Ordinal) < 0;

                bool v120Ok = settingsOk && cvarRestoreOk && junkOk && orphanOk && wtfSnapOk && cfApplyOk && cfResetOk && mStoreOk;
                log.Add((v120Ok ? "PASS" : "FAIL") + string.Format(
                    ": v1.2.0 Tweaks (settings={0}, cvar={1}, junk={2}, orphan={3}, wtfZip={4}, clientFont={5}, resetSlugSafe={6}, macroFile={7})",
                    settingsOk, cvarRestoreOk, junkOk, orphanOk, wtfSnapOk, cfApplyOk, cfResetOk, mStoreOk));
                if (!v120Ok) allPass = false;

                // 7. WritRouteAddonEngine embedded ZIP install, AddOns.txt toggle & uninstall tests
                string wrRoot = Path.Combine(tempRoot, "WritRouteWow");
                string wrAo = Path.Combine(Path.Combine(wrRoot, "Interface"), "AddOns");
                Directory.CreateDirectory(wrAo);
                string wrChar1Dir = Path.Combine(Path.Combine(Path.Combine(Path.Combine(wrRoot, "WTF"), "Account"), "ACC#1"), "93");
                string c1Path = Path.Combine(Path.Combine(wrChar1Dir, "CharOne"), "AddOns.txt");
                string c2Path = Path.Combine(Path.Combine(wrChar1Dir, "CharTwo"), "AddOns.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(c1Path));
                Directory.CreateDirectory(Path.GetDirectoryName(c2Path));
                File.WriteAllText(c1Path, "SomeAddon: enabled\r\nOrgrimmarWritRoute: disabled\r\n", new UTF8Encoding(false));
                File.WriteAllText(c2Path, "SomeAddon: enabled\r\n", new UTF8Encoding(false));

                int wrFiles = WritRouteAddonEngine.InstallOrUpdateBundledAddon(wrRoot, true);
                bool wrInstalledOk = wrFiles >= 9 &&
                                     File.Exists(Path.Combine(Path.Combine(wrAo, "OrgrimmarWritRoute"), "OrgrimmarWritRoute.toc")) &&
                                     File.Exists(Path.Combine(Path.Combine(wrAo, "OrgrimmarWritRoute"), "QuickGuide.lua"));
                WritRouteAddonStatus wrStAll = WritRouteAddonEngine.GetStatus(wrRoot);
                bool wrAllOn = wrStAll.IsInstalled && !wrStAll.NeedsUpdate && wrStAll.EnabledCharsCount == 2 && wrStAll.TotalCharsCount == 2;

                int disCnt = WritRouteAddonEngine.SetAddonEnabled(wrRoot, WritRouteAddonEngine.AddonFolderName, false, null);
                int enOneCnt = WritRouteAddonEngine.SetAddonEnabled(wrRoot, WritRouteAddonEngine.AddonFolderName, true, c1Path);
                WritRouteAddonStatus wrStMix = WritRouteAddonEngine.GetStatus(wrRoot);
                bool wrToggleOk = disCnt == 2 && enOneCnt == 1 && wrStMix.EnabledCharsCount == 1 && wrStMix.TotalCharsCount == 2;

                bool wrUninstOk = WritRouteAddonEngine.UninstallAddon(wrRoot) &&
                                  !Directory.Exists(Path.Combine(wrAo, "OrgrimmarWritRoute"));
                bool wrAllOk = wrInstalledOk && wrAllOn && wrToggleOk && wrUninstOk;
                log.Add((wrAllOk ? "PASS" : "FAIL") + string.Format(
                    ": WritRouteAddonEngine (install={0}, allOn={1}, toggle={2}, uninstall={3})",
                    wrInstalledOk, wrAllOn, wrToggleOk, wrUninstOk));
                if (!wrAllOk) allPass = false;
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

        private static byte[] BuildSyntheticTtfCmap(int[] startCodes, int[] endCodes)
        {
            int segCount = startCodes.Length;
            int subtableLen = 14 + 2 + segCount * 8;
            int cmapLen = 4 + 8 + subtableLen;
            int totalLen = 12 + 16 + cmapLen;
            byte[] buf = new byte[totalLen];

            // SFNT header
            WriteU16(buf, 0, 0x0001);
            WriteU16(buf, 2, 0x0000);
            WriteU16(buf, 4, 1);

            // 'cmap' directory record at 12
            buf[12] = (byte)'c'; buf[13] = (byte)'m'; buf[14] = (byte)'a'; buf[15] = (byte)'p';
            WriteU32(buf, 20, 28u);
            WriteU32(buf, 24, (uint)cmapLen);

            // cmap header at 28
            WriteU16(buf, 28, 0);
            WriteU16(buf, 30, 1);
            WriteU16(buf, 32, 3); // Platform Unicode/Windows
            WriteU16(buf, 34, 1); // Encoding Unicode BMP
            WriteU32(buf, 36, 12u);

            // Format 4 subtable at 40
            int t = 40;
            WriteU16(buf, t, 4);
            WriteU16(buf, t + 2, (ushort)subtableLen);
            WriteU16(buf, t + 4, 0);
            WriteU16(buf, t + 6, (ushort)(segCount * 2));

            int endOff = t + 14;
            int startOff = endOff + segCount * 2 + 2;
            int deltaOff = startOff + segCount * 2;
            int rangeOff = deltaOff + segCount * 2;

            for (int i = 0; i < segCount; i++)
            {
                WriteU16(buf, endOff + i * 2, (ushort)endCodes[i]);
                WriteU16(buf, startOff + i * 2, (ushort)startCodes[i]);
                short delta = (startCodes[i] == 0xFFFF) ? (short)1 : unchecked((short)(1 - startCodes[i]));
                WriteU16(buf, deltaOff + i * 2, unchecked((ushort)delta));
                WriteU16(buf, rangeOff + i * 2, 0);
            }

            return buf;
        }

        private static void WriteU16(byte[] b, int off, ushort v)
        {
            b[off] = (byte)(v >> 8);
            b[off + 1] = (byte)(v & 0xFF);
        }

        private static void WriteU32(byte[] b, int off, uint v)
        {
            b[off] = (byte)((v >> 24) & 0xFF);
            b[off + 1] = (byte)((v >> 16) & 0xFF);
            b[off + 2] = (byte)((v >> 8) & 0xFF);
            b[off + 3] = (byte)(v & 0xFF);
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
