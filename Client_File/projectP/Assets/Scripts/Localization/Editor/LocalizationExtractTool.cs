using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Tools/Localization/로컬라이징 추출
// 원문(한국어)을 모아 언어별 로컬라이징 파일을 만든다.
//  - 테이블: Assets/CSV/*.csv 에서 타입 행이 <string>인 컬럼 → 키 {파일명}/{컬럼}/{Tid}
//  - 공용키: Assets/Localization/Source/LocalizeCommon.csv (Key,Korean,Desc) → Common_·Shop_ 처럼 "{분류}_{이름}" 키
// 결과:
//  - Localize_ko.csv : Key,Text              (원문으로 매번 새로 씀)
//  - Localize_en/ja  : Key,Text,Korean,Desc,Status
//      기존 번역(Text)은 유지하고 새 키만 추가한다. Status: NEW = 번역 없음, CHANGED = 번역 후 원문이 바뀜(번역 확인 후 지우기)
public static class LocalizationExtractTool
{
    public const string COMMON_SOURCE_PATH = Localize.FOLDER + "/Source/LocalizeCommon.csv";

    private const string TABLE_FOLDER = "Assets/CSV";
    private const string STATUS_NEW = "NEW";
    private const string STATUS_CHANGED = "CHANGED";
    private static readonly Regex COMMON_KEY_REGEX = new Regex(@"^[A-Z][A-Za-z0-9]*_[A-Za-z0-9_]+$");

    private class Entry
    {
        public string Key;
        public string Korean;
        public string Desc;
        public string Origin; // 에러 메시지용 위치
    }

    private class Translation
    {
        public string Text;
        public string Korean;
        public string Status;
    }

    [MenuItem("Tools/Localization/로컬라이징 추출")]
    public static void ExtractFromMenu() => Extract(true);

    // 결과 요약을 돌려준다. showDialog=false면 창 없이 콘솔에만 남긴다(자동화용).
    public static string Extract(bool showDialog)
    {
        var errors = new List<string>();
        var entries = new List<Entry>();
        CollectTableEntries(entries, errors);
        CollectCommonEntries(entries, errors);

        // 중복 키
        var seen = new Dictionary<string, Entry>();
        foreach (var entry in entries.ToList())
        {
            if (seen.TryGetValue(entry.Key, out var first))
            {
                errors.Add($"키 중복 '{entry.Key}': {first.Origin} / {entry.Origin} → 뒤의 것 무시");
                entries.Remove(entry);
                continue;
            }
            seen[entry.Key] = entry;
        }

        if (!Directory.Exists(Localize.FOLDER))
            Directory.CreateDirectory(Localize.FOLDER);

        WriteSource(entries);

        var report = new StringBuilder();
        report.AppendLine($"키 {entries.Count}개");
        foreach (eLanguage language in Enum.GetValues(typeof(eLanguage)))
        {
            if (language == Localize.SOURCE_LANGUAGE)
                continue;
            report.AppendLine(WriteTranslation(language, entries));
        }

        foreach (string error in errors)
            Logger.Error($"[LocalizationExtract] {error}");

        AssetDatabase.Refresh();
        Localize.Load(); // 에디터 툴·플레이 중인 게임이 새 텍스트를 바로 쓰도록 다시 읽는다

        string summary = report.ToString().TrimEnd();
        Logger.Log($"[LocalizationExtract] 추출 완료\n{summary}");
        if (errors.Count > 0)
            summary += $"\n\n오류 {errors.Count}개 — 콘솔을 확인하세요.";
        if (showDialog)
            EditorUtility.DisplayDialog("로컬라이징 추출", summary, "확인");
        return summary;
    }

