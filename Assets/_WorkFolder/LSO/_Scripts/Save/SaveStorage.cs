using UnityEngine;

//WebGL에서도 남도록 파일 대신 PlayerPrefs에 담는다
public static class SaveStorage
{
    public const string BestScoreKey = "BestScore";
    public const string TutorialSeenKey = "TutorialSeen";

    private const string Key = "RunSave";
    //저장 형식이 바뀌면 올려서 예전 저장을 버린다
    private const int Version = 1;

    public static bool Exists => TryRead(out _);

    public static bool TryRead(out SaveData data)
    {
        data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
        return data != null && data.Version == Version;
    }

    public static void Write(SaveData data)
    {
        data.Version = Version;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    //음량과 전체화면 설정은 남긴다
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.DeleteKey(TutorialSeenKey);
        Delete();
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
