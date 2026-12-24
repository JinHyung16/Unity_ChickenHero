using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public static class Gear
{
    public const float BaseCritical = 0.05f, BaseCriticalDamage = 1.5f;

    private static int Grades => Data.Cores.Count;

    public static void Fill(Economy.Save s)
    {
        Economy.Upgrade(s);
        while (s.gearLevels.Count < Data.Equipments.Count) s.gearLevels.Add(1);
        while (s.tickets.Count < Data.Equipments.Count) s.tickets.Add(0);
        while (s.cores.Count < Data.Equipments.Count * Grades) s.cores.Add(0);
        foreach (var list in new[] { s.keysUsed, s.adKeys, s.bestTiers })
            while (list.Count < Data.Dungeons.Count) list.Add(0);
    }

    public static int TicketCost(int part, int level) => Mathf.RoundToInt(Data.Equipments[part].TicketBase * Mathf.Pow(Data.Equipments[part].TicketGrowth, level - 1));
    public static int GoldCost(int part, int level) => Mathf.RoundToInt(Data.Equipments[part].GoldBase * Mathf.Pow(Data.Equipments[part].GoldGrowth, level - 1));

    public static bool IsMax(Economy.Save s, int part) => s.gearLevels[part] >= Data.Equipments[part].MaxLevel;

    public static bool CanUpgrade(Economy.Save s, int part) => !IsMax(s, part)
        && s.tickets[part] >= TicketCost(part, s.gearLevels[part]) && s.gold >= GoldCost(part, s.gearLevels[part]);

    public static bool Upgrade(Economy.Save s, int part)
    {
        if (!CanUpgrade(s, part)) return false;
        s.tickets[part] -= TicketCost(part, s.gearLevels[part]);
        s.gold -= GoldCost(part, s.gearLevels[part]);
        s.gearLevels[part]++;
        return true;
    }

    public static int UpgradeAll(Economy.Save s)
    {
        for (int raised = 0; ; raised++)
        {
            int low = -1;
            for (int i = 0; i < s.gearLevels.Count; i++)
                if (CanUpgrade(s, i) && (low < 0 || s.gearLevels[i] < s.gearLevels[low])) low = i;
            if (low < 0) return raised;
            Upgrade(s, low);
        }
    }

    public static void AddCore(Economy.Save s, int part, int grade) => s.cores[part * Grades + grade - 1]++;
    public static int CoreCount(Economy.Save s, int part, int grade) => s.cores[part * Grades + grade - 1];

    public static int CoreGrade(Economy.Save s, int part)
    {
        for (int g = Grades; g >= 1; g--)
            if (CoreCount(s, part, g) > 0) return g;
        return 0;
    }

    public static int MergeAll(Economy.Save s, bool dry = false)
    {
        int made = 0;
        for (int part = 0; part < Data.Equipments.Count; part++)
            for (int g = 1; g < Grades; g++)
            {
                int need = Data.Cores[g - 1].MergeCount, n = CoreCount(s, part, g) / need;
                made += n;
                if (dry) continue;
                s.cores[part * Grades + g - 1] -= n * need;
                s.cores[part * Grades + g] += n;
            }
        return made;
    }

    public static float Value(Economy.Save s, int part, int level)
    {
        int grade = CoreGrade(s, part);
        return Data.Equipments[part].PerLevel * level * (1f + (grade > 0 ? Data.Cores[grade - 1].Bonus : 0f));
    }

    public static float Stat(Economy.Save s, GearStat stat)
    {
        int part = Data.Equipments.FindIndex(e => e.Stat == stat.ToString());
        return Value(s, part, s.gearLevels[part]);
    }

    public static string Show(int part, float value) => Data.Equipments[part].Stat == nameof(GearStat.Life) ? $"+{value:0.0}" : $"+{value * 100f:0.#}%";

    public static void GiveTickets(Economy.Save s, int count, int weekday, int[] got)
    {
        int today = Data.Equipments.FindIndex(e => e.Weekday == weekday);
        for (int i = 0; i < count; i++)
        {
            int part = today >= 0 && Random.value < 0.5f ? today : Random.Range(0, Data.Equipments.Count);
            s.tickets[part]++;
            got[part]++;
        }
    }

    public static int Tier(Data.Dungeon d, float score)
        => score < d.ScoreBase ? 0 : Mathf.Min(d.MaxTier, 1 + Mathf.FloorToInt(Mathf.Log(score / d.ScoreBase, d.ScoreGrowth) + 0.0001f));

    public static float Threshold(Data.Dungeon d, int tier) => d.ScoreBase * Mathf.Pow(d.ScoreGrowth, tier - 1);
    public static int Reward(Data.Dungeon d, int tier) => tier <= 0 ? 0 : Mathf.RoundToInt(d.RewardBase * Mathf.Pow(d.RewardGrowth, tier - 1));
    public static int RewardGrade(int tier) => Mathf.Min(Grades, 1 + (tier - 1) / 4);

    public static int Keys(Economy.Save s, int index)
    {
        Economy.NewDay(s);
        return Data.Dungeons[index].DailyKeys + s.adKeys[index] - s.keysUsed[index];
    }

    public static bool Unlocked(Economy.Save s, int index) => s.stage >= Data.Dungeons[index].UnlockStage;

    [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
    public static void SelfCheck()
    {
        var old = JsonUtility.FromJson<Economy.Save>("{\"gold\":5}");
        Fill(old);
        Debug.Assert(old.gearLevels.Count == Data.Equipments.Count && old.gearLevels[0] == 1, "장비가 없던 세이브도 열린다");
        var s = new Economy.Save { gold = 100000 };
        Fill(s);
        Debug.Assert(!Upgrade(s, 0), "강화권 없이는 못 올린다");
        s.tickets[0] = s.tickets[1] = TicketCost(0, 1);
        Debug.Assert(UpgradeAll(s) == 2 && s.gearLevels[0] == 2 && s.tickets[0] == 0 && s.gold == 100000 - GoldCost(0, 1) - GoldCost(1, 1));
        float bare = Value(s, 0, 2);
        for (int i = 0; i < 9; i++) AddCore(s, 0, 1);
        Debug.Assert(MergeAll(s, true) == 3 && MergeAll(s) == 4 && CoreGrade(s, 0) == 3 && CoreCount(s, 0, 1) == 0, "9개는 3등급 하나");
        Debug.Assert(Value(s, 0, 2) > bare);
        foreach (var d in Data.Dungeons)
        {
            Debug.Assert(Tier(d, d.ScoreBase * 0.9f) == 0 && Tier(d, 1e20f) == d.MaxTier, $"DungeonData {d.Id}");
            for (int t = 1; t <= d.MaxTier; t++) Debug.Assert(Tier(d, Threshold(d, t) * 1.001f) == t, $"DungeonData {d.Id}: {t}단계 문턱");
        }
        s.keysUsed[0] = 2;
        s.adDay = 1;
        Debug.Assert(Keys(s, 0) == Data.Dungeons[0].DailyKeys, "하루가 바뀌면 열쇠가 찬다");
    }
}
