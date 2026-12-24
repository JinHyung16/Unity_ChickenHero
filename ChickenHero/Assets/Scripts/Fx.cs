using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Fx
{
    private const int Max = 260;

    private class Bit { public Transform t; public SpriteRenderer sr; public Vector3 velocity, from, to; public float gravity, spin, life, age, unit; public Color color; public Transform chase; }
    private class Note { public TextMeshPro text; public Vector3 at; public float age, size; }

    private readonly Sprite dot = Art("dot"), ring = Art("ring"), heart = Art("heart"), fill = Art("fill");
    private readonly Sprite burst = Art("burst"), smoke = Art("smoke"), fire = Art("fire"), ice = Art("ice"), bubble = Art("poison"), feather = Art("feather"),
        piece = Art("shell"), strike = Art("bolt"), spark = Art("spark"), yolk = Art("yolk"), coin = Art("coin");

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
        veil.sortingOrder = 20;
        veil.color = Color.clear;
        go.transform.localScale = new Vector3(cam.orthographicSize * cam.aspect * 2.4f, cam.orthographicSize * 2.4f, 1f) / fill.bounds.size.x;
    }

    private Bit Add(Sprite sprite, Vector3 at, Color color, Vector3 from, Vector3 to, float life, int order = 4, float delay = 0f)
    {
        if (bits.Count >= Max) return null;
        var bit = spare.Count > 0 ? spare.Pop() : NewBit();
        var sr = bit.sr;
        sr.gameObject.SetActive(delay <= 0f);
        sr.sprite = sprite;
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
        Turn(Add(burst, at, Color.white, Vector3.one * 0.3f, Vector3.one * (critical ? 1.7f : 1f), critical ? 0.2f : 0.13f, 5));
        Turn(Add(yolk, at, Color.white, Vector3.one * 0.25f, Vector3.one * 0.75f, 0.32f, 3));
        Spray(piece, at, shell, 3, 4.5f, 0.34f, 13f, 0.45f);
        Spray(dot, at, new Color(1f, 0.82f, 0.2f), 3, 3.5f, 0.16f, 9f, 0.32f);
    }

    public void Element(Vector3 at, bool burn, bool freeze, bool poison)
    {
        if (burn) Rise(fire, at, 2, 0.55f);
        if (freeze) Turn(Add(ice, at + (Vector3)(Random.insideUnitCircle * 0.25f), Color.white, Vector3.one * 0.15f, Vector3.one * 0.7f, 0.4f, 5));
        if (poison) Rise(bubble, at, 1, 0.5f);
    }

    private void Rise(Sprite sprite, Vector3 at, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            var bit = Add(sprite, at + (Vector3)(Random.insideUnitCircle * 0.3f), Color.white, Vector3.one * (size * Random.Range(0.8f, 1.2f)), Vector3.one * (size * 0.3f), Random.Range(0.35f, 0.55f), 5);
            if (bit != null) bit.velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1f, 2f));
        }
    }

    public void Dust(Vector3 at, float size)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var bit = Add(smoke, at, new Color(1f, 1f, 1f, 0.8f), Vector3.one * (size * 0.4f), Vector3.one * size, 0.35f, 1);
            if (bit != null) bit.velocity = new Vector3(side * size * 1.8f, 0.4f);
        }
    }

    public void Muzzle(Vector3 at)
    {
        Add(smoke, at, new Color(1f, 1f, 1f, 0.7f), Vector3.one * 0.2f, Vector3.one * 0.5f, 0.18f, 3);
        if (Random.value > 0.3f) return;
        var bit = Add(feather, at + Vector3.down * 0.5f, Color.white, Vector3.one * 0.35f, Vector3.one * 0.25f, 0.9f, 3);
        if (bit == null) return;
        bit.velocity = new Vector3(Random.Range(-1.8f, 1.8f), 1.5f);
        bit.gravity = 2.5f;
        bit.spin = Random.Range(-200f, 200f);
    }

    public void Trail(Vector3 at, Color color, float size = 0.24f)
    {
        color.a = 0.55f;
        Add(dot, at, color, Vector3.one * size, Vector3.one * (size * 0.17f), 0.2f, 0);
    }

    public void Sparkle(Vector3 at, float radius, int count)
    {
        for (int i = 0; i < count; i++)
            Add(spark, at + (Vector3)(Random.insideUnitCircle * radius), Color.white, Vector3.one * 0.1f, Vector3.one * Random.Range(0.35f, 0.7f), 0.45f, 6, i * 0.05f);
    }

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
        if (notes.Count >= 30) return;
        var note = spareNotes.Count > 0 ? spareNotes.Pop() : new Note { text = MakeNote() };
        var text = note.text;
        text.gameObject.SetActive(true);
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
        text.fontSize = 4.2f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.sortingOrder = 8;
        return text;
    }

    public void Death(Vector3 at, float size, Color fur)
    {
        Turn(Add(burst, at, Color.white, Vector3.one * (size * 0.5f), Vector3.one * (size * 1.7f), 0.18f, 4));
        for (int i = 0; i < 4; i++)
        {
            var bit = Add(smoke, at, Color.white, Vector3.one * (size * 0.35f), Vector3.one * (size * 0.8f), 0.45f, 4);
            if (bit != null) bit.velocity = Quaternion.Euler(0f, 0f, i * 90f + Random.Range(0f, 60f)) * Vector3.right * (size * 1.6f);
        }
        Spray(dot, at, fur, 5, 3.5f, size * 0.16f, 6f, 0.45f);
    }

    public void Finale(Vector3 at)
    {
        for (int i = 0; i < 8; i++)
        {
            var spot = at + (Vector3)(Random.insideUnitCircle * 1.5f);
            Turn(Add(burst, spot, Color.white, Vector3.one * 0.5f, Vector3.one * 2.4f, 0.25f, 5, i * 0.09f));
            Add(smoke, spot, Color.white, Vector3.one * 0.6f, Vector3.one * 2f, 0.6f, 4, i * 0.09f);
        }
        Sparkle(at, 2f, 14);
    }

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

    public void Explode(Vector3 at, float radius, Color color)
    {
        Turn(Add(burst, at, Color.white, Vector3.one * radius, Vector3.one * (radius * 1.7f), 0.2f, 6));
        for (int i = 0; i < 3; i++)
        {
            var bit = Add(smoke, at, Color.white, Vector3.one * (radius * 0.4f), Vector3.one * (radius * 1.1f), 0.4f, 5);
            if (bit != null) bit.velocity = Quaternion.Euler(0f, 0f, i * 120f + Random.Range(0f, 90f)) * Vector3.right * radius;
        }
        Ring(at, radius, color);
        Spray(dot, at, color, 5, 5f, 0.22f, 8f, 0.4f);
    }

    public void Ring(Vector3 at, float radius, Color color) =>
        Add(ring, at, color, Vector3.one * (radius * 0.5f), Vector3.one * (radius * 2f), 0.25f);

    public void Ember(Vector3 at, bool poison = false)
    {
        var bit = Add(poison ? bubble : fire, at + (Vector3)(Random.insideUnitCircle * 0.35f), Color.white, Vector3.one * 0.36f, Vector3.one * 0.08f, 0.4f);
        if (bit != null) bit.velocity = Vector3.up * 1.6f;
    }

    public void Sky(Vector3 target)
    {
        var size = Vector3.one * 9f;
        Add(strike, target + Vector3.up * 4.4f, Color.white, size, size, 0.22f, 7);
        Turn(Add(burst, target, Color.white, Vector3.one * 0.6f, Vector3.one * 2.2f, 0.22f, 6));
        Dust(target + Vector3.down * 0.3f, 0.9f);
        Sparkle(target, 0.9f, 4);
    }

    public void Bolt(Vector3 a, Vector3 b)
    {
        var from = a;
        for (int i = 1; i <= 3; i++)
        {
            var to = i == 3 ? b : Vector3.Lerp(a, b, i / 3f) + (Vector3)(Random.insideUnitCircle * 0.25f);
            Beam(from, to, 0.24f, new Color(1f, 0.72f, 0.1f, 0.75f), 4);
            Beam(from, to, 0.09f, Color.white, 5);
            from = to;
        }
    }

    private void Beam(Vector3 a, Vector3 b, float width, Color color, int order)
    {
        var size = new Vector3((b - a).magnitude + width * 0.5f, width, 1f);
        var bit = Add(fill, (a + b) * 0.5f, color, size, size, 0.15f, order);
        if (bit != null) bit.t.right = b - a;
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
        veil.color = color;
    }

    public void Tick(float dt)
    {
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

        if (veil.color.a <= 0f) return;
        var tint = veil.color;
        tint.a = Mathf.Max(0f, tint.a - veilAlpha * dt * 3.5f);
        veil.color = tint;
    }

    private void Retire(Bit bit)
    {
        bit.t.gameObject.SetActive(false);
        spare.Push(bit);
    }

    private void Retire(Note note)
    {
        note.text.gameObject.SetActive(false);
        spareNotes.Push(note);
    }

    public void Clear()
    {
        foreach (var b in bits) Retire(b);
        bits.Clear();
        foreach (var n in notes) Retire(n);
        notes.Clear();
        shakeTime = 0f;
        view.position = home;
        veil.color = Color.clear;
    }
}
