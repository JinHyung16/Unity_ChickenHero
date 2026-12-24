using System.Collections.Generic;
using UnityEngine;

public partial class ChickenGame
{
    private class Cast { public SkillKind kind; public Data.Egg egg; public Build.Arm arm; public bool child; public int turns; public Vfx.Body body; public Look look; public Vector3 at, from, to, velocity; public Quaternion turn; public float age, life, tick, power, radius, size; public readonly HashSet<Body> hit = new HashSet<Body>(); }

    private class Look { public SkillKind kind; public string body, hit; }

    private const int MaxCasts = 96;

    private readonly List<Cast> casts = new List<Cast>();
    private readonly Stack<Cast> spareCasts = new Stack<Cast>();
    private static readonly Dictionary<Data.Egg, Look> looks = new Dictionary<Data.Egg, Look>();

    private void StepSkills()
    {
        foreach (var arm in build.arms)
        {
            arm.wait -= Time.deltaTime * haste;
            if (arm.again > 0f && (arm.again -= Time.deltaTime) <= 0f && Aim()) Unleash(arm);
            if (arm.wait > 0f || !Aim()) continue;
            arm.wait = arm.Cooldown;
            if (arm.tricks.Contains(Trick.Echo)) arm.again = 0.4f;
            Unleash(arm);
        }
        for (int i = casts.Count - 1; i >= 0; i--)
        {
            var c = casts[i];
            c.age += Time.deltaTime;
            if (c.age < 0f) continue;
            if (c.body == null) Appear(c);
            bool done = Advance(c);
            c.body.t.SetPositionAndRotation(c.at, c.turn);
            if (!done) continue;
            Put(c);
            casts.RemoveAt(i);
        }
        Bury();
    }

    private bool Aim()
    {
        alive.Clear();
        foreach (var f in foes)
            if (f.hp > 0f && f.t.position.y < halfH - 1.6f) alive.Add(f);
        return alive.Count > 0;
    }

    private Vector3 Prey(int index)
    {
        if (index >= alive.Count) return alive[Random.Range(0, alive.Count)].t.position + (Vector3)(Random.insideUnitCircle * 0.8f);
        int i = Random.Range(index, alive.Count);
        (alive[index], alive[i]) = (alive[i], alive[index]);
        return alive[index].t.position;
    }

    private void Unleash(Build.Arm arm)
    {
        var egg = arm.egg;
        var kind = arm.kind;
        float power = damage * egg.Power * arm.rank * arm.power;
        int count = egg.Count + Mathf.FloorToInt((arm.rank - 1f) * 2f + 0.01f) * (kind == SkillKind.Fan ? 2 : 1) + arm.Extra;
        var mouth = player.position + Vector3.up * 0.9f;
        chick.Shoot();
        fx.vfx.Spawn("cast", player.position, 1f, Hex(egg.ColorHex));
        if (kind == SkillKind.Bolt) { Thunder(arm, power, count); return; }
        for (int n = 0; n < count; n++)
        {
            var prey = Prey(n);
            float side = n - (count - 1) * 0.5f;
            if (kind == SkillKind.Fan)
            {
                float angle = count == 1 ? 0f : side / (count - 1) * 110f;
                Throw(kind, arm, power, mouth, Quaternion.Euler(0f, 0f, -angle) * Vector3.up * 9f, 1.6f);
            }
            else if (kind == SkillKind.Lance) Throw(kind, arm, power, mouth + Vector3.right * (side * 1.1f), Vector3.up * 15f, 1.2f, n * 0.08f);
            else if (kind == SkillKind.Homing) Throw(kind, arm, power, mouth, Quaternion.Euler(0f, 0f, side * -40f) * Vector3.up * 7f, 2.5f);
            else if (kind == SkillKind.Tornado) Throw(kind, arm, power, mouth + Vector3.right * (side * 2f), Vector3.up * 2.6f, 4f, n * 0.3f);
            else if (kind == SkillKind.Zone) Throw(kind, arm, power, prey, Vector3.zero, 3f, n * 0.15f);
            else if (kind == SkillKind.Bomb) Lob(kind, arm, power, mouth, prey, 0.5f, n * 0.07f);
            else Lob(kind, arm, power, new Vector3(prey.x + 1.6f, halfH + 1.5f), prey, 0.4f, n * 0.12f);
        }
    }

