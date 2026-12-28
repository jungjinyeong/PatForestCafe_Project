using System;
using System.IO;
using CTable;
using UnityEngine;

// 저장 칸 하나를 저장 선택 화면에 보여 줄 때 쓰는 내용.
public class SaveSlotInfo
{
    public int Slot;
    public bool IsEmpty;
    // 파일은 있지만 읽을 수 없다. 이어서 할 수 없고 지울 수만 있다.
    public bool IsBroken;
    public string Name;
    public int Day;
    public int Gold;
    public double PlayTime;
    public DateTime SavedAt;
}

// 저장 칸 3개의 파일을 읽고 쓰고 지운다. 파일 내용과 게임 모델을 잇는 일은 SaveManager가 한다.
public static class SaveSlotFile
{
    public const int SLOT_COUNT = 3;

    // 1번 칸은 칸이 하나뿐이던 때의 파일 이름을 그대로 써서 하던 게임이 이어진다.
    public static string GetPath(int slot) =>
        Path.Combine(Application.persistentDataPath, slot == 1 ? "save.json" : $"save_{slot}.json");

    public static bool Exists(int slot) => File.Exists(GetPath(slot));

    public static bool HasAny()
    {
        for (int slot = 1; slot <= SLOT_COUNT; slot++)
        {
            if (Exists(slot))
                return true;
        }
        return false;
    }

    public static string GetDefaultName(int slot) => Localize.Format("Save_DefaultName", slot);

    // 파일이 없거나 읽을 수 없으면 null.
    public static SaveData Read(int slot)
    {
        if (!Exists(slot))
            return null;

        try
        {
            var data = JsonUtility.FromJson<SaveData>(ReadLegacyKeys(File.ReadAllText(GetPath(slot))));
            if (data?.Items != null)
                return data;
        }
        catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
        {
            Logger.Error($"[SaveSlotFile] {slot}번 저장 파일을 읽을 수 없습니다: {e.Message}");
        }
        return null;
    }

    // 쓰는 도중에 꺼져도 이전 저장이 남도록 임시 파일에 다 쓴 뒤 바꿔 끼운다.
    public static void Write(int slot, SaveData data)
    {
        string path = GetPath(slot);
        string tempPath = path + ".tmp";
        File.WriteAllText(tempPath, JsonUtility.ToJson(data));
        if (File.Exists(path))
            File.Replace(tempPath, path, null);
        else
            File.Move(tempPath, path);
    }

    // 이름만 바꾼다. 마지막으로 저장한 시각은 그대로 둔다.
    public static void Rename(int slot, string name)
    {
        var data = Read(slot);
        if (data == null)
            return;

        var savedAt = File.GetLastWriteTimeUtc(GetPath(slot));
        data.SlotName = name;
        Write(slot, data);
        File.SetLastWriteTimeUtc(GetPath(slot), savedAt);
    }

    public static void Delete(int slot)
    {
        // 읽을 수 없는 파일은 나중에 살려 볼 수 있게 이름만 바꿔 남긴다.
        if (Exists(slot) && Read(slot) == null)
            KeepBroken(slot);
        File.Delete(GetPath(slot));
        File.Delete(GetPath(slot) + ".tmp");
    }

    public static void KeepBroken(int slot) => File.Copy(GetPath(slot), GetPath(slot) + ".broken", true);

    public static SaveSlotInfo GetInfo(int slot)
    {
        var info = new SaveSlotInfo { Slot = slot, Name = GetDefaultName(slot), IsEmpty = !Exists(slot) };
        if (info.IsEmpty)
            return info;

        info.SavedAt = File.GetLastWriteTime(GetPath(slot));
        var data = Read(slot);
        if (data == null)
        {
            info.IsBroken = true;
            return info;
        }

        if (!string.IsNullOrEmpty(data.SlotName))
            info.Name = data.SlotName;
        info.Day = Mathf.Max(1, data.BusinessDay);
        info.PlayTime = data.PlayTime;
        int goldTid = GameInstance.Model.Item.GetWealth(eMoneyType.Gold)?.Tid ?? 0;
        info.Gold = data.Items.Find(i => i.Tid == goldTid)?.Count ?? 0;
        return info;
    }

    // 2026-10 재료 이름을 Material → Ingredient로 바꾸기 전 세이브의 키.
    private static string ReadLegacyKeys(string json) => json.Replace("\"Materials\":", "\"Ingredients\":");
}
