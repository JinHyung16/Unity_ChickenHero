using System;
using System.Text;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using UnityEngine;

public static class CloudSave
{
    private static bool busy;
    private static string last;

    public static string PlayerId { get; private set; }
    public static bool Loaded { get; private set; }

    private static ISavedGameClient Client => PlayGamesPlatform.Instance.SavedGame;

    public static void SignIn() => PlayerId = PlayGamesPlatform.Instance.GetUserId();

    public static void Load(Action<string> done)
    {
        if (PlayerId == null || busy) return;
        Open(meta => Client.ReadBinaryData(meta, (status, data) =>
        {
            busy = false;
            if (status != SavedGameRequestStatus.Success) { Fail("읽기", status); return; }
            Loaded = true;
            last = data == null || data.Length == 0 ? null : Encoding.UTF8.GetString(data);
            done(last);
        }));
    }

    public static void Store(string json, int revision)
    {
        if (!Loaded || busy || json == last) return;
        var update = new SavedGameMetadataUpdate.Builder().WithUpdatedPlayedTime(TimeSpan.FromSeconds(revision)).Build();
        Open(meta => Client.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(json), (status, _) =>
        {
            busy = false;
            if (status == SavedGameRequestStatus.Success) last = json;
            else Fail("쓰기", status);
        }));
    }

    private static void Open(Action<ISavedGameMetadata> done)
    {
        busy = true;
        Client.OpenWithAutomaticConflictResolution("save", DataSource.ReadNetworkOnly, ConflictResolutionStrategy.UseLongestPlaytime, (status, meta) =>
        {
            if (status == SavedGameRequestStatus.Success) done(meta);
            else { busy = false; Fail("열기", status); }
        });
    }

    private static void Fail(string what, SavedGameRequestStatus status) => Debug.LogWarning($"[CloudSave] {what} 실패: {status}");
}
