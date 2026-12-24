using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Build
{
    public class Arm
    {
        public Data.Egg egg;
        public SkillKind kind;
        public float rank, wait, again, power = 1f, cooldown = 1f, size = 1f;
        public int extra, stars;
        public readonly Dictionary<int, int> taken = new Dictionary<int, int>();
        public readonly HashSet<Trick> tricks = new HashSet<Trick>();

        public float Cooldown => egg.Cooldown * cooldown;
        public int Extra => extra * Mathf.Max(1, Mathf.RoundToInt(egg.Count * 0.5f));

        public bool Fits(Data.Augment a) => (string.IsNullOrEmpty(a.Skill) || a.Skill == egg.Skill)
            && (!taken.TryGetValue(a.Id, out int have) || have < a.Max);

        public void Add(Data.Augment a)
        {
            taken[a.Id] = (taken.TryGetValue(a.Id, out int have) ? have : 0) + 1;
            stars++;
            power += a.Power;
            cooldown *= 1f - a.Cooldown;
            size += a.Size;
            if (a.Count > 0f) extra++;
            if (!string.IsNullOrEmpty(a.Trick)) tricks.Add(System.Enum.Parse<Trick>(a.Trick));
        }

        public void Inherit(Arm from)
        {
            foreach (var pair in from.taken)
            {
                var a = Data.Augments.Find(x => x.Id == pair.Key);
                for (int i = 0; i < pair.Value; i++)
                    if (Fits(a)) Add(a);
                    else { power += 0.5f; stars++; }
            }
        }
    }

    public class Card { public Data.Egg egg; public Data.Augment augment; public Arm arm; }

    public const int MaxSlots = 4, MaxLevel = 3;
    public const int ShotgunId = 6;

    public readonly Dictionary<int, int> levels = new Dictionary<int, int>();
    public readonly Dictionary<int, float> fused = new Dictionary<int, float>();
    public readonly List<Arm> arms = new List<Arm>();
    public Data.Egg last;
    public Data.Egg lastCombo;

    public float damage, burn, freeze, splash, poison, knock;
    public int shots, pierce, chain, picks;

    public bool CanFuse(Data.Egg combo) => !fused.ContainsKey(combo.Id) && levels.ContainsKey(combo.FirstIngredientId) && levels.ContainsKey(combo.SecondIngredientId);

    public bool CanTake(Data.Egg item) =>
        levels.TryGetValue(item.Id, out int level) ? level < MaxLevel : levels.Count < MaxSlots;

    public void Pick(Card card)
    {
        if (card.augment == null) { Pick(card.egg); return; }
        card.arm.Add(card.augment);
        picks++;
    }

    public void Pick(Data.Egg egg)
    {
        picks++;
        var parts = egg.FirstIngredientId == 0 ? null : arms.FindAll(a => a.egg.FirstIngredientId == 0 && (a.egg.Id == egg.FirstIngredientId || a.egg.Id == egg.SecondIngredientId));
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
        if (parts != null) foreach (var part in parts) arms.Find(a => a.egg == egg).Inherit(part);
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
        if (arm == null) arms.Add(arm = new Arm { egg = egg, kind = System.Enum.Parse<SkillKind>(egg.Skill), wait = 0.6f });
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

    public List<Card> Offer(int count, bool crate = false)
    {
        var offer = new List<Card>();
        var ready = Data.Combos.Where(CanFuse).ToList();
        if (ready.Count > 0) offer.Add(new Card { egg = ready[Random.Range(0, ready.Count)] });
        var pool = Data.Ingredients.Where(CanTake).ToList();
        int boosts = crate ? count : picks < 2 ? 0 : fused.Count > 0 && Random.value < 0.5f ? 2 : 1;
        while (offer.Count < count)
        {
            var boost = boosts-- > 0 || pool.Count == 0 ? Boost(offer, crate) : null;
            if (boost != null) { offer.Add(boost); continue; }
            if (pool.Count == 0) break;
            int i = Random.Range(0, pool.Count);
            offer.Add(new Card { egg = pool[i] });
            pool.RemoveAt(i);
        }
        return offer;
    }

    private Card Boost(List<Card> offer, bool crate)
    {
        var fits = new List<Card>();
        foreach (var arm in arms)
            foreach (var a in Data.Augments)
                if (arm.Fits(a) && !offer.Exists(c => c.augment == a && c.arm == arm)) fits.Add(new Card { augment = a, arm = arm });
        if (fits.Count == 0) return null;
        float roll = Random.value;
        int grade = crate ? roll < 0.65f ? 2 : 3 : roll < 0.52f ? 1 : roll < 0.86f ? 2 : 3;
        var same = fits.FindAll(c => c.augment.Grade == grade);
        if (same.Count == 0) same = fits;
        return same[Random.Range(0, same.Count)];
    }

    public string Summary() => string.Join(" · ", arms.Select(a => a.egg.Name
        + (levels.TryGetValue(a.egg.Id, out int level) && a.egg.FirstIngredientId == 0 ? $"{level}" : "")
        + (a.stars > 0 ? $"<color=#FFB800>+{a.stars}</color>" : "")));

    public Build() => Recalculate();

    [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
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
            Debug.Assert(build.CanFuse(c) && build.Offer(3)[0].egg != null && build.Offer(3)[0].egg.FirstIngredientId != 0, $"{c.Id}: 조합이 가능해야 한다");
            var boost = Data.Augments.Find(x => x.Power > 0f && string.IsNullOrEmpty(x.Skill));
            build.Pick(new Card { augment = boost, arm = build.arms[0] });
            build.Pick(c);
            Debug.Assert(build.levels.Count == 0 && build.fused.ContainsKey(c.Id), $"{c.Id}: 합치면 재료 칸이 비어야 한다");
            Debug.Assert(build.arms.Count == 1 && build.arms[0].egg == c, $"{c.Id}: 합치면 조합 스킬만 남아야 한다");
            Debug.Assert(Mathf.Approximately(build.arms[0].power, 1f + boost.Power) && build.arms[0].stars == 1, $"{c.Id}: 증강은 조합알이 물려받아야 한다");
            for (int i = 0; i < 200; i++) foreach (var card in build.Offer(3)) if (card.augment != null) build.Pick(card);
            Debug.Assert(build.arms.TrueForAll(arm => arm.taken.All(p => p.Value <= Data.Augments.Find(x => x.Id == p.Key).Max)), $"{c.Id}: 증강은 정해진 횟수까지만");
        }
    }
}
