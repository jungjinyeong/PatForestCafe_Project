using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if !UNITY_EDITOR
using UnityEngine.AddressableAssets;
#endif

public class TableManager
{
    // Assets/CSV/Enum.csv는 데이터 테이블이 아니라 CsvToCsTool이 TableEnum.cs를 만들 때 쓰는 enum 정의 파일이다.
    public const string ENUM_TABLE_NAME = "Enum";

    // 빌드에서 테이블 CSV를 찾는 Addressables 라벨/주소 접두어. 주소 = Table/{파일명}
    public const string ADDRESSABLE_LABEL = "Table";
    public const string ADDRESS_PREFIX = "Table/";

    // 키: Row 타입 (e.g. CTable.ItemRow), 값: 해당 TableBaseGroup 인스턴스
    private readonly Dictionary<Type, TableBaseGroupBase> mTables = new Dictionary<Type, TableBaseGroupBase>();

    public void LoadAllTables()
    {
#if UNITY_EDITOR
        string csvFolder = Path.Combine(Application.dataPath, "CSV");
        if (!Directory.Exists(csvFolder))
        {
            Logger.Warning($"[TableManager] CSV 폴더를 찾을 수 없습니다: {csvFolder}");
            return;
        }

        foreach (string filePath in Directory.GetFiles(csvFolder, "*.csv"))
        {
            string tableName = Path.GetFileNameWithoutExtension(filePath);
            string[] lines = File.ReadAllLines(filePath);
            RegisterTable(tableName, lines);
        }
#else
        // 빌드 환경: Assets/CSV/*.csv는 Addressables 라벨 Table로 등록돼 있다(TableAddressablesTool이 자동 등록).
        var handle = Addressables.LoadAssetsAsync<TextAsset>(ADDRESSABLE_LABEL, null);
        IList<TextAsset> csvAssets = handle.WaitForCompletion();
        if (csvAssets == null)
        {
            Logger.Error($"[TableManager] Addressables 라벨 '{ADDRESSABLE_LABEL}'의 테이블을 불러오지 못했습니다.");
        }
        else
        {
            foreach (TextAsset csv in csvAssets)
            {
                string[] lines = csv.text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                RegisterTable(csv.name, lines);
            }
        }
        Addressables.Release(handle);
#endif
    }

    private void RegisterTable(string tableName, string[] lines)
    {
        if (tableName == ENUM_TABLE_NAME) return;

        // 생성된 그룹 클래스는 CTable 네임스페이스에 위치
        string tableClassName = $"CTable.{tableName}Table";
        Type tableType = FindType(tableClassName);

        if (tableType == null)
        {
            Logger.Warning($"[TableManager] 그룹 클래스를 찾을 수 없습니다: {tableClassName}");
            return;
        }

        var table = (TableBaseGroupBase)Activator.CreateInstance(tableType);
        table.Load(lines);

        // TableBaseGroup<T>의 T(Row 타입)를 리플렉션으로 추출해 키로 사용
        Type baseType = tableType.BaseType;
        if (baseType != null && baseType.IsGenericType)
        {
            Type rowType = baseType.GetGenericArguments()[0];
            mTables[rowType] = table;
            Logger.Log($"[TableManager] {tableName} 로드 완료 ({rowType.FullName})");
        }
    }

    private static Type FindType(string fullTypeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = assembly.GetType(fullTypeName);
            if (t != null) return t;
        }
        return null;
    }

    /// <summary>
    /// Tid로 Row를 반환합니다. 예: TableManager.Instance.Get&lt;CTable.ItemRow&gt;(1001)
    /// </summary>
    public T Get<T>(int tid) where T : TableBaseRow, new()
    {
        var group = GetTable<T>();
        if (group != null)
        {
            return group.Get(tid);
        }
        Logger.Warning($"[TableManager] {typeof(T).FullName}에 해당하는 그룹을 찾을 수 없습니다.");
        return null;
    }

    /// <summary>
    /// Row 타입에 해당하는 TableBaseGroup 전체를 반환합니다.
    /// </summary>
    public TableBaseGroup<T> GetTable<T>() where T : TableBaseRow, new()
    {
        if (mTables.TryGetValue(typeof(T), out TableBaseGroupBase groupBase) &&
            groupBase is TableBaseGroup<T> group)
        {
            return group;
        }
        return null;
    }
}
