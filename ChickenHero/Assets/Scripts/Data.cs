using System;
using System.Collections.Generic;
using UnityEngine;

public enum ConstantType
{
    WavesPerStage,
    MaxLevel,
    UpgradeCost,
    OfflineCapMinutes,
    EnemyHp,
    EnemyHpGrowth,
    BossHpMultiplier,
    StaminaMax,
    StaminaPerBattle,
    StaminaRegenSeconds,
    StaminaGoldAmount,
    StaminaGoldCost,
    AdGoldPerStage,
    AdGoldDaily,
    AdStaminaAmount,
    AdStaminaDaily,
    InterstitialEvery,
    AdDoubleDaily,
    AdBlessDaily,
    BlessDamage,
    SkyInterval,
}

public enum GearStat { Attack, Life, Critical, Speed, CriticalDamage, BossDamage }
public enum DungeonKind { Gold, Gear, Core }

public static class Data
{
    [Serializable] public class Constant { public string ConstantType; public float Value; }
    [Serializable] public class Stage { public int Id, GoldPerKill, ClearBonus, Style; public float HealthMultiplier; public string Name, BossName, Taunt, ClearLine, MinionArt, StrongArt, BossArt, TintHex; }
    [Serializable] public class Egg { public int Id, FirstIngredientId, SecondIngredientId; public string Name, Description, IconPath, ColorHex; public float Damage, Shots, Pierce, Burn, Freeze, Chain, Splash, Poison, Knock, Sky; }
    [Serializable] public class Chicken { public int Id, Price, Income; public string Name, ArtPath, ColorHex; public float Size; }
    [Serializable] public class Decor { public int Id, Price; public string Name, ArtPath; public float PositionX, PositionY, Width, Height; }
    [Serializable] public class Equipment { public int Id, MaxLevel, TicketBase, GoldBase, Weekday; public string Name, Stat, StatName, IconPath; public float PerLevel, TicketGrowth, GoldGrowth; }
    [Serializable] public class Core { public int Id, MergeCount; public string Name, ColorHex; public float Bonus; }
    [Serializable] public class Dungeon { public int Id, UnlockStage, DailyKeys, AdKeys, StartCards, Seconds, MaxTier; public string Kind, Name, Description, RewardName, IconPath, TintHex; public float HealthDoubleSeconds, ScoreBase, ScoreGrowth, RewardBase, RewardGrowth; }
    [Serializable] public class StageReward { public int Id, Tickets, CoreGrade; public float CoreChance; }
    [Serializable] private class Table<T> { public List<T> rows; }

    public static readonly List<Stage> Stages = Load<Stage>("StageData");
    public static readonly List<Egg> Ingredients = Load<Egg>("IngredientData");
    public static readonly List<Egg> Combos = Load<Egg>("ComboData");
    public static readonly List<Chicken> Chickens = Load<Chicken>("ChickenData");
    public static readonly List<Decor> Decors = Load<Decor>("DecorData");
    public static readonly List<Equipment> Equipments = Load<Equipment>("EquipmentData");
    public static readonly List<Core> Cores = Load<Core>("CoreData");
    public static readonly List<Dungeon> Dungeons = Load<Dungeon>("DungeonData");
    public static readonly List<StageReward> StageRewards = Load<StageReward>("StageRewardData");
    private static readonly float[] constants = Index(Load<Constant>("ConstantData"));

    public static float Const(ConstantType type)
    {
        float value = constants[(int)type];
        if (float.IsNaN(value)) throw new KeyNotFoundException($"ConstantData에 {type} 가 없다");
        return value;
    }

    private static float[] Index(List<Constant> rows)
    {
        var values = new float[Enum.GetValues(typeof(ConstantType)).Length];
        for (int i = 0; i < values.Length; i++)
        {
            string name = ((ConstantType)i).ToString();
            var row = rows.Find(c => c.ConstantType == name);
            values[i] = row == null ? float.NaN : row.Value;
        }
        return values;
    }

    public static int Int(ConstantType type) => Mathf.RoundToInt(Const(type));

    public static void SelfCheck()
    {
        foreach (ConstantType type in Enum.GetValues(typeof(ConstantType))) Const(type);
        foreach (var path in Chickens.ConvertAll(c => c.ArtPath)) CheckArt(path);
        foreach (var path in Decors.ConvertAll(c => c.ArtPath)) CheckArt(path);
        foreach (var path in Combos.ConvertAll(c => c.IconPath)) CheckArt(path);
        foreach (var path in Equipments.ConvertAll(e => e.IconPath)) CheckArt(path);
        foreach (var path in Dungeons.ConvertAll(d => d.IconPath)) CheckArt(path);
        foreach (GearStat stat in Enum.GetValues(typeof(GearStat))) Debug.Assert(Equipments.Exists(e => e.Stat == stat.ToString()), $"EquipmentData에 {stat} 가 없다");
        foreach (var d in Dungeons) Debug.Assert(Enum.IsDefined(typeof(DungeonKind), d.Kind), $"DungeonData {d.Id}: Kind 가 없다");
        foreach (var d in Dungeons) Debug.Assert(d.Seconds > 0, $"DungeonData {d.Id}: 시간이 없으면 얼리고 밀치는 조합으로 판이 끝나지 않는다");
        Debug.Assert(StageRewards.Count == Stages.Count, "StageRewardData 는 스테이지마다 한 줄");
        foreach (var s in Stages) { CheckArt(s.MinionArt); CheckArt(s.StrongArt); CheckArt(s.BossArt); }
    }

    private static void CheckArt(string path) => Debug.Assert(Art.Get(path) != null, $"그림이 없다: {path}");

    private static List<T> Load<T>(string name)
    {
        var asset = Resources.Load<TextAsset>("GameData/" + name);
        if (asset == null) throw new InvalidOperationException($"Resources/GameData/{name}.json 이 없다");
        return JsonUtility.FromJson<Table<T>>(asset.text).rows;
    }
}
