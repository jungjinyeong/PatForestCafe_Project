using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

// 빌드에서 쓰는 CSV를 Addressables에 자동 등록한다(에디터는 파일을 직접 읽으므로 등록 여부와 상관없이 동작).
// - Assets/CSV/*.csv (Enum.csv 제외) → 주소 Table/{파일명}, 라벨 Table   (TableManager가 라벨로 한 번에 로드)
// - Assets/Localization/Localize_*.csv → 주소 Localization/{파일명}       (Localize가 언어별로 로드)
public class TableAddressablesTool : AssetPostprocessor
{
    private const string TABLE_FOLDER = "Assets/CSV/";

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
            Register(path);

        // 대상 폴더 밖으로 옮겨졌거나 이름이 바뀌어 대상이 아니게 되면 등록을 지운다(빌드에서만 읽히는 일을 막기 위해).
        for (int i = 0; i < movedAssets.Length; i++)
        {
            if (!Register(movedAssets[i]) && GetTarget(movedFromAssetPaths[i], out _, out _))
                Unregister(movedAssets[i]);
        }
    }

    [MenuItem("Tools/CSV/테이블·로컬라이징 Addressables 등록")]
    public static void RegisterAll()
    {
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/CSV", Localize.FOLDER }))
        {
            if (Register(AssetDatabase.GUIDToAssetPath(guid)))
                count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[TableAddressablesTool] CSV {count}개를 Addressables에 등록했습니다.");
    }

    // 대상이 아니면 false. 임포트 중에는 SaveAssets를 부르지 않는다(설정은 dirty로 남겨 다음 저장 때 기록).
    private static bool Register(string assetPath)
    {
        if (!GetTarget(assetPath, out string address, out string label))
            return false;

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            return false;

        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        var entry = settings.FindAssetEntry(guid) ?? settings.CreateOrMoveEntry(guid, settings.DefaultGroup, false, false);

        bool changed = false;
        if (entry.address != address)
        {
            entry.SetAddress(address, false);
            changed = true;
        }
        if (label != null && !entry.labels.Contains(label))
        {
            settings.AddLabel(label, false);
            entry.SetLabel(label, true, false, false);
            changed = true;
        }
        if (changed)
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true);
        return true;
    }

    // 등록 대상이면 주소와 라벨(없으면 null)을 돌려준다.
    private static bool GetTarget(string assetPath, out string address, out string label)
    {
        address = null;
        label = null;
        if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".csv"))
            return false;

        string fileName = Path.GetFileNameWithoutExtension(assetPath);
        string directory = Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/";

        if (directory == TABLE_FOLDER)
        {
            if (fileName == TableManager.ENUM_TABLE_NAME)
                return false;
            address = TableManager.ADDRESS_PREFIX + fileName;
            label = TableManager.ADDRESSABLE_LABEL;
            return true;
        }
        if (directory == Localize.FOLDER + "/" && fileName.StartsWith(Localize.FILE_PREFIX))
        {
            address = Localize.ADDRESS_PREFIX + fileName;
            return true;
        }
        return false;
    }

    private static void Unregister(string assetPath)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            return;
        if (settings.RemoveAssetEntry(AssetDatabase.AssetPathToGUID(assetPath), false))
            Debug.Log($"[TableAddressablesTool] '{assetPath}'는 더 이상 테이블/로컬라이징 파일이 아니라 Addressables 등록을 지웠습니다.");
    }
}
