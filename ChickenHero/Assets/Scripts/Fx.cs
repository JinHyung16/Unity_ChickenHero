using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Fx
{
    private const int Max = 260, MaxNotes = 18;

    private class Bit { public Transform t; public SpriteRenderer sr; public Vector3 velocity, from, to; public float gravity, spin, life, age, unit; public Color color; public Transform chase; }
    private class Note { public TextMeshPro text; public Vector3 at; public float age, size; }

    public readonly Vfx vfx = new Vfx();
    private readonly Sprite dot = Art("dot"), heart = Art("heart"), fill = Art("fill"), feather = Art("feather"), piece = Art("shell"), yolk = Art("yolk"), coin = Art("coin");
    private readonly SpriteRenderer[] arcs = Resources.Load<GameObject>("Fx/arc").GetComponentsInChildren<SpriteRenderer>(true);
    private readonly Material plain;

    private readonly List<Bit> bits = new List<Bit>();
    private readonly Stack<Bit> spare = new Stack<Bit>();
    private readonly List<Note> notes = new List<Note>();
    private readonly Stack<Note> spareNotes = new Stack<Note>();
    private readonly TMP_Text style;
    private readonly Transform view;
    private readonly Vector3 home;
    private readonly SpriteRenderer veil;
    private float shake, shakeTime, veilAlpha;

    private static Sprite Art(string id) => global::Art.Get("fx_" + id);

    public Fx(Camera cam, TMP_Text style)
    {
        this.style = style;
        view = cam.transform;
        home = view.position;
        var go = new GameObject("veil");
        veil = go.AddComponent<SpriteRenderer>();
        veil.sprite = fill;
        plain = veil.sharedMaterial;
        for (int i = 0; i < 150; i++) Retire(NewBit());
        for (int i = 0; i < MaxNotes; i++) Retire(new Note { text = MakeNote() });
        veil.sortingOrder = 20;
        veil.enabled = false;
        go.transform.localScale = new Vector3(cam.orthographicSize * cam.aspect * 2.4f, cam.orthographicSize * 2.4f, 1f) / fill.bounds.size.x;
    }

    private Bit Add(Sprite sprite, Vector3 at, Color color, Vector3 from, Vector3 to, float life, int order = 4, float delay = 0f)
    {
        if (bits.Count >= Max) return null;
        var bit = spare.Count > 0 ? spare.Pop() : NewBit();
        var sr = bit.sr;
        sr.gameObject.SetActive(delay <= 0f);
        sr.sprite = sprite;
        sr.sharedMaterial = plain;
        sr.color = color;
        sr.sortingOrder = order;
        float unit = 1f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        sr.transform.SetPositionAndRotation(at, Quaternion.identity);
        sr.transform.localScale = from * unit;
        bit.from = from;
        bit.to = to;
        bit.life = life;
        bit.color = color;
        bit.age = -delay;
        bit.unit = unit;
        bit.velocity = Vector3.zero;
        bit.gravity = bit.spin = 0f;
        bit.chase = null;
        bits.Add(bit);
        return bit;
    }

    private void Spray(Sprite sprite, Vector3 at, Color color, int count, float speed, float size, float gravity, float life)
    {
        for (int i = 0; i < count; i++)
        {
            var bit = Add(sprite, at, color, Vector3.one * (size * Random.Range(0.6f, 1.3f)), Vector3.one * (size * 0.3f), life * Random.Range(0.7f, 1.2f));
            if (bit == null) return;
            bit.velocity = (Vector3)(Random.insideUnitCircle.normalized * (speed * Random.Range(0.4f, 1f)));
            bit.gravity = gravity;
            bit.spin = Random.Range(-720f, 720f);
        }
    }

    private static Bit NewBit()
    {
        var sr = new GameObject("fx").AddComponent<SpriteRenderer>();
        return new Bit { t = sr.transform, sr = sr };
    }

    private void Turn(Bit bit)
    {
        if (bit != null) bit.t.Rotate(0f, 0f, Random.Range(0f, 360f));
    }

    public void EggBreak(Vector3 at, Color shell, bool critical)
    {
        if (critical) vfx.Burst("crit", at, Color.white);
        else vfx.Burst("hit", at, shell);
        Turn(Add(yolk, at, Color.white, Vector3.one * 0.25f, Vector3.one * 0.7f, 0.3f, 3));
        Spray(piece, at, shell, 3, 4.5f, 0.3f, 13f, 0.45f);
    }

    public void Element(Vector3 at, bool burn, bool freeze, bool poison)
    {
        if (burn) vfx.Burst("ember", at, Color.white);
        if (freeze) vfx.Burst("chill", at, Color.white);
        if (poison) vfx.Burst("venom", at, Color.white);
    }

    public void Dust(Vector3 at, float size) => vfx.Burst("dust", at, Color.white, size);

    public void Muzzle(Vector3 at, Color color)
    {
        vfx.Burst("muzzle", at, color);
        if (Random.value > 0.3f) return;
        var bit = Add(feather, at + Vector3.down * 0.5f, Color.white, Vector3.one * 0.35f, Vector3.one * 0.25f, 0.9f, 3);
        if (bit == null) return;
        bit.velocity = new Vector3(Random.Range(-1.8f, 1.8f), 1.5f);
        bit.gravity = 2.5f;
        bit.spin = Random.Range(-200f, 200f);
    }

    public void Sparkle(Vector3 at, float radius) => vfx.Spawn("sparkle", at, radius);

    public void Feathers(Vector3 at, int count) => Spray(feather, at, Color.white, count, 4f, 0.45f, 5f, 0.8f);

    public void Confetti(float halfWidth, float top)
    {
        for (int i = 0; i < 60; i++)
        {
            var bit = Add(fill, new Vector3(Random.Range(-halfWidth, halfWidth), top), Color.HSVToRGB(Random.value, 0.75f, 1f), new Vector3(0.12f, 0.2f, 1f), new Vector3(0.12f, 0.16f, 1f), 1.8f, 7, Random.Range(0f, 0.5f));
            if (bit == null) return;
            bit.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-5f, -2f));
            bit.gravity = 2f;
            bit.spin = Random.Range(-500f, 500f);
        }
    }

    public void Number(Vector3 at, float amount, bool critical)
    {
        if (notes.Count >= MaxNotes) return;
        var note = spareNotes.Count > 0 ? spareNotes.Pop() : new Note { text = MakeNote() };
        var text = note.text;
        text.renderer.enabled = true;
        text.SetText("{0}", Mathf.Max(1, Mathf.RoundToInt(amount)));
        text.color = critical ? new Color(1f, 0.85f, 0.15f) : Color.white;
        note.at = at + new Vector3(Random.Range(-0.3f, 0.3f), 0.35f);
        note.age = 0f;
        note.size = critical ? 1.5f : 1f;
        notes.Add(note);
    }

    private TextMeshPro MakeNote()
    {
        var text = new GameObject("number").AddComponent<TextMeshPro>();
        text.font = style.font;
        text.fontSharedMaterial = style.fontSharedMaterial;
        text.fontSize = 3.5f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingOrder = 8;
        return text;
    }

    public void Death(Vector3 at, float size, Color fur) => vfx.Burst("death", at, fur, size);

    public void Finale(Vector3 at) => vfx.Spawn("finale", at);

    public void Coins(Vector3 at, int count, Transform to = null)
    {
        for (int i = 0; i < count; i++)
        {
            var bit = Add(coin, at, Color.white, Vector3.one * 0.32f, Vector3.one * 0.3f, to == null ? 0.7f : 0.85f, 6);
            if (bit == null) return;
            bit.velocity = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(2.5f, 6.5f));
            bit.gravity = 14f;
            bit.chase = to;
        }
    }

    public void Ring(Vector3 at, float radius, Color color) => vfx.Burst("ring", at, color, radius);

    public void Sky(Vector3 target) => vfx.Spawn("bolt_hit", target);

    public void Bolt(Vector3 a, Vector3 b, Color color)
    {
        var arc = arcs[Random.Range(0, arcs.Length)];
        var size = new Vector3((b - a).magnitude, 1.3f, 1f);
        var bit = Add(arc.sprite, (a + b) * 0.5f, color, size, size, 0.2f, 7);
        if (bit == null) return;
        bit.sr.sharedMaterial = arc.sharedMaterial;
        bit.t.right = b - a;
    }

    public void Heart(Vector3 at)
    {
        var bit = Add(heart, at + Vector3.up * 0.9f, new Color(0.95f, 0.2f, 0.3f), Vector3.one * 0.25f, Vector3.one * 0.5f, 1f, 6);
        if (bit != null) bit.velocity = Vector3.up * 0.5f;
    }

    public void Shake(float amount, float time)
    {
        shake = amount;
        shakeTime = time;
    }

    public void Flash(Color color)
    {
        veilAlpha = color.a;
        veil.enabled = true;
        veil.color = color;
    }

    public void Tick(float dt)
    {
        vfx.Tick(Time.deltaTime);
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.age += dt;
            if (b.age < 0f) continue;
            if (!b.t.gameObject.activeSelf) b.t.gameObject.SetActive(true);
            float k = b.age / b.life;
            if (k >= 1f)
            {
                Retire(b);
                bits.RemoveAt(i);
                continue;
            }
            b.velocity.y -= b.gravity * dt;
            b.t.position += b.velocity * dt;
            if (b.chase != null && k > 0.45f) b.t.position = Vector3.Lerp(b.t.position, b.chase.position, (k - 0.45f) * 14f * dt);
            if (b.spin != 0f) b.t.Rotate(0f, 0f, b.spin * dt);
            b.t.localScale = Vector3.Lerp(b.from, b.to, 1f - (1f - k) * (1f - k)) * b.unit;
            var color = b.color;
            color.a *= k < 0.6f ? 1f : (1f - k) / 0.4f;
            b.sr.color = color;
        }

        for (int i = notes.Count - 1; i >= 0; i--)
        {
            var n = notes[i];
            n.age += dt / 0.6f;
            if (n.age >= 1f) { Retire(n); notes.RemoveAt(i); continue; }
            float pop = n.age < 0.2f ? Mathf.Lerp(0.4f, 1.3f, n.age / 0.2f) : Mathf.Lerp(1.3f, 1f, (n.age - 0.2f) * 4f);
            n.text.transform.position = n.at + Vector3.up * (n.age * 0.9f);
            n.text.transform.localScale = Vector3.one * (pop * n.size);
            n.text.alpha = Mathf.Clamp01((1f - n.age) * 3f);
        }

        shakeTime -= dt;
        view.position = shakeTime > 0f ? home + (Vector3)(Random.insideUnitCircle * shake) : home;

        if (!veil.enabled) return;
        var tint = veil.color;
        tint.a = Mathf.Max(0f, tint.a - veilAlpha * dt * 3.5f);
        veil.color = tint;
        veil.enabled = tint.a > 0f;
    }

    private void Retire(Bit bit)
    {
        bit.t.gameObject.SetActive(false);
        spare.Push(bit);
    }

    private void Retire(Note note)
    {
        note.text.renderer.enabled = false;
        spareNotes.Push(note);
    }

    public void Clear()
    {
        vfx.Clear();
        foreach (var b in bits) Retire(b);
        bits.Clear();
        foreach (var n in notes) Retire(n);
        notes.Clear();
        shakeTime = 0f;
        view.position = home;
        veil.enabled = false;
    }
}
