using System.Collections.Generic;
using UnityEngine;

public class Vfx
{
    private const int Max = 60;
    private const float Forever = 5f;

    internal struct Part { public ParticleSystem ps; public bool tint, forever; public int count; public float small, big; public Color color; }

    public class Body { public string id; public Transform t; public float end; internal float last; internal Part[] parts; internal SpriteRenderer[] pics; }

    private readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, Stack<Body>> spare = new Dictionary<string, Stack<Body>>();
    private readonly Dictionary<string, Body> shared = new Dictionary<string, Body>();
    private readonly List<Body> live = new List<Body>();
    private readonly Dictionary<string, ParticleSystem> airs = new Dictionary<string, ParticleSystem>();
    private ParticleSystem air;

    public Vfx()
    {
        foreach (var prefab in Resources.LoadAll<GameObject>("Fx")) prefabs[prefab.name] = prefab;
        foreach (string id in new[] { "hit", "crit", "ember", "chill", "venom", "muzzle", "death", "dust", "ring", "pierce" }) shared[id] = Make(id);
        Warm("cast", 3);
        Warm("mark", 5);
        Warm("sparkle", 1);
        Warm("finale", 1);
        Warm("bolt_hit", 2);
    }

    public GameObject Prefab(string id) => prefabs[id];

    public void Warm(string id, int count)
    {
        if (!prefabs.ContainsKey(id)) return;
        var stack = Stack(id);
        while (stack.Count < count) Keep(Make(id));
    }

    public void Air(string id)
    {
        if (!airs.TryGetValue(id, out var next)) airs[id] = next = Object.Instantiate(prefabs["air_" + id]).GetComponentInChildren<ParticleSystem>();
        if (next == air) return;
        if (air != null) air.gameObject.SetActive(false);
        air = next;
        air.gameObject.SetActive(true);
        air.Play();
    }

    private Stack<Body> Stack(string id)
    {
        if (!spare.TryGetValue(id, out var stack)) spare[id] = stack = new Stack<Body>();
        return stack;
    }

    private Body Make(string id)
    {
        var go = Object.Instantiate(prefabs[id]);
        var systems = go.GetComponentsInChildren<ParticleSystem>(true);
        var body = new Body { id = id, t = go.transform, pics = go.GetComponentsInChildren<SpriteRenderer>(true), parts = new Part[systems.Length] };
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            var emission = systems[i].emission;
            var size = main.startSize;
            float life = main.startLifetime.constantMax;
            body.parts[i] = new Part
            {
                ps = systems[i],
                tint = systems[i].name.StartsWith("tint_"),
                forever = life >= Forever,
                count = emission.burstCount > 0 ? (int)emission.GetBurst(0).count.constant : 0,
                small = size.mode == ParticleSystemCurveMode.Constant ? size.constant : size.constantMin,
                big = size.constantMax,
                color = main.startColor.color,
            };
            body.last = Mathf.Max(body.last, main.startDelay.constant + life + (emission.rateOverTime.constant > 0f ? main.duration : 0f));
        }
        return body;
    }

    public void Burst(string id, Vector3 at, Color color, float scale = 1f)
    {
        foreach (var part in shared[id].parts)
        {
            var emit = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            if (scale != 1f) emit.startSize = Random.Range(part.small, part.big) * scale;
            if (part.tint) { color.a = part.color.a; emit.startColor = color; }
            part.ps.Emit(emit, part.count);
        }
    }

    public Body Spawn(string id, Vector3 at, float scale = 1f, Color? color = null, bool held = false)
    {
        if (!held && live.Count >= Max) return null;
        var stack = Stack(id);
        var body = stack.Count > 0 ? stack.Pop() : Make(id);
        body.t.SetPositionAndRotation(at, Quaternion.identity);
        body.t.localScale = Vector3.one * scale;
        body.t.gameObject.SetActive(true);
        foreach (var pic in body.pics) pic.enabled = true;
        foreach (var part in body.parts)
        {
            if (part.tint && color.HasValue)
            {
                var main = part.ps.main;
                var tint = color.Value;
                tint.a = part.color.a;
                main.startColor = tint;
            }
            part.ps.Clear(false);
            part.ps.Play(false);
        }
        body.end = held ? float.MaxValue : body.last;
        live.Add(body);
        return body;
    }

    public void Free(Body body)
    {
        foreach (var pic in body.pics) pic.enabled = false;
        foreach (var part in body.parts)
            part.ps.Stop(false, part.forever ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
        body.end = 1.4f;
    }

    public void Tick(float dt)
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            live[i].end -= dt;
            if (live[i].end > 0f) continue;
            Keep(live[i]);
            live.RemoveAt(i);
        }
    }

    private void Keep(Body body)
    {
        body.t.gameObject.SetActive(false);
        Stack(body.id).Push(body);
    }

    public void Clear()
    {
        foreach (var body in live) Keep(body);
        live.Clear();
        foreach (var body in shared.Values)
            foreach (var part in body.parts) part.ps.Clear(false);
    }
}
