using System.Collections.Generic;

public abstract class TableBaseGroupBase
{
    public abstract void Load(string[] csvLines);
}

public class TableBaseGroup<T> : TableBaseGroupBase where T : TableBaseRow, new()
{
    private readonly Dictionary<int, T> mRows = new Dictionary<int, T>();

    public T Get(int tid) => mRows.TryGetValue(tid, out T row) ? row : null;

    public bool TryGet(int tid, out T row) => mRows.TryGetValue(tid, out row);

    public IReadOnlyDictionary<int, T> All => mRows;

    protected void AddRow(int tid, T row) => mRows[tid] = row;

    // 생성된 Load에서 Enum(...) 컬럼을 읽을 때 쓴다. 비었거나 없는 멤버(숫자 포함)면 경고만 남기고 기본값(0번 멤버)으로 읽어
    // 한 칸 때문에 테이블 로드 전체가 멈추지 않게 한다.
    protected TEnum ParseEnum<TEnum>(string value, int lineIndex, string column) where TEnum : struct, System.Enum
    {
        if (System.Enum.TryParse(value, out TEnum result) && System.Enum.IsDefined(typeof(TEnum), result)
            && !int.TryParse(value, out _))
            return result;

        Logger.Warning($"[{GetType().Name}] {lineIndex + 1}행 {column}: '{value}'은 {typeof(TEnum).Name} 멤버가 아닙니다 → {default(TEnum)}");
        return default;
    }

    public override void Load(string[] csvLines)
    {
        foreach (var line in csvLines)
        {
            var row = new T();
            row.Parse(line);
            AddRow(row.key, row);
        }
    }
}