    private Cast Throw(SkillKind kind, Build.Arm arm, float power, Vector3 at, Vector3 velocity, float life, float delay = 0f)
    {
        var c = spareCasts.Count > 0 ? spareCasts.Pop() : new Cast();
        c.kind = kind;
        c.arm = arm;
        c.egg = arm.egg;
        c.look = LookOf(arm.egg);
        c.child = false;
        c.turns = 0;
        c.power = power;
        c.radius = c.size = arm.egg.Size * arm.size;
        c.from = c.at = at;
        c.velocity = velocity;
        c.turn = Quaternion.FromToRotation(Vector3.up, velocity);
        c.age = -delay;
        c.life = life;
        c.tick = 0f;
        c.hit.Clear();
        casts.Add(c);
        return c;
    }

    private void Lob(SkillKind kind, Build.Arm arm, float power, Vector3 from, Vector3 to, float life, float delay, bool child = false)
    {
        var c = Throw(kind, arm, power, from, Vector3.zero, life, delay);
        c.to = to;
        c.turn = Quaternion.FromToRotation(Vector3.up, to - from);
        c.size = child ? 0.6f : 1f;
        c.child = child;
        if (child) c.radius *= 0.6f;
        fx.vfx.Spawn("mark", to, c.radius, Hex(arm.egg.ColorHex));
    }

    private static Look LookOf(Data.Egg egg)
    {
        if (looks.TryGetValue(egg, out var look)) return look;
        string id = (egg.FirstIngredientId == 0 ? egg.SkillArt : egg.IconPath).Replace("Art/", "").Replace("fx_", "");
        return looks[egg] = new Look { kind = System.Enum.Parse<SkillKind>(egg.Skill), body = id, hit = id + "_hit" };
    }

    private void Warm(Data.Egg egg)
    {
        var look = LookOf(egg);
        fx.vfx.Warm(look.body, egg.Count);
        fx.vfx.Warm(look.hit, Mathf.Min(egg.Count, 4));
    }

    private void Warm(Build.Arm arm)
    {
        while (spareCasts.Count + casts.Count < MaxCasts) spareCasts.Push(new Cast());
        var tricks = arm.tricks;
        int split = tricks.Contains(Trick.Shards) ? 7 : tricks.Contains(Trick.Cluster) ? 4 : tricks.Contains(Trick.Split) ? 3 : 1;
        int count = (arm.egg.Count + arm.Extra) * split * (tricks.Contains(Trick.Echo) ? 2 : 1);
        fx.vfx.Warm(LookOf(arm.egg).body, Mathf.Min(MaxCasts, count));
        fx.vfx.Warm(LookOf(arm.egg).hit, Mathf.Min(16, count));
        if (arm.kind == SkillKind.Bomb || arm.kind == SkillKind.Meteor) fx.vfx.Warm("mark", Mathf.Min(24, count));
        if (tricks.Contains(Trick.Burst) || tricks.Contains(Trick.Finale)) fx.vfx.Warm(BoomOf(arm.egg), 16);
    }

    private static string BoomOf(Data.Egg egg) => egg.Freeze > 0f ? "glacieregg_hit" : "bomb_hit";

    private void Appear(Cast c) => c.body = fx.vfx.Spawn(c.look.body, c.at, c.size, null, true);

