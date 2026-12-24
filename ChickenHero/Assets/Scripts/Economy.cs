using System;
using System.Collections.Generic;
using UnityEngine;

public static class Economy
{
    public const string RemoveAds = "remove_ads";

    [Serializable]
    public class Save
    {
        public int version = 2;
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
        public List<string> mails = new List<string>(), claimed = new List<string>();
        public int losses;
        public int adDay, adGold, adStamina, adDouble, adBless;
    }

    public static int MaxStage => Data.Stages.Count;
    public static int MaxLevel => Data.Int(ConstantType.MaxLevel);
    public static int UpgradeCost(int level) => Data.Int(ConstantType.UpgradeCost) * level * level;
    public static float Damage(int house) => 10f * (1f + 0.35f * (house - 1));
    public static float FireInterval(int feeder) => 0.4f / (1f + 0.1f * (feeder - 1));
    public static int WaveSize(int wave) => 8 + wave * 5;
    public static float EnemyHp(int stage, int wave) => Data.Const(ConstantType.EnemyHp) * Mathf.Pow(Data.Const(ConstantType.EnemyHpGrowth), wave - 1) * Data.Stages[stage - 1].HealthMultiplier;
    public static float BossHp(int stage) => EnemyHp(stage, Data.Stages[stage - 1].Waves) * Data.Const(ConstantType.BossHpMultiplier) * (IsChapterEnd(stage) ? 1f : 0.6f);

    public static float Comeback(Save save, int stage) => stage == save.stage ? Mathf.Min(Data.Const(ConstantType.ComebackMax), save.losses * Data.Const(ConstantType.ComebackPerLoss)) : 0f;

    public const int StagesPerChapter = 10;
    public static int Chapter(int stage) => (stage - 1) / StagesPerChapter;
    public static bool IsChapterEnd(int stage) => stage % StagesPerChapter == 0;
    public static string StageLabel(int stage) => $"{Chapter(stage) + 1}-{(stage - 1) % StagesPerChapter + 1}";
    public static int AdGold(Save save) => Data.Int(ConstantType.AdGoldPerStage) * save.stage;

    public static void Upgrade(Save save)
    {
        if (save.version >= 2) return;
        save.version = 2;
        save.stage = Mathf.Min((save.stage - 1) * StagesPerChapter + 1, MaxStage);
    }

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

    public static Data.Product Product(string mail) => Data.Products.Find(p => p.ProductId == mail.Split(':')[0]);

    public static bool Deliver(Save save, string product, string order = "")
    {
        bool ads = product == RemoveAds;
        string mail = ads ? product : $"{product}:{order}";
        if (ads && save.noAds || Product(product) == null || save.mails.Contains(mail) || save.claimed.Contains(mail)) return false;
        save.mails.Add(mail);
        return true;
    }

    public static void Claim(Save save)
    {
        foreach (string mail in save.mails)
        {
            if (mail == RemoveAds) { save.noAds = true; continue; }
            save.claimed.Add(mail);
            var product = Product(mail);
            if (product == null) continue;
            save.gold += product.GoldTimes * AdGold(save);
            save.stamina += product.Stamina;
            for (int part = 0; part < Data.Equipments.Count; part++)
            {
                save.tickets[part] += product.Tickets;
                for (int i = 0; i < product.Cores; i++) Gear.AddCore(save, part, product.CoreGrade);
            }
        }
        save.mails.Clear();
        if (save.claimed.Count > 30) save.claimed.RemoveRange(0, save.claimed.Count - 30);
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
        var lose = win == local ? cloud : local;
        if (lose != null)
        {
            foreach (string mail in lose.claimed) if (!win.claimed.Contains(mail)) win.claimed.Add(mail);
            foreach (string mail in lose.mails) if (!win.mails.Contains(mail)) win.mails.Add(mail);
        }
        win.mails.RemoveAll(mail => mail == RemoveAds ? win.noAds : win.claimed.Contains(mail));
        win.owner = playerId;
        Gear.Fill(win);
        return win;
    }

    [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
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
        t.losses = 1000;
        Debug.Assert(Comeback(t, 1) == Data.Const(ConstantType.ComebackMax) && Comeback(t, 2) == 0f && Comeback(new Save(), 1) == 0f, "연패 보정은 도전 중인 스테이지에만, 상한까지");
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
        Save rich = new Save { stamina = 5 }, other = new Save { revision = 9, owner = "a" };
        Gear.Fill(rich);
        foreach (var p in Data.Products) if (p.Consumable == 1) Debug.Assert(Deliver(rich, p.ProductId, "x") && !Deliver(rich, p.ProductId, "x") && Deliver(rich, p.ProductId, "y"), "같은 주문은 한 통, 다른 주문은 따로");
        rich.owner = "a";
        int waiting = rich.mails.Count;
        Debug.Assert(Merge(rich, other, "a") == other && other.mails.Count == waiting, "합쳐도 산 상품은 남는다");
        Claim(other);
        Debug.Assert(other.mails.Count == 0 && other.gold > 0 && other.stamina > 0 && other.tickets[0] > 0 && Gear.CoreGrade(other, 0) > 0);
        Debug.Assert(!Deliver(other, other.claimed[0].Split(':')[0], "x") && Merge(rich, other, "a").mails.Count == 0, "받은 주문은 다시 오지 않는다");
        var old = JsonUtility.FromJson<Save>("{\"version\":1,\"stage\":4}");
        Upgrade(old);
        Upgrade(old);
        Debug.Assert(old.stage == 31 && StageLabel(old.stage) == "4-1" && StageLabel(10) == "1-10", "옛 스테이지는 챕터가 된다");
        t.gold = 10;
        Debug.Assert(!Pay(t, 11) && Pay(t, 10) && t.gold == 0);
        Debug.Assert(OfflineGold(1000, 1600, 2) == 20 && OfflineGold(1000, 0, 3) == 0);
        Debug.Assert(Data.Chickens.Exists(c => c.Id == 1) && MaxStage > 0 && Data.Ingredients.Count >= 3);
    }
}