    // 에디터 전용: 키 검색(UITextEx)에 쓰는 한국어 원문 목록. 추출된 ko 파일을 읽는다.
    public static List<KeyValuePair<string, string>> LoadSourceKeys()
    {
        var result = new List<KeyValuePair<string, string>>();
        string path = GetPath(Localize.SOURCE_LANGUAGE);
        if (!File.Exists(path))
            return result;

        var rows = CsvUtil.Parse(File.ReadAllText(path));
        for (int i = 1; i < rows.Count; i++)
        {
            if (rows[i].Length > 0 && rows[i][0].Length > 0)
                result.Add(new KeyValuePair<string, string>(rows[i][0], rows[i].Length > 1 ? rows[i][1] : string.Empty));
        }
        return result;
    }

    private static string GetPath(eLanguage language) => $"{Localize.FOLDER}/{Localize.GetFileName(language)}.csv";

    private static void CollectTableEntries(List<Entry> entries, List<string> errors)
    {
        foreach (string file in Directory.GetFiles(TABLE_FOLDER, "*.csv").OrderBy(f => f, StringComparer.Ordinal))
        {
            string tableName = Path.GetFileNameWithoutExtension(file);
            if (tableName == TableManager.ENUM_TABLE_NAME)
                continue;

            // 테이블 로더와 같은 방식(한 줄씩 CsvUtil.SplitLine)으로 읽어야 칸 위치가 맞는다.
            string[] lines = File.ReadAllLines(file);
            if (lines.Length < 3)
                continue;

            string[] headers = CsvUtil.SplitLine(lines[0]).Select(s => s.Trim()).ToArray();
            string[] types = CsvUtil.SplitLine(lines[1]).Select(s => s.Trim()).ToArray();
            int tidIdx = Array.IndexOf(headers, "Tid");

            for (int col = 0; col < types.Length && col < headers.Length; col++)
            {
                if (types[col] != CsvToCsTool.LOCALIZED_STRING_TYPE || headers[col].StartsWith("@"))
                    continue;
                if (tidIdx < 0)
                {
                    errors.Add($"{tableName}.csv: Tid 컬럼이 없어 {headers[col]}의 키를 만들 수 없습니다.");
                    continue;
                }

                for (int row = 3; row < lines.Length; row++)
                {
                    if (string.IsNullOrWhiteSpace(lines[row]))
                        continue;
                    string[] values = CsvUtil.SplitLine(lines[row]);
                    if (values.Length < headers.Length)
                        continue; // 테이블 로더도 건너뛰는 행

                    string tid = values[tidIdx].Trim();
                    entries.Add(new Entry
                    {
                        Key = Localize.MakeTableKey(tableName, headers[col], tid),
                        Korean = values[col].Trim(),
                        Desc = string.Empty,
                        Origin = $"{tableName}.csv {row + 1}행",
                    });
                }
            }
        }
    }

