#if UNITY_EDITOR
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public class CsvToCsTool : OdinEditorWindow
{
    // 타입 행에 <string>으로 적은 컬럼은 로컬라이징 대상. CSV 값(한국어)은 원문으로만 쓰이고(로컬라이징 추출 툴이 읽음),
    // Row에는 {컬럼}Key(키) 필드와 {컬럼}(현재 언어 텍스트) 프로퍼티가 생성된다.
    public const string LOCALIZED_STRING_TYPE = "<string>";
    private const string LOCALIZED_KEY_SUFFIX = "Key";
    private const string LOCALIZED_SOURCE_SUFFIX = "Source";

    [MenuItem("Tools/CSV to CS")]
    private static void OpenWindow() => GetWindow<CsvToCsTool>().Show();

    [Button("Assets/CSV 전체 변환")]
    public void ConvertAllCsvToCs()
    {
        string csvFolder = Path.Combine(Application.dataPath, "CSV");
        if (!Directory.Exists(csvFolder))
        {
            Logger.Error($"CSV 폴더를 찾을 수 없습니다: {csvFolder}");
            return;
        }

        string[] files = Directory.GetFiles(csvFolder, "*.csv");
        if (files.Length == 0)
        {
            Logger.Warning("Assets/CSV 폴더에 CSV 파일이 없습니다.");
            return;
        }

        foreach (string file in files)
        {
            if (IsEnumCsv(file)) continue;

            string[] lines = File.ReadAllLines(file);
            if (lines.Length < 4)
            {
                Logger.Warning($"형식 오류로 건너뜀: {file}");
                continue;
            }
            ProcessCsvFile(file, lines);
        }

        RebuildTableEnumFile();

        AssetDatabase.Refresh();
        Logger.Log($"전체 변환 완료! ({files.Length}개 파일 처리)");
    }

    [Button("TableEnum.cs만 재생성 (Enum.csv)")]
    public void RebuildTableEnumOnly()
    {
        RebuildTableEnumFile();
        AssetDatabase.Refresh();
        Logger.Log("TableEnum.cs 재생성 완료");
    }

    // ──────────────────────────────────────────────
    // Core
    // ──────────────────────────────────────────────

    private void ProcessCsvFile(string filePath, string[] lines)
    {
        string className = Path.GetFileNameWithoutExtension(filePath);
        string[] headers = CsvUtil.SplitLine(lines[0]).Select(s => s.Trim()).ToArray();
        string[] types   = CsvUtil.SplitLine(lines[1]).Select(s => s.Trim()).ToArray();

        SaveFile(className + "Row.cs",   GenerateRowCode(className, headers, types));
        SaveFile(className + "Table.cs", GenerateGroupCode(className, headers, types));
    }

    // ──────────────────────────────────────────────
    // Enum
    // ──────────────────────────────────────────────

    private class EnumMember
    {
        public string Name;
        public string Value; // 비어 있으면 C# 기본(앞 멤버 +1)
        public string Desc;
    }

    private static bool IsEnumCsv(string filePath) =>
        Path.GetFileNameWithoutExtension(filePath) == TableManager.ENUM_TABLE_NAME;

    private static bool IsIdentifier(string s) =>
        System.Text.RegularExpressions.Regex.IsMatch(s, @"^[A-Za-z_][A-Za-z0-9_]*$");

    // Assets/CSV/Enum.csv(enum 정의: 행 순서 = 선언 순서)로 TableEnum.cs를 재생성하고,
    // 다른 CSV의 Enum(...) 컬럼 값이 정의에 있는지, 스크립트에 같은 이름의 enum이 있는지 검사한다.
    private void RebuildTableEnumFile()
    {
        string csvFolder = Path.Combine(Application.dataPath, "CSV");
        if (!Directory.Exists(csvFolder)) return;

        // 1. Enum.csv 읽기
        var enumMap = new Dictionary<string, List<EnumMember>>();
        var order   = new List<string>(); // enum 선언 순서 (Dictionary 열거 순서에 기대지 않음)

        string enumCsvPath = Path.Combine(csvFolder, TableManager.ENUM_TABLE_NAME + ".csv");
        if (File.Exists(enumCsvPath))
        {
            string[] lines = File.ReadAllLines(enumCsvPath);
            for (int row = 3; row < lines.Length; row++)
            {
                if (string.IsNullOrWhiteSpace(lines[row])) continue;
                string[] v = CsvUtil.SplitLine(lines[row]).Select(s => s.Trim()).ToArray();
                string where = $"Enum.csv {row + 1}행";

                if (v.Length < 2 || !IsIdentifier(v[0]) || !IsIdentifier(v[1]))
                {
                    Logger.Error($"[CsvToCs] {where}: EnumName/Member가 올바른 이름이 아닙니다 → 건너뜀 ({lines[row]})");
                    continue;
                }
                string value = v.Length > 2 ? v[2] : "";
                if (value.Length > 0 && !int.TryParse(value, out _))
                {
                    Logger.Error($"[CsvToCs] {where}: Value '{value}'는 정수가 아닙니다 → 비운 것으로 처리");
                    value = "";
                }

                if (!enumMap.TryGetValue(v[0], out var members))
                {
                    members = new List<EnumMember>();
                    enumMap[v[0]] = members;
                    order.Add(v[0]);
                }
                if (members.Any(m => m.Name == v[1]))
                {
                    Logger.Error($"[CsvToCs] {where}: {v[0]}.{v[1]} 중복 → 건너뜀");
                    continue;
                }
                // 설명에 쉼표가 있으면 Split으로 쪼개지므로 나머지 칸을 다시 이어 붙인다.
                string desc = v.Length > 3 ? string.Join(",", v.Skip(3)).TrimEnd(',') : "";
                members.Add(new EnumMember { Name = v[1], Value = value, Desc = desc });
            }
        }
        else
        {
            Logger.Warning($"[CsvToCs] {enumCsvPath} 이 없습니다. 테이블 값에서 enum을 모읍니다.");
        }

        // 2. 테이블의 Enum(...) 컬럼 검사. 정의에 없는 enum은 값을 모아 뒤에 붙여 컴파일은 되게 한다.
        foreach (string file in Directory.GetFiles(csvFolder, "*.csv"))
        {
            if (IsEnumCsv(file)) continue;

            string[] lines = File.ReadAllLines(file);
            if (lines.Length < 4) continue;

            string tableName = Path.GetFileName(file);
            string[] types = CsvUtil.SplitLine(lines[1]).Select(s => s.Trim()).ToArray();

            for (int col = 0; col < types.Length; col++)
            {
                if (!types[col].StartsWith("Enum")) continue;

                string enumName = types[col].Replace("Enum(", "").Replace(")", "").Trim();
                if (!IsIdentifier(enumName))
                {
                    Logger.Error($"[CsvToCs] {tableName} {col + 1}열: 타입 '{types[col]}'의 enum 이름이 올바르지 않습니다 → 건너뜀");
                    continue;
                }
                if (!enumMap.TryGetValue(enumName, out var members))
                {
                    Logger.Error($"[CsvToCs] {tableName}: {enumName}이 Enum.csv에 없습니다. 테이블 값으로 임시 생성합니다 — Enum.csv에 추가하세요.");
                    members = new List<EnumMember>();
                    enumMap[enumName] = members;
                    order.Add(enumName);
                }

                for (int row = 3; row < lines.Length; row++)
                {
                    string[] values = CsvUtil.SplitLine(lines[row]);
                    if (col >= values.Length) continue;
                    string val = values[col].Trim();
                    if (string.IsNullOrEmpty(val) || members.Any(m => m.Name == val)) continue;

                    if (!IsIdentifier(val))
                    {
                        // 숫자·한글 등은 멤버 이름이 될 수 없어 추가하면 컴파일이 깨진다. 로드 시 기본값으로 읽힌다.
                        Logger.Error($"[CsvToCs] {tableName} {row + 1}행: '{val}'은 {enumName} 멤버 이름이 아닙니다. Enum.csv의 멤버 이름으로 고치세요.");
                        continue;
                    }
                    Logger.Error($"[CsvToCs] {tableName} {row + 1}행: '{val}'은 {enumName}에 없는 값입니다. 임시로 멤버에 추가합니다 — Enum.csv에 추가하세요.");
                    members.Add(new EnumMember { Name = val, Value = "", Desc = $"Enum.csv에 없음 ({tableName})" });
                }
            }
        }

        if (order.Count == 0) return;

        // 3. Assets/CTable 밖 스크립트에 같은 이름의 enum이 있으면 컴파일 에러가 나므로 알려준다.
        ReportDuplicateEnumsInScripts(order);

        // 4. 생성
        var sb = new StringBuilder();
        sb.AppendLine("// 자동 생성 파일 — Assets/CSV/Enum.csv를 고치고 Tools/CSV to CS로 다시 만드세요.");
        sb.AppendLine("namespace CTable");
        sb.AppendLine("{");
        for (int i = 0; i < order.Count; i++)
        {
            if (i > 0) sb.AppendLine();
            sb.AppendLine($"    public enum {order[i]}");
            sb.AppendLine("    {");
            foreach (var m in enumMap[order[i]])
            {
                string value = m.Value.Length > 0 ? $" = {m.Value}" : "";
                string desc  = m.Desc.Length > 0 ? $" // {m.Desc}" : "";
                sb.AppendLine($"        {m.Name}{value},{desc}");
            }
            sb.AppendLine("    }");
        }
        sb.Append("}");

        SaveFile("TableEnum.cs", sb.ToString());
    }

    private void ReportDuplicateEnumsInScripts(List<string> enumNames)
    {
        string ctableFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "CTable"));
        string scriptsFolder = Path.Combine(Application.dataPath, "Scripts");
        if (!Directory.Exists(scriptsFolder)) return;

        foreach (string file in Directory.GetFiles(scriptsFolder, "*.cs", SearchOption.AllDirectories))
        {
            if (Path.GetFullPath(file).StartsWith(ctableFolder)) continue;

            string text = File.ReadAllText(file);
            foreach (string name in enumNames)
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(text, $@"\benum\s+{System.Text.RegularExpressions.Regex.Escape(name)}\b"))
                {
                    string rel = "Assets" + file.Substring(Application.dataPath.Length).Replace('\\', '/');
                    Logger.Error($"[CsvToCs] {name}이 {rel}에도 정의돼 있습니다. Enum.csv로 옮겼다면 스크립트 쪽 정의를 지우세요(같은 namespace면 컴파일 에러).");
                }
            }
        }
    }

    // ──────────────────────────────────────────────
    // Code generators
    // ──────────────────────────────────────────────

    private string GenerateRowCode(string className, string[] headers, string[] types)
    {
        var fields = new StringBuilder();
        for (int i = 0; i < headers.Length; i++)
        {
            if (headers[i].StartsWith("@")) continue;

            string type = types[i];
            if (type == LOCALIZED_STRING_TYPE)
            {
                // 필드에는 로컬라이징 키와 CSV 원문(키가 아직 추출되지 않았을 때 대신 표시), 같은 이름의 프로퍼티는 현재 언어 텍스트
                fields.AppendLine($"        public string {headers[i]}{LOCALIZED_KEY_SUFFIX};");
                fields.AppendLine($"        public string {headers[i]}{LOCALIZED_SOURCE_SUFFIX};");
                fields.AppendLine($"        public string {headers[i]} => Localize.Get({headers[i]}{LOCALIZED_KEY_SUFFIX}, {headers[i]}{LOCALIZED_SOURCE_SUFFIX});");
                continue;
            }
            if (type.StartsWith("["))         type = "List<int>";
            else if (type.StartsWith("Enum")) type = type.Replace("Enum(", "").Replace(")", "").Trim();

            fields.AppendLine($"        public {type} {headers[i]};");
        }

        return $@"using System;
using System.Collections.Generic;

namespace CTable
{{
    [Serializable]
    public class {className}Row : TableBaseRow
    {{
        public override int key => Tid;
{fields}    }}
}}";
    }

    private string GenerateGroupCode(string className, string[] headers, string[] types)
    {
        var parseLines = new StringBuilder();
        int tidIdx = Array.IndexOf(headers, "Tid");
        for (int colIdx = 0; colIdx < headers.Length; colIdx++)
        {
            if (headers[colIdx].StartsWith("@")) continue;

            string parseLine;
            if (types[colIdx] == LOCALIZED_STRING_TYPE)
            {
                if (tidIdx < 0)
                {
                    Logger.Error($"[CsvToCs] {className}.csv: <string> 컬럼은 Tid 컬럼이 있어야 키를 만들 수 있습니다 → {headers[colIdx]} 건너뜀");
                    continue;
                }
                parseLine = $"row.{headers[colIdx]}{LOCALIZED_KEY_SUFFIX} = Localize.MakeTableKey(\"{className}\", \"{headers[colIdx]}\", values[{tidIdx}].Trim());"
                          + $"\n                row.{headers[colIdx]}{LOCALIZED_SOURCE_SUFFIX} = values[{colIdx}].Trim();";
            }
            else
            {
                parseLine = BuildParseStatement(headers[colIdx], types[colIdx], colIdx);
            }
            parseLines.AppendLine($"                {parseLine}");
        }

        return $@"using System;
using System.Collections.Generic;
using System.Linq;

namespace CTable
{{
    public class {className}Table : TableBaseGroup<{className}Row>
    {{
        public override void Load(string[] lines)
        {{
            for (int i = 3; i < lines.Length; i++)
            {{
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] values = CsvUtil.SplitLine(line);
                if (values.Length < {headers.Length}) continue;

                var row = new {className}Row();
{parseLines}
                AddRow(row.Tid, row);
            }}
        }}
    }}
}}";
    }

    private string BuildParseStatement(string fieldName, string rawType, int colIdx)
    {
        string col = $"values[{colIdx}].Trim()";

        if (rawType == "int")
            return $"row.{fieldName} = int.TryParse({col}, out int _{fieldName}) ? _{fieldName} : 0;";

        if (rawType == "float")
            return $"row.{fieldName} = float.TryParse({col}, out float _{fieldName}) ? _{fieldName} : 0f;";

        if (rawType == "long")
            return $"row.{fieldName} = long.TryParse({col}, out long _{fieldName}) ? _{fieldName} : 0;";

        if (rawType == "bool")
            return $"row.{fieldName} = bool.TryParse({col}, out bool _{fieldName}) && _{fieldName};";

        if (rawType == "string")
            return $"row.{fieldName} = {col};";

        if (rawType.StartsWith("Enum"))
        {
            string enumType = rawType.Replace("Enum(", "").Replace(")", "").Trim();
            return $"row.{fieldName} = ParseEnum<{enumType}>({col}, i, \"{fieldName}\");";
        }

        if (rawType.StartsWith("["))
            return $"row.{fieldName} = string.IsNullOrEmpty({col}) ? new List<int>() : {col}.Split('|').Select(int.Parse).ToList();";

        return $"row.{fieldName} = {col};";
    }

    // ──────────────────────────────────────────────
    // File I/O
    // ──────────────────────────────────────────────

    private void SaveFile(string fileName, string content)
    {
        string folderPath = Application.dataPath + "/CTable";
        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
        File.WriteAllText(Path.Combine(folderPath, fileName), content, Encoding.UTF8);
    }
}
#endif
