using System;
using System.Collections.Generic;

[Serializable]
public class GameSaveData
{
    public int saveVersion = 1;
    public int gold = 100;
    public int currentStage = 1;
    public int maxStage = 1;
    public bool firstBossCleared = false;
    public List<string> equippedHeroUids = new List<string>();
    public List<OwnedHeroData> ownedHeroes = new List<OwnedHeroData>();
    public GameSettingsData settings = new GameSettingsData();

    public static GameSaveData CreateDefault()
    {
        return new GameSaveData
        {
            saveVersion = 1,
            gold = 100,
            currentStage = 1,
            maxStage = 1,
            firstBossCleared = false,
            equippedHeroUids = new List<string> { "h_001" },
            ownedHeroes = new List<OwnedHeroData>
            {
                new OwnedHeroData { uid = "h_001", heroId = "bram", level = 1, rarity = 0 }
            },
            settings = new GameSettingsData()
        };
    }
}

[Serializable]
public class OwnedHeroData
{
    public string uid;
    public string heroId; // Always upperrcase: "Bram", "Lyra", "Iona"
    public int level = 1;
    public int rarity = 0; // 0=Green(25), 1=Blue(50), 2=Purple(75), 3=Gold(100)
}

[Serializable]
public class GameSettingsData
{
    public float sfxVolume = 0.5f;
    public float bgmVolume = 0.25f;
    public bool sfxMuted = false;
    public bool bgmMuted = true;
    public string textSize = "md"; // "sm", "md", or "lg"
}