    private bool Advance(Cast c)
    {
        float k = c.age / c.life;
        switch (c.kind)
        {
            case SkillKind.Bomb:
                c.at = Vector3.Lerp(c.from, c.to, k) + Vector3.up * (Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 1.6f);
                c.turn = Quaternion.Euler(0f, 0f, -420f * c.age);
                if (k >= 1f) Blast(c);
                break;
            case SkillKind.Meteor:
                c.at = Vector3.Lerp(c.from, c.to, k);
                if (k >= 1f) Blast(c);
                break;
            case SkillKind.Zone:
                Tick(c, 0.4f);
                if (k >= 1f && c.arm.tricks.Contains(Trick.Finale)) Boom(c.at, c.radius * 1.25f, c.power * 5f, c.arm);
                break;
            case SkillKind.Tornado:
                var p = c.at + c.velocity * Time.deltaTime;
                p.x = Mathf.Clamp(c.from.x + Mathf.Sin(c.age * 2.4f) * halfW * 0.7f, -halfW, halfW);
                c.at = p;
                c.turn = Quaternion.Euler(0f, 0f, Mathf.Sin(c.age * 6f) * 7f);
                if (c.arm.tricks.Contains(Trick.Pull)) Gather(c);
                Tick(c, 0.3f);
                break;
            case SkillKind.Homing:
                var prey = Nearest(c.at, c.hit);
                if (prey != null) c.velocity = Vector3.RotateTowards(c.velocity, (prey.t.position - c.at).normalized * 10f, 9f * Time.deltaTime, 30f * Time.deltaTime);
                Glide(c);
                if (c.turns > 0) return true;
                break;
            default:
                Glide(c);
                break;
        }
        if (c.at.y > halfH - 0.3f && c.velocity.y > 0f)
        {
            if (c.kind != SkillKind.Lance || c.turns > 0 || !c.arm.tricks.Contains(Trick.Return)) return true;
            c.turns++;
            c.velocity = -c.velocity;
            c.age = 0f;
            c.hit.Clear();
            return false;
        }
        return k >= 1f;
    }

