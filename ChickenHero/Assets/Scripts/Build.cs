using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Build
{
    public class Arm { public Data.Egg egg; public float rank, wait; }

    public const int MaxSlots = 4, MaxLevel = 3;
    public const int ShotgunId = 6;

    public readonly Dictionary<int, int> levels = new Dictionary<int, int>();
    public readonly Dictionary<int, float> fused = new Dictionary<int, float>();
    public readonly List<Arm> arms = new List<Arm>();
    public Data.Egg last;
    public Data.Egg lastCombo;

    public float damage, burn, freeze, splash, poison, knock;
    public int shots, pierce, chain;

    public bool CanFuse(Data.Egg combo) => !fused.ContainsKey(combo.Id) && levels.ContainsKey(combo.FirstIngredientId) && levels.ContainsKey(combo.SecondIngredientId);

    public bool CanTake(Data.Egg item) =>
        levels.TryGetValue(item.Id, out int level) ? level < MaxLevel : levels.Count < MaxSlots;

    public void Pick(Data.Egg egg)
    {
        if (egg.FirstIngredientId == 0) levels[egg.Id] = (levels.TryGetValue(egg.Id, out int level) ? level : 0) + 1;
        else
        {
            fused[egg.Id] = 1f + 0.25f * (levels[egg.FirstIngredientId] + levels[egg.SecondIngredientId] - 2);
            lastCombo = egg;
            levels.Remove(egg.FirstIngredientId);
            levels.Remove(egg.SecondIngredientId);
        }
        last = egg;
        Recalculate();
    }

    private void Recalculate()
    {
        damage = 1f;
        burn = freeze = splash = poison = knock = 0f;
        shots = 1;
        pierce = chain = 0;
        foreach (var pair in fused) Equip(Data.Combos.Find(x => x.Id == pair.Key), pair.Value, pair.Value);
        foreach (var pair in levels) Equip(Data.Ingredients.Find(x => x.Id == pair.Key), pair.Value, 1f + 0.5f * (pair.Value - 1));
        arms.RemoveAll(a => a.egg.FirstIngredientId == 0 && !levels.ContainsKey(a.egg.Id));
    }

    private void Equip(Data.Egg egg, float power, float rank)
    {
        Add(egg, power);
        var arm = arms.Find(a => a.egg == egg);
        if (arm == null) arms.Add(arm = new Arm { egg = egg, wait = 0.6f });
        arm.rank = rank;
    }

    private void Add(Data.Egg e, float power)
    {
        damage += e.Damage * power;
        burn += e.Burn * power;
        freeze = Mathf.Min(1f, freeze + e.Freeze * power);
        splash = Mathf.Max(splash, e.Splash * (1f + 0.15f * (power - 1f)));
        chain += Mathf.RoundToInt(e.Chain * power);
        shots += Mathf.RoundToInt(e.Shots * power);
        pierce += Mathf.RoundToInt(e.Pierce * power);
        poison += e.Poison * power;
        knock += e.Knock * power;
    }

    public List<Data.Egg> Offer(int count)
    {
        var offer = new List<Data.Egg>();
        var ready = Data.Combos.Where(CanFuse).ToList();
        if (ready.Count > 0) offer.Add(ready[Random.Range(0, ready.Count)]);
        var pool = Data.Ingredients.Where(CanTake).ToList();
        while (offer.Count < count && pool.Count > 0)
        {
            int i = Random.Range(0, pool.Count);
            offer.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return offer;
    }

    public string Summary() => string.Join(" · ",
        fused.Keys.Select(id => Data.Combos.Find(x => x.Id == id).Name)
            .Concat(levels.Select(p => $"{Data.Ingredients.Find(x => x.Id == p.Key).Name}{p.Value}")));

    public Build() => Recalculate();

    public static void SelfCheck()
    {
        foreach (var c in Data.Combos)
        {
            var build = new Build();
            var a = Data.Ingredients.Find(x => x.Id == c.FirstIngredientId);
            var b = Data.Ingredients.Find(x => x.Id == c.SecondIngredientId);
            Debug.Assert(a != null && b != null, $"ComboData {c.Id}: 재료 Id 가 IngredientData 에 없다");
            if (a == null || b == null) continue;
            build.Pick(a);
            Debug.Assert(!build.CanFuse(c), $"{c.Id}: 재료 하나로는 합쳐지면 안 된다");
            build.Pick(b);
            Debug.Assert(build.CanFuse(c) && build.Offer(3)[0] != null, $"{c.Id}: 조합이 가능해야 한다");
            build.Pick(c);
            Debug.Assert(build.levels.Count == 0 && build.fused.ContainsKey(c.Id), $"{c.Id}: 합치면 재료 칸이 비어야 한다");
            Debug.Assert(build.arms.Count == 1 && build.arms[0].egg == c, $"{c.Id}: 합치면 조합 스킬만 남아야 한다");
        }
    }
}
