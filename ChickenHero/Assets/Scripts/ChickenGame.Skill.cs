using System.Collections.Generic;
using UnityEngine;

public partial class ChickenGame
{
    private class Cast { public SkillKind kind; public Data.Egg egg; public SpriteRenderer sr; public Vector3 from, to, velocity; public float age, life, tick, power, radius, trail; public readonly HashSet<Body> hit = new HashSet<Body>(); }

    private readonly List<Cast> casts = new List<Cast>();
    private readonly Stack<Cast> spareCasts = new Stack<Cast>();

    private void StepSkills()
    {
        foreach (var arm in build.arms)
        {
            arm.wait -= Time.deltaTime * haste;
            if (arm.wait > 0f || !Aim()) continue;
            arm.wait = arm.egg.Cooldown;
            Unleash(arm.egg, arm.rank);
        }
        for (int i = casts.Count - 1; i >= 0; i--)
        {
            var c = casts[i];
            c.age += Time.deltaTime;
            if (c.age < 0f) continue;
            if (!c.sr.enabled) c.sr.enabled = true;
            if (!Advance(c)) continue;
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

    private void Unleash(Data.Egg egg, float rank)
    {
        var kind = System.Enum.Parse<SkillKind>(egg.Skill);
        float power = damage * egg.Power * rank;
        int count = egg.Count + Mathf.FloorToInt((rank - 1f) * 2f + 0.01f) * (kind == SkillKind.Fan ? 2 : 1);
        var mouth = player.position + Vector3.up * 0.9f;
        chick.Shoot();
        if (kind == SkillKind.Bolt) { Thunder(egg, power, count); return; }
        for (int n = 0; n < count; n++)
        {
            var prey = Prey(n);
            float side = n - (count - 1) * 0.5f;
            if (kind == SkillKind.Fan)
            {
                float angle = count == 1 ? 0f : side / (count - 1) * 110f;
                Throw(kind, egg, power, mouth, Quaternion.Euler(0f, 0f, -angle) * Vector3.up * 9f, 1.6f);
            }
            else if (kind == SkillKind.Lance) Throw(kind, egg, power, mouth + Vector3.right * (side * 1.1f), Vector3.up * 15f, 1.2f, n * 0.08f);
            else if (kind == SkillKind.Homing) Throw(kind, egg, power, mouth, Quaternion.Euler(0f, 0f, side * -40f) * Vector3.up * 7f, 2.5f);
            else if (kind == SkillKind.Tornado) Throw(kind, egg, power, mouth + Vector3.right * (side * 2f), Vector3.up * 2.6f, 4f, n * 0.3f);
            else if (kind == SkillKind.Zone) Throw(kind, egg, power, prey, Vector3.zero, 3f, n * 0.15f);
            else if (kind == SkillKind.Bomb) Lob(kind, egg, power, mouth, prey, 0.5f, n * 0.07f);
            else Lob(kind, egg, power, new Vector3(prey.x + 1.6f, halfH + 1.5f), prey, 0.4f, n * 0.12f);
        }
    }

    private Cast Throw(SkillKind kind, Data.Egg egg, float power, Vector3 at, Vector3 velocity, float life, float delay = 0f)
    {
        var c = spareCasts.Count > 0 ? spareCasts.Pop() : new Cast { sr = Make(this.egg, 1f, Vector3.zero, 2) };
        var sprite = Art.Get(egg.SkillArt);
        c.kind = kind;
        c.egg = egg;
        c.power = power;
        c.radius = egg.Size;
        c.from = at;
        c.velocity = velocity;
        c.age = -delay;
        c.life = life;
        c.tick = c.trail = 0f;
        c.hit.Clear();
        c.sr.gameObject.SetActive(true);
        c.sr.enabled = false;
        c.sr.sprite = sprite;
        c.sr.color = Color.white;
        c.sr.sortingOrder = kind == SkillKind.Zone ? -3 : 4;
        c.sr.transform.SetPositionAndRotation(at, kind == SkillKind.Zone ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, velocity));
        c.sr.transform.localScale = Vector3.one * (c.radius * 2f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        casts.Add(c);
        return c;
    }

    private void Lob(SkillKind kind, Data.Egg egg, float power, Vector3 from, Vector3 to, float life, float delay)
    {
        var c = Throw(kind, egg, power, from, Vector3.zero, life, delay);
        c.to = to;
        float size = kind == SkillKind.Bomb ? 0.75f : Mathf.Max(0.9f, c.radius);
        c.sr.transform.localScale = Vector3.one * (size / c.sr.sprite.bounds.size.y);
    }

    private bool Advance(Cast c)
    {
        var t = c.sr.transform;
        float k = c.age / c.life;
        switch (c.kind)
        {
            case SkillKind.Bomb:
                t.position = Vector3.Lerp(c.from, c.to, k) + Vector3.up * (Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 1.6f);
                t.Rotate(0f, 0f, -420f * Time.deltaTime);
                if (k >= 1f) Blast(c);
                break;
            case SkillKind.Meteor:
                t.position = Vector3.Lerp(c.from, c.to, k);
                Smoke(c);
                if (k >= 1f) Blast(c);
                break;
            case SkillKind.Zone:
                c.sr.color = new Color(1f, 1f, 1f, 0.5f * Mathf.Clamp01(Mathf.Min(k * 8f, (1f - k) * 5f)));
                Tick(c, 0.4f);
                break;
            case SkillKind.Tornado:
                var p = t.position + c.velocity * Time.deltaTime;
                p.x = Mathf.Clamp(c.from.x + Mathf.Sin(c.age * 2.4f) * halfW * 0.7f, -halfW, halfW);
                t.position = p;
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(c.age * 14f) * 9f);
                Tick(c, 0.3f);
                break;
            case SkillKind.Homing:
                var prey = Nearest(t.position, c.hit);
                if (prey != null) c.velocity = Vector3.RotateTowards(c.velocity, (prey.t.position - t.position).normalized * 10f, 9f * Time.deltaTime, 30f * Time.deltaTime);
                Glide(c);
                if (c.hit.Count > 0) return true;
                break;
            default:
                Glide(c);
                break;
        }
        return k >= 1f || t.position.y > halfH - 0.3f && c.velocity.y > 0f;
    }

    private void Glide(Cast c)
    {
        var t = c.sr.transform;
        t.position += c.velocity * Time.deltaTime;
        t.rotation = Quaternion.FromToRotation(Vector3.up, c.velocity);
        Smoke(c);
        foreach (var f in foes)
        {
            if (f.hp <= 0f || c.hit.Contains(f)) continue;
            float reach = f.reach + c.radius * 0.6f;
            if ((f.t.position - t.position).sqrMagnitude > reach * reach) continue;
            c.hit.Add(f);
            Hurt(f, c.power, c.kind == SkillKind.Lance);
            fx.EggBreak(f.t.position, Hex(c.egg.ColorHex), false);
            if (c.kind == SkillKind.Homing) return;
        }
    }

    private void Smoke(Cast c)
    {
        c.trail -= Time.deltaTime;
        if (c.trail > 0f) return;
        c.trail = 0.04f;
        fx.Trail(c.sr.transform.position, Hex(c.egg.ColorHex), 0.24f + c.radius * 0.25f);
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
        Area(c.sr.transform.position, c.radius, c.power, true);
    }

    private void Blast(Cast c)
    {
        fx.Explode(c.to, c.radius, Hex(c.egg.ColorHex));
        fx.Element(c.to, c.egg.Burn > 0f, c.egg.Freeze > 0f, c.egg.Poison > 0f);
        fx.Shake(0.04f + c.radius * 0.03f, 0.12f);
        if (popCooldown <= 0f) { audioSource.PlayOneShot(boomClip); popCooldown = 0.08f; }
        Area(c.to, c.radius, c.power);
    }

    private void Area(Vector3 at, float radius, float power, bool quiet = false)
    {
        foreach (var f in foes)
        {
            float reach = radius + f.reach * 0.5f;
            if (f.hp > 0f && (f.t.position - at).sqrMagnitude <= reach * reach) Hurt(f, power, false, quiet);
        }
    }

    private void Thunder(Data.Egg egg, float power, int count)
    {
        for (int n = 0; n < count && n < alive.Count; n++)
        {
            Prey(n);
            var f = alive[n];
            if (n < 3) fx.Sky(f.t.position);
            if (n > 0) fx.Bolt(alive[n - 1].t.position, f.t.position);
            fx.Element(f.t.position, egg.Burn > 0f, egg.Freeze > 0f, egg.Poison > 0f);
            Hurt(f, power, true);
        }
        fx.Flash(new Color(1f, 1f, 0.8f, 0.12f));
        fx.Shake(0.06f, 0.12f);
        if (popCooldown <= 0f) { audioSource.PlayOneShot(boomClip); popCooldown = 0.08f; }
    }

    private void Put(Cast c)
    {
        c.sr.gameObject.SetActive(false);
        spareCasts.Push(c);
    }

    private void ClearSkills()
    {
        foreach (var c in casts) Put(c);
        casts.Clear();
    }
}
