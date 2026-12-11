using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WowAddonCleanerSuite
{
    public enum FontTargetMode
    {
        WowCyrillicDefault,
        WowArialNarrow
    }

    public enum TtfGlyphStatus
    {
        Unknown,
        IconOrSymbol,
        SupportsCyrillic,
        MissingCyrillic
    }

    public class FontFileIssue
    {
        public string FullPath { get; set; }
        public string RelativePath { get; set; }
        public string FileName { get; set; }
        public long SizeBytes { get; set; }
    }

    public class CodeFontIssue
    {
        public string FullPath { get; set; }
        public string RelativePath { get; set; }
        public int BuiltinHits { get; set; }
        public int CustomTtfHits { get; set; }
        public int SymbolHits { get; set; }
        public List<string> MatchedFontNames { get; set; }
        public List<string> MatchedSymbols { get; set; }

        public CodeFontIssue()
        {
            MatchedFontNames = new List<string>();
            MatchedSymbols = new List<string>();
        }
    }

    public class AddonFontReport
    {
        public string AddonFolder { get; set; }
        public string AddonPath { get; set; }
        public bool SelectedForFix { get; set; }
        public List<FontFileIssue> MissingCyrillicFonts { get; set; }
        public List<CodeFontIssue> AffectedCodeFiles { get; set; }
        public int TotalBuiltinHits { get; set; }
        public int TotalCustomHits { get; set; }
        public int TotalSymbolHits { get; set; }

        public AddonFontReport()
        {
            SelectedForFix = true;
            MissingCyrillicFonts = new List<FontFileIssue>();
            AffectedCodeFiles = new List<CodeFontIssue>();
        }

        public string SummaryText
        {
            get
            {
                int fontHits = TotalBuiltinHits + TotalCustomHits;
                var parts = new List<string>();
                if (fontHits > 0) parts.Add(string.Format("шрифты: {0}", fontHits));
                if (MissingCyrillicFonts.Count > 0) parts.Add(string.Format(".ttf: {0}", MissingCyrillicFonts.Count));
                if (TotalSymbolHits > 0) parts.Add(string.Format("спецсимволы □: {0}", TotalSymbolHits));
                if (parts.Count == 0) parts.Add("ок");
                return string.Format("{0}  —  {1} ({2} файл.)",
                    AddonFolder, string.Join(", ", parts.ToArray()), AffectedCodeFiles.Count);
            }
        }

        public override string ToString()
        {
            return SummaryText;
        }
    }

    public class FontFixOptions
    {
        public FontTargetMode TargetMode { get; set; }
        public bool PatchLuaXml { get; set; }
        public bool ReplaceTtfBinaries { get; set; }
        public bool ReplaceUnsupportedSymbols { get; set; }

        public FontFixOptions()
        {
            TargetMode = FontTargetMode.WowCyrillicDefault;
            PatchLuaXml = true;
            ReplaceTtfBinaries = true;
            ReplaceUnsupportedSymbols = true;
        }
    }

    public class FontFixResult
    {
        public string BackupDir { get; set; }
        public int FixedAddonsCount { get; set; }
        public int PatchedCodeFilesCount { get; set; }
        public int ReplacedTtfFilesCount { get; set; }
        public int PatchedSymbolFilesCount { get; set; }
        public int ReplacedSymbolsCount { get; set; }
        public int TotalReplacementsCount { get; set; }
        public string ReplacementFontSource { get; set; }
    }

    public class FontBackupBatch
    {
        public string BatchName { get; set; }
        public string BatchPath { get; set; }
        public DateTime CreatedAt { get; set; }
        public string TargetDescription { get; set; }
        public List<string> AddonFolders { get; set; }
        public Dictionary<string, int> AddonFileCounts { get; set; }
        public int TotalFiles { get; set; }

        public FontBackupBatch()
        {
            AddonFolders = new List<string>();
            AddonFileCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            TargetDescription = string.Empty;
        }
    }

    public static class FontFixEngine
    {
        private static readonly Regex BuiltinLatinFontRegex = new Regex(
            @"(?i)Fonts(\\\\|\\|/)(FRIZQT__|MORPHEUS|SKURRI)\.TTF(?![A-Za-z0-9_])",
            RegexOptions.Compiled);

        private static readonly Regex SkipLocaleFileRegex = new Regex(
            @"(?i)(zhCN|zhTW|koKR|\.cn\.|\.tw\.|\.kr\.)",
            RegexOptions.Compiled);

        private static readonly Dictionary<char, string> UnsupportedSymbolMap = new Dictionary<char, string>
        {
            { '\u00B7', "\u2022" }, // · -> •
            { '\u2192', "->" },     // →
            { '\u2190', "<-" },     // ←
            { '\u2194', "<->" },    // ↔
            { '\u21D2', "=>" },     // ⇒
            { '\u21D4', "<=>" },    // ⇔
            { '\u2191', "^" },      // ↑
            { '\u2193', "v" },      // ↓
            { '\u2794', "->" },     // ➜
            { '\u279C', "->" },     // ➔
            { '\u2212', "-" },      // −
            { '\u2248', "~" },      // ≈
            { '\u2260', "!=" },     // ≠
            { '\u2264', "<=" },     // ≤
            { '\u2265', ">=" },     // ≥
            { '\u2605', "*" },      // ★
            { '\u2606', "+" },      // ☆
            { '\u2713', "OK" },     // ✓
            { '\u2714', "OK" },     // ✔
            { '\u2715', "X" },      // ✕
            { '\u2716', "X" },      // ✖
            { '\u2717', "X" },      // ✗
            { '\u2718', "X" },      // ✘
            { '\u25CF', "\u2022" }, // ● -> •
            { '\u25AA', "\u2022" }, // ▪ -> •
            { '\u25C6', "\u2022" }, // ◆ -> •
            { '\u25CB', "o" },      // ○
            { '\u25AB', "o" },      // ▫
            { '\u25C7', "o" },      // ◇
            { '\u2610', "[ ]" },    // ☐
            { '\u2611', "[v]" },    // ☑
            { '\u2612', "[x]" }     // ☒
        };

        private static bool ContainsCjk(string s, int start, int len)
        {
            int end = start + len;
            for (int i = start; i < end; i++)
            {
                char ch = s[i];
                if ((ch >= '\u3000' && ch <= '\u30FF') ||
                    (ch >= '\u4E00' && ch <= '\u9FFF') ||
                    (ch >= '\uAC00' && ch <= '\uD7AF'))
                {
                    return true;
                }
            }
            return false;
        }

        private static int FindClosingLongBracket(string s, int startPos, int eqCount)
        {
            int n = s.Length;
            int idx = startPos;
            while (idx < n)
            {
                int closePos = s.IndexOf(']', idx);
                if (closePos < 0) return -1;
                int p = closePos + 1;
                int matchedEq = 0;
                while (p < n && matchedEq < eqCount && s[p] == '=')
                {
                    matchedEq++;
                    p++;
                }
                if (matchedEq == eqCount && p < n && s[p] == ']')
                {
                    return closePos;
                }
                idx = closePos + 1;
            }
            return -1;
        }

        public static string ScanOrReplaceLuaSymbols(
            string content,
            bool applyReplace,
            out int hits,
            HashSet<string> matchedSymbols)
        {
            hits = 0;
            if (string.IsNullOrEmpty(content)) return content;

            bool anyCandidate = false;
            for (int k = 0; k < content.Length; k++)
            {
                if (UnsupportedSymbolMap.ContainsKey(content[k]))
                {
                    anyCandidate = true;
                    break;
                }
            }
            if (!anyCandidate) return content;

            StringBuilder sb = applyReplace ? new StringBuilder(content.Length + 64) : null;
            int n = content.Length;
            int i = 0;

            while (i < n)
            {
                char c = content[i];

                // 1. Comments (--[[...]] or --...) - copy verbatim
                if (c == '-' && i + 1 < n && content[i + 1] == '-')
                {
                    int segStart = i;
                    i += 2;
                    bool handledBlock = false;
                    if (i < n && content[i] == '[')
                    {
                        int j = i + 1;
                        while (j < n && content[j] == '=') j++;
                        if (j < n && content[j] == '[')
                        {
                            int eqCount = j - i - 1;
                            int closeIdx = FindClosingLongBracket(content, j + 1, eqCount);
                            i = (closeIdx < 0) ? n : (closeIdx + eqCount + 2);
                            handledBlock = true;
                        }
                    }
                    if (!handledBlock)
                    {
                        int nl = content.IndexOf('\n', i);
                        i = (nl < 0) ? n : (nl + 1);
                    }
                    if (sb != null) sb.Append(content, segStart, i - segStart);
                    continue;
                }

                // 2. Quoted string literals ("..." or '...')
                if (c == '"' || c == '\'')
                {
                    char quote = c;
                    int segStart = i;
                    i++;
                    while (i < n)
                    {
                        char sc = content[i];
                        if (sc == '\\')
                        {
                            i += 2;
                            continue;
                        }
                        if (sc == quote)
                        {
                            i++;
                            break;
                        }
                        i++;
                    }
                    int segEnd = Math.Min(i, n);
                    int bodyStart = segStart + 1;
                    int bodyEnd = (segEnd > segStart + 1 && content[segEnd - 1] == quote) ? (segEnd - 1) : segEnd;
                    int bodyLen = Math.Max(0, bodyEnd - bodyStart);

                    bool hasCjk = bodyLen > 0 && ContainsCjk(content, bodyStart, bodyLen);
                    if (hasCjk)
                    {
                        if (sb != null) sb.Append(content, segStart, segEnd - segStart);
                    }
                    else
                    {
                        if (sb != null) sb.Append(quote);
                        for (int p = bodyStart; p < bodyEnd; p++)
                        {
                            char ch = content[p];
                            string repl;
                            if (UnsupportedSymbolMap.TryGetValue(ch, out repl))
                            {
                                hits++;
                                if (matchedSymbols != null) matchedSymbols.Add(ch.ToString());
                                if (sb != null) sb.Append(repl);
                            }
                            else
                            {
                                if (sb != null) sb.Append(ch);
                            }
                        }
                        if (sb != null && bodyEnd < segEnd) sb.Append(quote);
                    }
                    i = segEnd;
                    continue;
                }

                // 3. Long bracket strings ([[...]] or [=[...]=])
                if (c == '[')
                {
                    int j = i + 1;
                    while (j < n && content[j] == '=') j++;
                    if (j < n && content[j] == '[')
                    {
                        int eqCount = j - i - 1;
                        int openLen = eqCount + 2;
                        int bodyStart = j + 1;
                        int closeIdx = FindClosingLongBracket(content, bodyStart, eqCount);
                        int bodyEnd = (closeIdx < 0) ? n : closeIdx;
                        int segEnd = (closeIdx < 0) ? n : (closeIdx + openLen);
                        int bodyLen = Math.Max(0, bodyEnd - bodyStart);

                        bool hasCjk = bodyLen > 0 && ContainsCjk(content, bodyStart, bodyLen);
                        if (hasCjk)
                        {
                            if (sb != null) sb.Append(content, i, segEnd - i);
                        }
                        else
                        {
                            if (sb != null) sb.Append(content, i, openLen);
                            for (int p = bodyStart; p < bodyEnd; p++)
                            {
                                char ch = content[p];
                                string repl;
                                if (UnsupportedSymbolMap.TryGetValue(ch, out repl))
                                {
                                    hits++;
                                    if (matchedSymbols != null) matchedSymbols.Add(ch.ToString());
                                    if (sb != null) sb.Append(repl);
                                }
                                else
                                {
                                    if (sb != null) sb.Append(ch);
                                }
                            }
                            if (sb != null && bodyEnd < segEnd) sb.Append(content, bodyEnd, segEnd - bodyEnd);
                        }
                        i = segEnd;
                        continue;
                    }
                }

                if (sb != null) sb.Append(c);
                i++;
            }

            return (sb != null && hits > 0) ? sb.ToString() : content;
        }

        private static readonly string[] IconFontKeywords = new string[]
        {
            "icon", "symbol", "glyph", "dingbat", "emoji", "awesome", "webding", "wingding"
        };

        private static readonly int[] LatinCheckCodePoints = new int[]
        {
            0x0041, 0x0045, 0x004D, 0x0061, 0x0065, 0x006D // A E M a e m
        };

        private static readonly int[] CyrillicCheckCodePoints = new int[]
        {
            0x0410, 0x0411, 0x0414, 0x0430, 0x0435, 0x044F // А Б Д а е я
        };

        public static TtfGlyphStatus InspectFontFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return TtfGlyphStatus.Unknown;
            try
            {
                var fi = new FileInfo(path);
                if (fi.Length < 12 || fi.Length > 32 * 1024 * 1024) return TtfGlyphStatus.Unknown;
                byte[] data = File.ReadAllBytes(path);
                return InspectFontBytes(data, fi.Name);
            }
            catch
            {
                return TtfGlyphStatus.Unknown;
            }
        }

        public static TtfGlyphStatus InspectFontBytes(byte[] data, string fileName)
        {
            if (!string.IsNullOrEmpty(fileName))
            {
                string lowerName = fileName.ToLowerInvariant();
                for (int i = 0; i < IconFontKeywords.Length; i++)
                {
                    if (lowerName.Contains(IconFontKeywords[i]))
                    {
                        return TtfGlyphStatus.IconOrSymbol;
                    }
                }
            }

            if (data == null || data.Length < 12) return TtfGlyphStatus.Unknown;

            try
            {
                uint sfntVersion = ReadUInt32BE(data, 0);
                // 0x00010000 (TrueType), 0x4F54544F ('OTTO' CFF), 0x74727565 ('true')
                if (sfntVersion != 0x00010000u && sfntVersion != 0x4F54544Fu && sfntVersion != 0x74727565u)
                {
                    return TtfGlyphStatus.Unknown;
                }

                int numTables = ReadUInt16BE(data, 4);
                int cmapOffset = -1;
                int cmapLength = 0;

                for (int i = 0; i < numTables; i++)
                {
                    int recOff = 12 + i * 16;
                    if (recOff + 16 > data.Length) break;
                    // 'cmap' = 0x63 0x6D 0x61 0x70
                    if (data[recOff] == 0x63 && data[recOff + 1] == 0x6D &&
                        data[recOff + 2] == 0x61 && data[recOff + 3] == 0x70)
                    {
                        cmapOffset = unchecked((int)ReadUInt32BE(data, recOff + 8));
                        cmapLength = unchecked((int)ReadUInt32BE(data, recOff + 12));
                        break;
                    }
                }

                if (cmapOffset < 0 || cmapOffset + 4 > data.Length)
                {
                    return TtfGlyphStatus.Unknown;
                }

                int numSubtables = ReadUInt16BE(data, cmapOffset + 2);
                var candidates = new List<int>();
                int bestPriority = int.MaxValue;
                int bestSubtableOff = -1;

                for (int i = 0; i < numSubtables; i++)
                {
                    int subRec = cmapOffset + 4 + i * 8;
                    if (subRec + 8 > data.Length) break;

                    int pid = ReadUInt16BE(data, subRec);
                    int eid = ReadUInt16BE(data, subRec + 2);
                    int relOff = unchecked((int)ReadUInt32BE(data, subRec + 4));
                    if (relOff < 0 || cmapOffset + relOff + 4 > data.Length) continue;

                    int priority = int.MaxValue;
                    if (pid == 3 && eid == 10) priority = 1;
                    else if (pid == 3 && eid == 1) priority = 2;
                    else if (pid == 0 && (eid == 4 || eid == 3 || eid == 1 || eid == 0)) priority = 3;

                    if (priority < int.MaxValue)
                    {
                        int absOff = cmapOffset + relOff;
                        candidates.Add(absOff);
                        if (priority < bestPriority)
                        {
                            bestPriority = priority;
                            bestSubtableOff = absOff;
                        }
                    }
                }

                if (bestSubtableOff < 0 || (cmapLength > 0 && bestSubtableOff >= cmapOffset + cmapLength))
                {
                    return TtfGlyphStatus.Unknown;
                }

                int maxLatin = 0;
                int maxCyr = 0;
                bool anyParsed = false;

                for (int c = 0; c < candidates.Count; c++)
                {
                    int off = candidates[c];
                    int fmt = ReadUInt16BE(data, off);
                    if (fmt != 4 && fmt != 12) continue;

                    anyParsed = true;
                    int latinHits = 0;
                    for (int k = 0; k < LatinCheckCodePoints.Length; k++)
                    {
                        if (HasGlyph(data, off, fmt, LatinCheckCodePoints[k])) latinHits++;
                    }
                    int cyrHits = 0;
                    for (int k = 0; k < CyrillicCheckCodePoints.Length; k++)
                    {
                        if (HasGlyph(data, off, fmt, CyrillicCheckCodePoints[k])) cyrHits++;
                    }

                    if (latinHits > maxLatin) maxLatin = latinHits;
                    if (cyrHits > maxCyr) maxCyr = cyrHits;
                }

                if (!anyParsed) return TtfGlyphStatus.Unknown;
                if (maxLatin < 4) return TtfGlyphStatus.IconOrSymbol;
                if (maxCyr == CyrillicCheckCodePoints.Length) return TtfGlyphStatus.SupportsCyrillic;
                return TtfGlyphStatus.MissingCyrillic;
            }
            catch
            {
                return TtfGlyphStatus.Unknown;
            }
        }

        private static bool HasGlyph(byte[] data, int tableOff, int format, int codePoint)
        {
            if (format == 4)
            {
                if (codePoint > 0xFFFF || tableOff + 14 > data.Length) return false;
                int segCountX2 = ReadUInt16BE(data, tableOff + 6);
                int segCount = segCountX2 / 2;
                int endOff = tableOff + 14;
                int startOff = endOff + segCount * 2 + 2;
                int deltaOff = startOff + segCount * 2;
                int rangeOff = deltaOff + segCount * 2;
                if (rangeOff + segCount * 2 > data.Length) return false;

                for (int s = 0; s < segCount; s++)
                {
                    int endCode = ReadUInt16BE(data, endOff + s * 2);
                    if (codePoint > endCode) continue;
                    int startCode = ReadUInt16BE(data, startOff + s * 2);
                    if (codePoint < startCode) return false;

                    int idDelta = ReadInt16BE(data, deltaOff + s * 2);
                    int idRangeOffset = ReadUInt16BE(data, rangeOff + s * 2);
                    int glyphId;
                    if (idRangeOffset == 0)
                    {
                        glyphId = (codePoint + idDelta) & 0xFFFF;
                    }
                    else
                    {
                        int rPos = rangeOff + s * 2 + idRangeOffset + (codePoint - startCode) * 2;
                        if (rPos + 2 > data.Length) return false;
                        glyphId = ReadUInt16BE(data, rPos);
                        if (glyphId != 0)
                        {
                            glyphId = (glyphId + idDelta) & 0xFFFF;
                        }
                    }
                    return glyphId != 0;
                }
                return false;
            }
            else if (format == 12)
            {
                if (tableOff + 16 > data.Length) return false;
                uint numGroups = ReadUInt32BE(data, tableOff + 12);
                int groupsOff = tableOff + 16;
                if (numGroups > 200000 || groupsOff + (int)numGroups * 12 > data.Length) return false;

                for (int g = 0; g < (int)numGroups; g++)
                {
                    int pos = groupsOff + g * 12;
                    uint startChar = ReadUInt32BE(data, pos);
                    uint endChar = ReadUInt32BE(data, pos + 4);
                    uint startGlyph = ReadUInt32BE(data, pos + 8);
                    if ((uint)codePoint >= startChar && (uint)codePoint <= endChar)
                    {
                        uint gid = startGlyph + ((uint)codePoint - startChar);
                        return gid != 0;
                    }
                    if ((uint)codePoint < startChar) break;
                }
                return false;
            }
            return false;
        }

        private static int ReadUInt16BE(byte[] b, int off)
        {
            return (b[off] << 8) | b[off + 1];
        }

        private static short ReadInt16BE(byte[] b, int off)
        {
            return unchecked((short)((b[off] << 8) | b[off + 1]));
        }

        private static uint ReadUInt32BE(byte[] b, int off)
        {
            return ((uint)b[off] << 24) | ((uint)b[off + 1] << 16) | ((uint)b[off + 2] << 8) | b[off + 3];
        }

        public static List<AddonFontReport> ScanForFontIssues(string addOnsDir, Action<int, int, string> onProgress)
        {
            var reports = new List<AddonFontReport>();
            if (string.IsNullOrWhiteSpace(addOnsDir) || !Directory.Exists(addOnsDir))
            {
                return reports;
            }

            string[] allDirs = Directory.GetDirectories(addOnsDir);
            Array.Sort(allDirs, StringComparer.OrdinalIgnoreCase);

            var addonDirs = new List<string>();
            for (int i = 0; i < allDirs.Length; i++)
            {
                string name = Path.GetFileName(allDirs[i]);
                if (string.IsNullOrEmpty(name) ||
                    name.StartsWith(".") ||
                    name.StartsWith("_") ||
                    name.StartsWith("Blizzard_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                addonDirs.Add(allDirs[i]);
            }

            int total = addonDirs.Count;
            var allFontLists = new List<List<FontFileIssue>>(total);
            var globalNonCyrNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Pass 1: inspect TTF/OTF binaries in every addon
            for (int i = 0; i < total; i++)
            {
                string dir = addonDirs[i];
                string folder = Path.GetFileName(dir);
                if (onProgress != null) onProgress(i + 1, total * 2, folder);

                var missingFonts = new List<FontFileIssue>();
                var stack = new Stack<string>();
                stack.Push(dir);

                while (stack.Count > 0)
                {
                    string cur = stack.Pop();
                    try
                    {
                        var di = new DirectoryInfo(cur);
                        foreach (FileInfo fi in di.EnumerateFiles())
                        {
                            string ext = fi.Extension;
                            if (string.Equals(ext, ".ttf", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(ext, ".otf", StringComparison.OrdinalIgnoreCase))
                            {
                                TtfGlyphStatus st = InspectFontFile(fi.FullName);
                                if (st == TtfGlyphStatus.MissingCyrillic)
                                {
                                    missingFonts.Add(new FontFileIssue
                                    {
                                        FullPath = fi.FullName,
                                        RelativePath = MakeRelativePath(dir, fi.FullName),
                                        FileName = fi.Name,
                                        SizeBytes = fi.Length
                                    });
                                    globalNonCyrNames.Add(fi.Name);
                                }
                            }
                        }

                        foreach (DirectoryInfo sub in di.EnumerateDirectories())
                        {
                            stack.Push(sub.FullName);
                        }
                    }
                    catch { }
                }

                allFontLists.Add(missingFonts);
            }

            Regex customFontPathRegex = BuildCustomFontPathRegex(globalNonCyrNames);

            // Pass 2: inspect .lua / .xml files for Latin-only font paths and unsupported symbols
            for (int i = 0; i < total; i++)
            {
                string dir = addonDirs[i];
                string folder = Path.GetFileName(dir);
                if (onProgress != null) onProgress(total + i + 1, total * 2, folder);

                List<FontFileIssue> missingFonts = allFontLists[i];
                var codeIssues = new List<CodeFontIssue>();
                int builtinTotal = 0;
                int customTotal = 0;
                int symbolTotal = 0;

                var stack = new Stack<string>();
                stack.Push(dir);

                while (stack.Count > 0)
                {
                    string cur = stack.Pop();
                    try
                    {
                        var di = new DirectoryInfo(cur);
                        foreach (FileInfo fi in di.EnumerateFiles())
                        {
                            bool isLua = fi.Name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase);
                            bool isXml = fi.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase);
                            if (!isLua && !isXml)
                            {
                                continue;
                            }
                            if (fi.Length <= 0 || fi.Length > 2 * 1024 * 1024) continue;

                            string text;
                            try
                            {
                                text = File.ReadAllText(fi.FullName, Encoding.UTF8);
                            }
                            catch
                            {
                                continue;
                            }

                            var matchedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            MatchCollection bm = BuiltinLatinFontRegex.Matches(text);
                            int bHits = bm.Count;
                            for (int m = 0; m < bHits; m++)
                            {
                                matchedNames.Add(bm[m].Groups[2].Value.ToUpperInvariant() + ".TTF");
                            }

                            int cHits = 0;
                            if (customFontPathRegex != null)
                            {
                                MatchCollection cm = customFontPathRegex.Matches(text);
                                cHits = cm.Count;
                                for (int m = 0; m < cHits; m++)
                                {
                                    matchedNames.Add(cm[m].Groups[4].Value);
                                }
                            }

                            int sHits = 0;
                            var matchedSymbols = new HashSet<string>(StringComparer.Ordinal);
                            if (isLua && !SkipLocaleFileRegex.IsMatch(fi.Name))
                            {
                                ScanOrReplaceLuaSymbols(text, false, out sHits, matchedSymbols);
                            }

                            if (bHits > 0 || cHits > 0 || sHits > 0)
                            {
                                builtinTotal += bHits;
                                customTotal += cHits;
                                symbolTotal += sHits;
                                codeIssues.Add(new CodeFontIssue
                                {
                                    FullPath = fi.FullName,
                                    RelativePath = MakeRelativePath(dir, fi.FullName),
                                    BuiltinHits = bHits,
                                    CustomTtfHits = cHits,
                                    SymbolHits = sHits,
                                    MatchedFontNames = matchedNames.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(),
                                    MatchedSymbols = matchedSymbols.OrderBy(n => n, StringComparer.Ordinal).ToList()
                                });
                            }
                        }

                        foreach (DirectoryInfo sub in di.EnumerateDirectories())
                        {
                            stack.Push(sub.FullName);
                        }
                    }
                    catch { }
                }

                if (missingFonts.Count > 0 || codeIssues.Count > 0)
                {
                    reports.Add(new AddonFontReport
                    {
                        AddonFolder = folder,
                        AddonPath = dir,
                        SelectedForFix = true,
                        MissingCyrillicFonts = missingFonts,
                        AffectedCodeFiles = codeIssues,
                        TotalBuiltinHits = builtinTotal,
                        TotalCustomHits = customTotal,
                        TotalSymbolHits = symbolTotal
                    });
                }
            }

            reports.Sort(delegate(AddonFontReport a, AddonFontReport b)
            {
                int scoreA = a.TotalBuiltinHits + a.TotalCustomHits + a.MissingCyrillicFonts.Count * 2 + a.TotalSymbolHits;
                int scoreB = b.TotalBuiltinHits + b.TotalCustomHits + b.MissingCyrillicFonts.Count * 2 + b.TotalSymbolHits;
                if (scoreA != scoreB) return scoreB.CompareTo(scoreA);
                return string.Compare(a.AddonFolder, b.AddonFolder, StringComparison.OrdinalIgnoreCase);
            });

            return reports;
        }

        private static Regex BuildCustomFontPathRegex(HashSet<string> fontNames)
        {
            if (fontNames == null || fontNames.Count == 0) return null;
            var escaped = new List<string>(fontNames.Count);
            foreach (string fn in fontNames.OrderByDescending(x => x.Length))
            {
                escaped.Add(Regex.Escape(fn));
            }
            string alt = string.Join("|", escaped.ToArray());
            // Matches full Interface\AddOns\...\CustomFont.ttf path (with \\, \, or /)
            string pattern = @"(?i)Interface(\\\\|\\|/)AddOns(\\\\|\\|/)[^""'\r\n<>\]]+?(\\\\|\\|/)(" + alt + @")(?=[""'\r\n\]<]|$)";
            return new Regex(pattern, RegexOptions.Compiled);
        }

        public static string FindCompactWindowsCyrillicFont()
        {
            try
            {
                string winFonts = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    "Fonts");
                if (!Directory.Exists(winFonts)) return null;

                string[] candidates = new string[]
                {
                    "arialn.ttf",
                    "tahoma.ttf",
                    "calibri.ttf",
                    "segoeui.ttf",
                    "arial.ttf"
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    string p = Path.Combine(winFonts, candidates[i]);
                    if (File.Exists(p) && InspectFontFile(p) == TtfGlyphStatus.SupportsCyrillic)
                    {
                        return p;
                    }
                }
            }
            catch { }
            return null;
        }

        public static FontFixResult ApplyFixes(
            string addOnsDir,
            List<AddonFontReport> selectedAddons,
            FontFixOptions opts,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrWhiteSpace(addOnsDir) || !Directory.Exists(addOnsDir))
            {
                throw new DirectoryNotFoundException("Папка AddOns не найдена.");
            }
            if (selectedAddons == null || selectedAddons.Count == 0)
            {
                throw new InvalidOperationException("Не выбрано ни одного аддона для исправления.");
            }
            if (opts == null) opts = new FontFixOptions();

            string windowsCyrFont = opts.ReplaceTtfBinaries ? FindCompactWindowsCyrillicFont() : null;
            var allBadFontNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < selectedAddons.Count; i++)
            {
                AddonFontReport rep = selectedAddons[i];
                for (int j = 0; j < rep.MissingCyrillicFonts.Count; j++)
                {
                    allBadFontNames.Add(rep.MissingCyrillicFonts[j].FileName);
                }
                for (int j = 0; j < rep.AffectedCodeFiles.Count; j++)
                {
                    CodeFontIssue ci = rep.AffectedCodeFiles[j];
                    for (int k = 0; k < ci.MatchedFontNames.Count; k++)
                    {
                        string nm = ci.MatchedFontNames[k];
                        if (!nm.Equals("FRIZQT__.TTF", StringComparison.OrdinalIgnoreCase) &&
                            !nm.Equals("MORPHEUS.TTF", StringComparison.OrdinalIgnoreCase) &&
                            !nm.Equals("SKURRI.TTF", StringComparison.OrdinalIgnoreCase))
                        {
                            allBadFontNames.Add(nm);
                        }
                    }
                }
            }

            Regex customPathRegex = BuildCustomFontPathRegex(allBadFontNames);

            string interfaceDir = Path.GetDirectoryName(Path.GetFullPath(addOnsDir).TrimEnd('\\'));
            string backupRoot = Path.Combine(interfaceDir, "_FontFixBackup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(backupRoot);

            var result = new FontFixResult
            {
                BackupDir = backupRoot,
                ReplacementFontSource = !string.IsNullOrEmpty(windowsCyrFont) ? Path.GetFileName(windowsCyrFont) : string.Empty
            };

            var manifest = new List<string>();
            manifest.Add("Created: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            manifest.Add("AddOnsDir: " + addOnsDir);
            string targetDesc = (opts.TargetMode == FontTargetMode.WowArialNarrow
                ? "ARIALN.TTF (узкий WoW-шрифт)"
                : "FRIZQT___CYR / MORPHEUS_CYR / SKURRI_CYR");
            if (opts.ReplaceUnsupportedSymbols) targetDesc += " + спецсимволы □";
            manifest.Add("TargetMode: " + targetDesc);
            manifest.Add("PatchLuaXml: " + opts.PatchLuaXml);
            manifest.Add("ReplaceTtfBinaries: " + (opts.ReplaceTtfBinaries && !string.IsNullOrEmpty(windowsCyrFont)) +
                         (!string.IsNullOrEmpty(windowsCyrFont) ? (" (" + Path.GetFileName(windowsCyrFont) + ")") : ""));
            manifest.Add("ReplaceUnsupportedSymbols: " + opts.ReplaceUnsupportedSymbols);
            manifest.Add("Addons:");

            int total = selectedAddons.Count;
            for (int i = 0; i < total; i++)
            {
                AddonFontReport rep = selectedAddons[i];
                if (onProgress != null) onProgress(i + 1, total, rep.AddonFolder);

                bool addonChanged = false;
                var backedUpFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (opts.PatchLuaXml || opts.ReplaceUnsupportedSymbols)
                {
                    for (int c = 0; c < rep.AffectedCodeFiles.Count; c++)
                    {
                        CodeFontIssue ci = rep.AffectedCodeFiles[c];
                        if (!File.Exists(ci.FullPath)) continue;

                        byte[] rawBytes = File.ReadAllBytes(ci.FullPath);
                        bool hasBom = rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF;
                        string content = hasBom
                            ? Encoding.UTF8.GetString(rawBytes, 3, rawBytes.Length - 3)
                            : Encoding.UTF8.GetString(rawBytes);

                        int fontReplacements = 0;
                        string updated = content;

                        if (opts.PatchLuaXml)
                        {
                            updated = BuiltinLatinFontRegex.Replace(updated, delegate(Match m)
                            {
                                string sep = m.Groups[1].Value;
                                string baseFont = m.Groups[2].Value.ToUpperInvariant();
                                string targetFile;
                                if (opts.TargetMode == FontTargetMode.WowArialNarrow)
                                {
                                    targetFile = "ARIALN.TTF";
                                }
                                else if (baseFont == "MORPHEUS")
                                {
                                    targetFile = "MORPHEUS_CYR.TTF";
                                }
                                else if (baseFont == "SKURRI")
                                {
                                    targetFile = "SKURRI_CYR.TTF";
                                }
                                else
                                {
                                    targetFile = "FRIZQT___CYR.TTF";
                                }
                                fontReplacements++;
                                return "Fonts" + sep + targetFile;
                            });

                            if (customPathRegex != null)
                            {
                                updated = customPathRegex.Replace(updated, delegate(Match m)
                                {
                                    string sep = m.Groups[1].Value;
                                    string targetFile = (opts.TargetMode == FontTargetMode.WowArialNarrow)
                                        ? "ARIALN.TTF"
                                        : "FRIZQT___CYR.TTF";
                                    fontReplacements++;
                                    return "Fonts" + sep + targetFile;
                                });
                            }
                        }

                        int symReplacements = 0;
                        if (opts.ReplaceUnsupportedSymbols &&
                            ci.FullPath.EndsWith(".lua", StringComparison.OrdinalIgnoreCase) &&
                            !SkipLocaleFileRegex.IsMatch(Path.GetFileName(ci.FullPath)))
                        {
                            updated = ScanOrReplaceLuaSymbols(updated, true, out symReplacements, null);
                        }

                        if ((fontReplacements > 0 || symReplacements > 0) && !string.Equals(updated, content, StringComparison.Ordinal))
                        {
                            BackupSingleFile(backupRoot, rep.AddonFolder, ci.RelativePath, ci.FullPath, backedUpFiles);
                            File.WriteAllText(ci.FullPath, updated, new UTF8Encoding(hasBom));
                            if (fontReplacements > 0) result.PatchedCodeFilesCount++;
                            if (symReplacements > 0)
                            {
                                result.PatchedSymbolFilesCount++;
                                result.ReplacedSymbolsCount += symReplacements;
                            }
                            result.TotalReplacementsCount += fontReplacements + symReplacements;
                            addonChanged = true;
                        }
                    }
                }

                if (opts.ReplaceTtfBinaries && !string.IsNullOrEmpty(windowsCyrFont) && File.Exists(windowsCyrFont))
                {
                    for (int f = 0; f < rep.MissingCyrillicFonts.Count; f++)
                    {
                        FontFileIssue ffi = rep.MissingCyrillicFonts[f];
                        if (!ffi.FileName.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!File.Exists(ffi.FullPath)) continue;

                        BackupSingleFile(backupRoot, rep.AddonFolder, ffi.RelativePath, ffi.FullPath, backedUpFiles);
                        File.Copy(windowsCyrFont, ffi.FullPath, true);
                        result.ReplacedTtfFilesCount++;
                        result.TotalReplacementsCount++;
                        addonChanged = true;
                    }
                }

                if (addonChanged)
                {
                    result.FixedAddonsCount++;
                    manifest.Add(string.Format("  - {0} ({1} файл.)", rep.AddonFolder, backedUpFiles.Count));
                }
            }

            if (result.FixedAddonsCount == 0)
            {
                try { Directory.Delete(backupRoot, true); } catch { }
                result.BackupDir = string.Empty;
            }
            else
            {
                File.WriteAllLines(Path.Combine(backupRoot, "manifest.txt"), manifest.ToArray(), new UTF8Encoding(true));
            }

            return result;
        }

        private static void BackupSingleFile(
            string backupRoot,
            string addonFolder,
            string relPath,
            string sourcePath,
            HashSet<string> backedUp)
        {
            if (backedUp.Contains(relPath)) return;
            string dest = Path.Combine(Path.Combine(backupRoot, addonFolder), relPath);
            string destDir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }
            if (!File.Exists(dest))
            {
                File.Copy(sourcePath, dest, true);
            }
            backedUp.Add(relPath);
        }

        public static List<FontBackupBatch> ListBackups(string addOnsDir)
        {
            var list = new List<FontBackupBatch>();
            if (string.IsNullOrWhiteSpace(addOnsDir) || !Directory.Exists(addOnsDir)) return list;

            string interfaceDir = Path.GetDirectoryName(Path.GetFullPath(addOnsDir).TrimEnd('\\'));
            if (string.IsNullOrEmpty(interfaceDir) || !Directory.Exists(interfaceDir)) return list;

            string[] dirs = Directory.GetDirectories(interfaceDir, "_FontFixBackup_*");
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(dirs);

            for (int i = 0; i < dirs.Length; i++)
            {
                string batchPath = dirs[i];
                var batch = new FontBackupBatch
                {
                    BatchName = Path.GetFileName(batchPath),
                    BatchPath = batchPath,
                    CreatedAt = Directory.GetCreationTime(batchPath)
                };

                string stamp = batch.BatchName.Replace("_FontFixBackup_", string.Empty);
                DateTime parsedDt;
                if (DateTime.TryParseExact(stamp, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDt))
                {
                    batch.CreatedAt = parsedDt;
                }

                string manifestPath = Path.Combine(batchPath, "manifest.txt");
                if (File.Exists(manifestPath))
                {
                    try
                    {
                        string[] lines = File.ReadAllLines(manifestPath, Encoding.UTF8);
                        for (int l = 0; l < lines.Length; l++)
                        {
                            if (lines[l].StartsWith("TargetMode:", StringComparison.OrdinalIgnoreCase))
                            {
                                batch.TargetDescription = lines[l].Substring("TargetMode:".Length).Trim();
                                break;
                            }
                        }
                    }
                    catch { }
                }

                string[] addonDirs = Directory.GetDirectories(batchPath);
                Array.Sort(addonDirs, StringComparer.OrdinalIgnoreCase);
                for (int a = 0; a < addonDirs.Length; a++)
                {
                    string folderName = Path.GetFileName(addonDirs[a]);
                    int fileCount = Directory.GetFiles(addonDirs[a], "*", SearchOption.AllDirectories).Length;
                    if (fileCount > 0)
                    {
                        batch.AddonFolders.Add(folderName);
                        batch.AddonFileCounts[folderName] = fileCount;
                        batch.TotalFiles += fileCount;
                    }
                }

                if (batch.AddonFolders.Count > 0)
                {
                    list.Add(batch);
                }
            }

            return list;
        }

        public static int RestoreBackup(string addOnsDir, FontBackupBatch batch, IEnumerable<string> addonFoldersToRestore)
        {
            if (batch == null || string.IsNullOrEmpty(batch.BatchPath) || !Directory.Exists(batch.BatchPath))
            {
                return 0;
            }

            int restoredFiles = 0;
            foreach (string addonFolder in addonFoldersToRestore)
            {
                string srcAddonDir = Path.Combine(batch.BatchPath, addonFolder);
                string dstAddonDir = Path.Combine(addOnsDir, addonFolder);
                if (!Directory.Exists(srcAddonDir) || !Directory.Exists(dstAddonDir)) continue;

                string[] files = Directory.GetFiles(srcAddonDir, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    string srcFile = files[i];
                    string rel = MakeRelativePath(srcAddonDir, srcFile);
                    string dstFile = Path.Combine(dstAddonDir, rel);
                    string dstParent = Path.GetDirectoryName(dstFile);
                    if (!string.IsNullOrEmpty(dstParent) && !Directory.Exists(dstParent))
                    {
                        Directory.CreateDirectory(dstParent);
                    }
                    File.Copy(srcFile, dstFile, true);
                    restoredFiles++;
                }
            }

            return restoredFiles;
        }

        private static string MakeRelativePath(string rootDir, string fullPath)
        {
            string r = rootDir.TrimEnd('\\') + "\\";
            if (fullPath.StartsWith(r, StringComparison.OrdinalIgnoreCase))
            {
                return fullPath.Substring(r.Length);
            }
            return Path.GetFileName(fullPath);
        }
    }
}
