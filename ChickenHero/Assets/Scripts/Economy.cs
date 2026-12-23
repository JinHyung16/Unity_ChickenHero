using System;
using System.Collections.Generic;
using UnityEngine;

public static class Economy
{
    public const string RemoveAds = "remove_ads";

    [Serializable]
    public class Save
    {
        public int version = 1;
        public int revision;
        public string owner;
        public int gold;
        public int house = 1, feeder = 1, nest = 1;
        public int stage = 1;
        public bool cleared, noAds, intro, blessed;
        public long collectedAt, staminaAt;
        public int stamina = -1;
        public int leaderId = 1;
        public List<int> chickenIds = new List<int> { 1 };
        public List<int> decorIds = new List<int>();
        public List<int> gearLevels = new List<int>(), tickets = new List<int>(), cores = new List<int>();
        public List<int> keysUsed = new List<int>(), adKeys = new List<int>(), bestTiers = new List<int>();
        public List<string> mails = new List<string>();
        public int adDay, adGold, adStamina, adDouble, adBless, battlesSinceAd;
    }

    public static int MaxStage => Data.Stages.Count;
    public static int MaxLevel => Data.Int(ConstantType.MaxLevel);
    public static int UpgradeCost(int level) => Data.Int(ConstantType.UpgradeCost) * level * level;
    public static float Damage(int house) => 10f * (1f + 0.35f * (house - 1));
    public static float FireInterval(int feeder) => 0.4f * Mathf.Pow(0.9f, feeder - 1);
    public static int WaveSize(int wave) => 6 + wave * 3;
    public static float EnemyHp(int stage, int wave) => Data.Const(ConstantType.EnemyHp) * Mathf.Pow(Data.Const(ConstantType.EnemyHpGrowth), wave - 1) * Data.Stages[stage - 1].HealthMultiplier;
    public static float BossHp(int stage) => EnemyHp(stage, Data.Int(ConstantType.WavesPerStage)) * Data.Const(ConstantType.BossHpMultiplier);

    public static int IncomePerMinute(Save save)
    {
        int sum = save.nest;
        foreach (var c in Data.Chickens)
            if (save.chickenIds.Contains(c.Id)) sum += c.Income;
        return sum;
    }

    public static int OfflineGold(long collectedAt, long now, int perMinute)
        => (int)Math.Min(Math.Max(0L, now - collectedAt) / 60, Data.Int(ConstantType.OfflineCapMinutes)) * perMinute;

    public static void Regen(Save save, long now)
    {
        int max = Data.Int(ConstantType.StaminaMax), seconds = Data.Int(ConstantType.StaminaRegenSeconds);
        long gained = Math.Max(0L, now - save.staminaAt) / seconds;
        if (save.stamina < 0 || save.stamina + gained >= max)
        {
            save.stamina = save.stamina < 0 ? max : Math.Max(max, save.stamina);
            save.staminaAt = now;
            return;
        }
        save.stamina += (int)gained;
        save.staminaAt = now < save.staminaAt ? now : save.staminaAt + gained * seconds;
    }

    public static bool AllCollected(Save save) => Data.Chickens.TrueForAll(c => save.chickenIds.Contains(c.Id));

    public static bool Pay(Save save, int cost)
    {
        if (save.gold < cost) return false;
        save.gold -= cost;
        return true;
    }

    public static void NewDay(Save save)
    {
        int today = int.Parse(DateTime.Now.ToString("yyyyMMdd"));
        if (save.adDay == today) return;
        save.adDay = today;
        save.adGold = save.adStamina = save.adDouble = save.adBless = 0;
        for (int i = 0; i < save.keysUsed.Count; i++) save.keysUsed[i] = save.adKeys[i] = 0;
    }

    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public static Save Load()
    {
        var save = JsonUtility.FromJson<Save>(SaveFile.Read() ?? "")
                   ?? new Save { gold = Mathf.Max(0, PlayerPrefs.GetInt("chickenheroGold")) };
        if (save.collectedAt == 0) save.collectedAt = Now;
        Gear.Fill(save);
        Regen(save, Now);
        return save;
    }

    public static bool Deliver(Save save, string product)
    {
        if (save.noAds || save.mails.Contains(product)) return false;
        save.mails.Add(product);
        return true;
    }

    public static void Claim(Save save)
    {
        if (save.mails.Remove(RemoveAds)) save.noAds = true;
    }

    public static void Store(Save save)
    {
        save.revision++;
        Persist(save);
    }

    public static void Persist(Save save) => SaveFile.Write(JsonUtility.ToJson(save));

    public static Save Merge(Save local, Save cloud, string playerId)
    {
        var win = cloud != null && (local.owner != playerId || cloud.revision > local.revision) ? cloud : local;
        win.noAds = local.noAds || (cloud != null && cloud.noAds);
        bool mail = local.mails.Contains(RemoveAds) || (cloud != null && cloud.mails.Contains(RemoveAds));
        win.mails.Clear();
        if (mail) Deliver(win, RemoveAds);
        win.owner = playerId;
        Gear.Fill(win);
        return win;
    }

    public static void SelfCheck()
    {
        int max = Data.Int(ConstantType.StaminaMax), sec = Data.Int(ConstantType.StaminaRegenSeconds);
        var t = new Save { stamina = 0, staminaAt = 1000 };
        Regen(t, 1000 + sec * 2 + 1);
        Debug.Assert(t.stamina == 2 && t.staminaAt == 1000 + sec * 2);
        Regen(t, 1000L + sec * 1000);
        Debug.Assert(t.stamina == max);
        Debug.Assert(!AllCollected(t));
        foreach (var c in Data.Chickens) t.chickenIds.Add(c.Id);
        Debug.Assert(AllCollected(t));
        Save mine = new Save { revision = 9, noAds = true }, theirs = new Save { revision = 3, owner = "a" };
        Debug.Assert(Merge(mine, theirs, "a") == theirs && theirs.noAds, "새로 깐 기기는 클라우드를 따른다");
        Save newer = new Save { revision = 5, owner = "a" }, older = new Save { revision = 4, owner = "a" };
        Debug.Assert(Merge(newer, older, "a") == newer && Merge(older, newer, "a") == newer, "같은 계정은 더 많이 진행한 쪽");
        Debug.Assert(Merge(older, null, "b") == older && older.owner == "b", "클라우드가 비면 이 기기 것을 올린다");
        Save bought = new Save { revision = 1, owner = "a" }, ahead = new Save { revision = 2, owner = "a" };
        Debug.Assert(Deliver(bought, RemoveAds) && !Deliver(bought, RemoveAds) && !bought.noAds, "같은 구매는 우편 한 통");
        Debug.Assert(Merge(bought, ahead, "a") == ahead && ahead.mails.Count == 1, "합쳐도 우편은 남는다");
        Claim(ahead);
        Debug.Assert(ahead.noAds && ahead.mails.Count == 0 && !Deliver(ahead, RemoveAds), "받은 상품은 다시 오지 않는다");
        Debug.Assert(Merge(bought, ahead, "a").mails.Count == 0, "다른 기기에서 받은 우편은 사라진다");
        t.gold = 10;
        Debug.Assert(!Pay(t, 11) && Pay(t, 10) && t.gold == 0);
        Debug.Assert(OfflineGold(1000, 1600, 2) == 20 && OfflineGold(1000, 0, 3) == 0);
        Debug.Assert(Data.Chickens.Exists(c => c.Id == 1) && MaxStage > 0 && Data.Ingredients.Count >= 3);
    }
}
