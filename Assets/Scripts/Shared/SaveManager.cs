using System;
using System.IO;
using UnityEngine;

public static class SaveManager
{
    public static GameSaveData Data { get; private set; }
    public static event Action OnDataChanged;

    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "save_data.json");

    public static void Load()
    {
        if (File.Exists(SavePath))
        {
            string json = File.ReadAllText(SavePath);
            Data = JsonUtility.FromJson<GameSaveData>(json);
            if (Data == null)
            {
                Data = GameSaveData.CreateDefault();
                Save();
            }
        }
        else
        {
            Data = GameSaveData.CreateDefault();
            Save();
        }
    }

    public static void Save()
    {
        string json = JsonUtility.ToJson(Data, true);
        File.WriteAllText(SavePath, json);
        OnDataChanged?.Invoke();
    }

    public static void ResetSave()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        Data = GameSaveData.CreateDefault();
        Save();
    }
}