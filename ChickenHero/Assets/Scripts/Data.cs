using System;
using System.Collections.Generic;
using UnityEngine;

public enum ConstantType
{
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
    AdDoubleDaily,
    AdBlessDaily,
    BlessDamage,
    StartCards,
    ComebackPerLoss,
    ComebackMax,
}

public enum GearStat { Attack, Life, Critical, Speed, CriticalDamage, BossDamage }
public enum DungeonKind { Gold, Gear, Core }
public enum SkillKind { Fan, Lance, Homing, Tornado, Zone, Bomb, Meteor, Bolt }
public enum Trick { None, Burst, Echo, Bounce, Return, Split, Pull, Finale, Cluster, Shards, Storm }

public static class Data
{
    [Serializable] public class Constant { public string ConstantType; public float Value; }
    [Serializable] public class Stage { public int Id, Waves, Summon, GoldPerKill, ClearBonus, Style; public float HealthMultiplier; public string Name, BossName, Taunt, ClearLine, MinionArt, StrongArt, BossArt, BackArt; }
    [Serializable] public class Egg { public int Id, FirstIngredientId, SecondIngredientId, Count; public string Name, Description, IconPath, ColorHex, Skill, SkillArt; public float Damage, Shots, Pierce, Burn, Freeze, Chain, Splash, Poison, Knock, Cooldown, Power, Size; }
    [Serializable] public class Augment { public int Id, Grade, Max; public string Name, Description, Skill, Trick; public float Power, Cooldown, Size, Count; }
    [Serializable] public class Chicken { public int Id, Price, Income; public string Name, ArtPath, ColorHex; public float Size; }
    [Serializable] public class Decor { public int Id, Price; public string Name, ArtPath; public float PositionX, PositionY, Width, Height; }
    [Serializable] public class Equipment { public int Id, MaxLevel, TicketBase, GoldBase, Weekday; public string Name, Stat, StatName, IconPath; public float PerLevel, TicketGrowth, GoldGrowth; }
    [Serializable] public class Core { public int Id, MergeCount; public string Name, ColorHex; public float Bonus; }
    [Serializable] public class Dungeon { public int Id, UnlockStage, DailyKeys, AdKeys, StartCards, Seconds, MaxTier; public string Kind, Name, Description, IconPath, TintHex; public float HealthDoubleSeconds, ScoreBase, ScoreGrowth, RewardBase, RewardGrowth; }
    [Serializable] public class Product { public int Id, Consumable, GoldTimes, Stamina, Tickets, Cores, CoreGrade; public string ProductId, Name, Description, IconPath; }
    [Serializable] public class StageReward { public int Id, Tickets, CoreGrade; public float CoreChance; }
    [Serializable] private class Table<T> { public List<T> rows; }

    public static readonly List<Stage> Stages = Load<Stage>("StageData");
    public static readonly List<Egg> Ingredients = Load<Egg>("IngredientData");
    public static readonly List<Egg> Combos = Load<Egg>("ComboData");
    public static readonly List<Augment> Augments = Load<Augment>("AugmentData");
    public static readonly List<Chicken> Chickens = Load<Chicken>("ChickenData");
    public static readonly List<Decor> Decors = Load<Decor>("DecorData");
    public static readonly List<Equipment> Equipments = Load<Equipment>("EquipmentData");
    public static readonly List<Core> Cores = Load<Core>("CoreData");
    public static readonly List<Dungeon> Dungeons = Load<Dungeon>("DungeonData");
    public static readonly List<StageReward> StageRewards = Load<StageReward>("StageRewardData");
    public static readonly List<Product> Products = Load<Product>("ProductData");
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

    [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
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
        foreach (var list in new[] { Ingredients, Combos })
            foreach (var e in list)
            {
                CheckArt(e.SkillArt);
                Debug.Assert(Enum.IsDefined(typeof(SkillKind), e.Skill) && e.Cooldown > 0f && e.Count > 0 && e.Size > 0f, $"{e.Name}: 스킬 값이 비었다");
            }
        foreach (var a in Augments) Debug.Assert((string.IsNullOrEmpty(a.Skill) || Enum.IsDefined(typeof(SkillKind), a.Skill)) && (string.IsNullOrEmpty(a.Trick) || Enum.IsDefined(typeof(Trick), a.Trick)) && a.Max > 0 && a.Grade >= 1 && a.Grade <= 3, $"AugmentData {a.Id}: 값이 틀렸다");
        foreach (var p in Products) CheckArt(p.IconPath);
        Debug.Assert(Products.Exists(p => p.ProductId == Economy.RemoveAds && p.Consumable == 0), "ProductData에 광고 제거가 없다");
        Debug.Assert(StageRewards.Count == Stages.Count, "StageRewardData 는 스테이지마다 한 줄");
        foreach (var s in Stages) { CheckArt(s.MinionArt); CheckArt(s.StrongArt); CheckArt(s.BossArt); CheckArt(s.BackArt); }
    }

    private static void CheckArt(string path) => Debug.Assert(Art.Get(path) != null, $"그림이 없다: {path}");

    private static List<T> Load<T>(string name)
    {
        var asset = Resources.Load<TextAsset>("GameData/" + name);
        if (asset == null) throw new InvalidOperationException($"Resources/GameData/{name}.json 이 없다");
        return JsonUtility.FromJson<Table<T>>(asset.text).rows;
    }
}