    private static void CollectCommonEntries(List<Entry> entries, List<string> errors)
    {
        if (!File.Exists(COMMON_SOURCE_PATH))
        {
            errors.Add($"{COMMON_SOURCE_PATH} 이 없습니다. 공용키는 추출하지 않았습니다.");
            return;
        }

        var rows = CsvUtil.Parse(File.ReadAllText(COMMON_SOURCE_PATH));
        if (rows.Count == 0)
            return;

        int keyCol = Array.IndexOf(rows[0], "Key");
        int koCol = Array.IndexOf(rows[0], "Korean");
        int descCol = Array.IndexOf(rows[0], "Desc");
        if (keyCol < 0 || koCol < 0)
        {
            errors.Add($"{COMMON_SOURCE_PATH}: 첫 줄에 Key, Korean 컬럼이 필요합니다.");
            return;
        }

        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            string key = keyCol < row.Length ? row[keyCol].Trim() : string.Empty;
            if (key.Length == 0 || key.StartsWith("@"))
                continue;

            string origin = $"LocalizeCommon.csv {i + 1}행";
            if (!COMMON_KEY_REGEX.IsMatch(key))
            {
                errors.Add($"{origin}: '{key}' — 공용키는 '{{분류}}_{{이름}}' 형식(예: Common_Confirm, Shop_BuyTitle)이어야 합니다 → 건너뜀");
                continue;
            }

            entries.Add(new Entry
            {
                Key = key,
                Korean = koCol < row.Length ? row[koCol] : string.Empty,
                Desc = descCol >= 0 && descCol < row.Length ? row[descCol] : string.Empty,
                Origin = origin,
            });
        }
    }

    private static void WriteSource(List<Entry> entries)
    {
        var sb = new StringBuilder();
        sb.Append("Key,Text\n");
        foreach (var entry in entries)
            sb.Append(CsvUtil.JoinLine(new[] { entry.Key, entry.Korean })).Append('\n');
        WriteFile(GetPath(Localize.SOURCE_LANGUAGE), sb.ToString());
    }

    private static string WriteTranslation(eLanguage language, List<Entry> entries)
    {
        string path = GetPath(language);
        var existing = ReadTranslation(path);

        int added = 0, changed = 0, missing = 0;
        var sb = new StringBuilder();
        sb.Append("Key,Text,Korean,Desc,Status\n");
        foreach (var entry in entries)
        {
            string text = string.Empty;
            string status;
            if (existing.TryGetValue(entry.Key, out var old))
            {
                text = old.Text;
                if (string.IsNullOrEmpty(text))
                {
                    status = string.IsNullOrEmpty(entry.Korean) ? string.Empty : STATUS_NEW; // 번역이 없으면 원문이 바뀌었어도 NEW
                }
                else if (old.Korean != entry.Korean)
                {
                    status = STATUS_CHANGED;
                    changed++;
                }
                else if (old.Status == STATUS_CHANGED)
                {
                    status = STATUS_CHANGED; // 번역을 확인한 사람이 지운다
                    changed++;
                }
                else
                {
                    status = string.Empty;
                }
                existing.Remove(entry.Key);
            }
            else
            {
                status = string.IsNullOrEmpty(entry.Korean) ? string.Empty : STATUS_NEW;
                added++;
            }

            if (status == STATUS_NEW)
                missing++;
            sb.Append(CsvUtil.JoinLine(new[] { entry.Key, text, entry.Korean, entry.Desc, status })).Append('\n');
        }

        foreach (var removed in existing)
            Logger.Warning($"[LocalizationExtract] {Localize.GetFileName(language)}: 원문에서 사라진 키 삭제 '{removed.Key}' (번역: {removed.Value.Text})");

        WriteFile(path, sb.ToString());
        return $"{Localize.GetLanguageCode(language)}: 새 키 {added} · 번역 없음 {missing} · 원문 변경 {changed} · 삭제 {existing.Count}";
    }

    private static Dictionary<string, Translation> ReadTranslation(string path)
    {
        var result = new Dictionary<string, Translation>();
        if (!File.Exists(path))
            return result;

        var rows = CsvUtil.Parse(File.ReadAllText(path));
        if (rows.Count == 0)
            return result;

        int keyCol = Array.IndexOf(rows[0], "Key");
        int textCol = Array.IndexOf(rows[0], "Text");
        int koCol = Array.IndexOf(rows[0], "Korean");
        int statusCol = Array.IndexOf(rows[0], "Status");
        if (keyCol < 0)
            return result;

        string Cell(string[] row, int col) => col >= 0 && col < row.Length ? row[col] : string.Empty;
        for (int i = 1; i < rows.Count; i++)
        {
            string key = Cell(rows[i], keyCol);
            if (key.Length == 0)
                continue;
            result[key] = new Translation
            {
                Text = Cell(rows[i], textCol),
                Korean = Cell(rows[i], koCol),
                Status = Cell(rows[i], statusCol),
            };
        }
        return result;
    }

    // 엑셀에서 한글/일본어가 깨지지 않도록 UTF-8 BOM으로 쓴다.
    private static void WriteFile(string path, string content)
    {
        File.WriteAllText(path, content, new UTF8Encoding(true));
    }
}
