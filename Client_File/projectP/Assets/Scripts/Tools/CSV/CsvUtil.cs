using System.Collections.Generic;
using System.Text;

// 따옴표를 처리하는 CSV 읽기/쓰기. 칸이 "로 시작하면 다음 "까지 한 칸으로 읽고("" = " 한 글자),
// 칸 중간의 "는 일반 글자로 본다. 엑셀이 저장하는 형식과 같다.
public static class CsvUtil
{
    // 한 줄을 칸으로 나눈다. 따옴표 안의 줄바꿈은 지원하지 않는다(테이블 CSV용).
    public static string[] SplitLine(string line)
    {
        var cells = new List<string>();
        int pos = 0;
        while (true)
        {
            cells.Add(ReadCell(line, ref pos, false));
            if (pos >= line.Length || line[pos] != ',')
                break;
            pos++;
        }
        return cells.ToArray();
    }

    // 파일 전체를 행 목록으로 읽는다. 따옴표 안의 줄바꿈도 한 칸으로 읽는다(로컬라이징 CSV용).
    public static List<string[]> Parse(string text)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrEmpty(text))
            return rows;

        if (text[0] == '﻿')
            text = text.Substring(1);

        int pos = 0;
        while (pos < text.Length)
        {
            var cells = new List<string>();
            while (true)
            {
                cells.Add(ReadCell(text, ref pos, true));
                if (pos < text.Length && text[pos] == ',')
                {
                    pos++;
                    continue;
                }
                break;
            }

            // 줄 끝(\r\n / \n / \r) 넘기기
            if (pos < text.Length && text[pos] == '\r') pos++;
            if (pos < text.Length && text[pos] == '\n') pos++;

            if (cells.Count == 1 && cells[0].Length == 0)
                continue; // 빈 줄
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    // 쉼표·따옴표·줄바꿈이 있으면 따옴표로 감싼다.
    public static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0)
            return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    public static string JoinLine(IEnumerable<string> values)
    {
        var sb = new StringBuilder();
        bool first = true;
        foreach (string value in values)
        {
            if (!first) sb.Append(',');
            sb.Append(Escape(value));
            first = false;
        }
        return sb.ToString();
    }

    private static string ReadCell(string text, ref int pos, bool allowNewLineInQuotes)
    {
        if (pos < text.Length && text[pos] == '"')
        {
            var sb = new StringBuilder();
            pos++;
            while (pos < text.Length)
            {
                char c = text[pos];
                if (c == '"')
                {
                    if (pos + 1 < text.Length && text[pos + 1] == '"')
                    {
                        sb.Append('"');
                        pos += 2;
                        continue;
                    }
                    pos++; // 닫는 따옴표
                    break;
                }
                if (!allowNewLineInQuotes && (c == '\n' || c == '\r'))
                    break;
                sb.Append(c);
                pos++;
            }
            // 닫는 따옴표 뒤 쉼표 전까지 남은 글자는 붙인다(형식 오류 허용).
            while (pos < text.Length && text[pos] != ',' && text[pos] != '\n' && text[pos] != '\r')
                sb.Append(text[pos++]);
            return sb.ToString();
        }

        int start = pos;
        while (pos < text.Length && text[pos] != ',' && text[pos] != '\n' && text[pos] != '\r')
            pos++;
        return text.Substring(start, pos - start);
    }
}