    private void Glide(Cast c)
    {
        c.at += c.velocity * Time.deltaTime;
        if (c.kind == SkillKind.Fan && !c.child && c.turns < 2 && Mathf.Abs(c.at.x) > halfW && c.at.x * c.velocity.x > 0f && c.arm.tricks.Contains(Trick.Bounce))
        {
            c.turns++;
            c.velocity.x = -c.velocity.x;
            c.hit.Clear();
        }
        c.turn = Quaternion.FromToRotation(Vector3.up, c.velocity);
        foreach (var f in foes)
        {
            if (f.hp <= 0f || c.hit.Contains(f)) continue;
            float reach = f.reach + c.radius * 0.6f;
            if ((f.t.position - c.at).sqrMagnitude > reach * reach) continue;
            c.hit.Add(f);
            Smite(f, c.power, c.arm, c.kind == SkillKind.Lance);
            fx.vfx.Burst("pierce", f.t.position, Hex(c.egg.ColorHex), c.kind == SkillKind.Lance ? 1f : 0.7f);
            fx.Element(f.t.position, c.egg.Burn > 0f, c.egg.Freeze > 0f, c.egg.Poison > 0f);
            if (c.kind != SkillKind.Homing) continue;
            c.turns++;
            if (c.child || casts.Count >= MaxCasts || !c.arm.tricks.Contains(Trick.Split)) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var half = Throw(c.kind, c.arm, c.power, c.at, Quaternion.Euler(0f, 0f, side * 60f) * c.velocity, 2f);
                half.child = true;
                half.size *= 0.7f;
                half.hit.Add(f);
            }
            return;
        }
    }

    private void Smite(Body f, float power, Build.Arm arm, bool crit = false, bool quiet = false)
    {
        Hurt(f, power, crit, quiet);
        if (f.hp <= 0f && !f.immune && arm.tricks.Contains(Trick.Burst)) Boom(f.t.position, 1.1f, damage * arm.egg.Power * arm.rank * 0.5f, arm);
    }

    private void Boom(Vector3 at, float radius, float power, Build.Arm arm)
    {
        fx.vfx.Spawn(BoomOf(arm.egg), at, radius);
        if (popCooldown <= 0f) { audioSource.PlayOneShot(boomClip); popCooldown = 0.08f; }
        Area(at, radius, power, arm);
    }

    private void Gather(Cast c)
    {
        foreach (var f in foes)
        {
            var gap = c.at - f.t.position;
            if (f.boss || f.hp <= 0f || gap.sqrMagnitude > c.radius * c.radius * 5f) continue;
            f.t.position += Vector3.right * Mathf.Clamp(gap.x, -2.5f * Time.deltaTime, 2.5f * Time.deltaTime);
        }
    }

    private Body Nearest(Vector3 at, HashSet<Body> skip)
    {
        Body best = null;
        float near = float.MaxValue;
        foreach (var f in foes)
        {
            float distance = (f.t.position - at).sqrMagnitude;
            if (f.hp <= 0f || distance >= near || skip.Contains(f)) continue;
            best = f;
            near = distance;
        }
        return best;
    }

    private void Tick(Cast c, float every)
    {
        c.tick -= Time.deltaTime;
        if (c.tick > 0f) return;
        c.tick = every;
        Area(c.at, c.radius, c.power, c.arm, true);
    }

    private void Blast(Cast c)
    {
        fx.vfx.Spawn(c.look.hit, c.to, c.radius);
        fx.Shake(0.05f + c.radius * 0.05f, 0.16f);
        if (popCooldown <= 0f) { audioSource.PlayOneShot(boomClip); popCooldown = 0.08f; }
        Area(c.to, c.radius, c.power, c.arm);
        if (c.child || casts.Count >= MaxCasts) return;
        if (c.kind == SkillKind.Bomb && c.arm.tricks.Contains(Trick.Cluster))
            for (int i = 0; i < 3; i++)
            {
                var to = c.to + Quaternion.Euler(0f, 0f, i * 120f + 30f) * Vector3.up * (c.radius * 1.1f);
                to.x = Mathf.Clamp(to.x, -halfW + 0.4f, halfW - 0.4f);
                Lob(c.kind, c.arm, c.power * 0.4f, c.to, to, 0.35f, i * 0.05f, true);
            }
        if (c.kind == SkillKind.Meteor && c.arm.tricks.Contains(Trick.Shards))
            for (int i = 0; i < 6; i++)
            {
                var shard = Throw(SkillKind.Fan, c.arm, c.power * 0.35f, c.to, Quaternion.Euler(0f, 0f, i * 60f) * Vector3.up * 7f, 0.7f);
                shard.child = true;
                shard.size = 0.45f;
                shard.radius = 0.35f;
            }
    }

    private void Area(Vector3 at, float radius, float power, Build.Arm arm, bool quiet = false)
    {
        foreach (var f in foes)
        {
            float reach = radius + f.reach * 0.5f;
            if (f.hp > 0f && (f.t.position - at).sqrMagnitude <= reach * reach) Smite(f, power, arm, false, quiet);
        }
    }

    private void Thunder(Build.Arm arm, float power, int count)
    {
        var egg = arm.egg;
        for (int n = 0; n < count; n++)
        {
            bool fresh = n < alive.Count;
            if (fresh) Prey(n);
            var f = alive[n % alive.Count];
            if (f.hp <= 0f) continue;
            if (n < 4) fx.vfx.Spawn(LookOf(egg).hit, f.t.position, arm.size);
            if (n > 0 && fresh) fx.Bolt(alive[n - 1].t.position, f.t.position, Hex(egg.ColorHex));
            fx.Element(f.t.position, egg.Burn > 0f, egg.Freeze > 0f, egg.Poison > 0f);
            var at = f.t.position;
            Smite(f, fresh ? power : power * 0.6f, arm, true);
            if (arm.tricks.Contains(Trick.Storm)) Area(at, 1.4f * arm.size, power * 0.45f, arm);
        }
        fx.Flash(new Color(1f, 1f, 0.9f, 0.2f));
        fx.Shake(0.08f, 0.14f);
        if (popCooldown <= 0f) { audioSource.PlayOneShot(boomClip); popCooldown = 0.08f; }
    }

    private void Put(Cast c)
    {
        if (c.body != null) fx.vfx.Free(c.body);
        c.body = null;
        spareCasts.Push(c);
    }

    private void ClearSkills()
    {
        foreach (var c in casts) Put(c);
        casts.Clear();
    }
}
