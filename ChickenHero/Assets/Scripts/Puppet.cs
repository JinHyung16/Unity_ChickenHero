using System.Collections.Generic;
using UnityEngine;

public class Puppet : MonoBehaviour
{
    public enum Gait { Stand, Walk, Fly, Slide }

    public SpriteRenderer sr;
    public Gait gait;
    public float speed = 1f;
    public float lean;
    public bool down;
    public System.Action Landed;

    private const float ShootTime = 0.18f, HurtTime = 0.28f, JumpTime = 0.4f, PopTime = 0.3f, DieTime = 0.65f;

    private SpriteRenderer shadow;
    private Sprite normal, blink, shoot, hurt;
    private float height, unit, phase, shootLeft, hurtLeft, jumpLeft, popLeft, blinkIn, dieLeft, fallen, spin, face = 1f, faceGoal = 1f;
    private int jumps, steps;
    private Vector3 fling;
    private float goal, rest, peck;

    private static readonly Stack<Puppet> spare = new Stack<Puppet>();

    public static Puppet Make(Vector3 at, int order)
    {
        Puppet puppet = null;
        while (puppet == null && spare.Count > 0) puppet = spare.Pop();
        if (puppet == null) puppet = Create();
        puppet.gameObject.SetActive(true);
        puppet.transform.position = at;
        puppet.transform.localScale = Vector3.one;
        puppet.sr.sortingOrder = order;
        puppet.sr.color = Color.white;
        puppet.shadow.enabled = true;
        puppet.gait = Gait.Stand;
        puppet.speed = puppet.face = puppet.faceGoal = 1f;
        puppet.lean = puppet.shootLeft = puppet.hurtLeft = puppet.jumpLeft = puppet.popLeft = puppet.dieLeft = puppet.fallen = puppet.peck = 0f;
        puppet.down = false;
        puppet.Landed = null;
        puppet.phase = Random.value * 10f;
        puppet.blinkIn = Random.Range(1f, 4f);
        puppet.goal = at.x;
        puppet.rest = Random.Range(0f, 2f);
        return puppet;
    }

    public static void Warm(int count)
    {
        while (spare.Count < count) Create().Release();
    }

    private static Puppet Create()
    {
        var puppet = new GameObject("puppet").AddComponent<Puppet>();
        puppet.sr = Child(puppet, "art", 0);
        puppet.shadow = Child(puppet, "shadow", -4);
        puppet.shadow.sprite = Art.Get("fx_dot");
        puppet.shadow.color = new Color(0.1f, 0.05f, 0.15f, 0.25f);
        return puppet;
    }

    public void Release()
    {
        gameObject.SetActive(false);
        spare.Push(this);
    }

    private static SpriteRenderer Child(Puppet parent, string name, int order)
    {
        var child = new GameObject(name).AddComponent<SpriteRenderer>();
        child.transform.SetParent(parent.transform, false);
        child.sortingOrder = order;
        return child;
    }

    public void Dress(string artPath, float tall)
    {
        normal = Art.Get(artPath);
        blink = Face(artPath + "_blink");
        shoot = Face(artPath + "_shoot");
        hurt = Face(artPath + "_hurt");
        height = tall;
        unit = tall / normal.bounds.size.y;
        sr.sprite = normal;
        Pose(0f);
    }

    private Sprite Face(string path)
    {
        var sprite = Art.Get(path);
        return sprite != null ? sprite : normal;
    }

    public void Shoot() => shootLeft = ShootTime;
    public void Hurt() => hurtLeft = HurtTime;
    public void Pop() => popLeft = PopTime;

    public void Jump(int times = 1)
    {
        if (jumpLeft > 0f) return;
        jumps = times;
        jumpLeft = JumpTime;
    }

    public void Die()
    {
        dieLeft = DieTime;
        fling = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(4f, 6f));
        spin = Random.Range(400f, 700f) * -Mathf.Sign(fling.x);
        shadow.enabled = false;
        sr.sprite = hurt;
        sr.sortingOrder = 3;
    }

    public void Stroll(float left, float right)
    {
        if (jumpLeft > 0f) return;
        peck -= Time.deltaTime;
        if (rest > 0f)
        {
            rest -= Time.deltaTime;
            gait = Gait.Stand;
            if (rest <= 0f) goal = Random.Range(left, right);
            return;
        }
        var p = transform.position;
        float gap = goal - p.x;
        if (Mathf.Abs(gap) < 0.05f)
        {
            rest = Random.Range(1.5f, 4f);
            if (Random.value < 0.6f) peck = 1.2f;
            return;
        }
        gait = Gait.Walk;
        faceGoal = Mathf.Sign(gap);
        p.x += faceGoal * Mathf.Min(Mathf.Abs(gap), 0.6f * Time.deltaTime);
        transform.position = p;
    }

    private void Update()
    {
        float real = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (dieLeft > 0f) { Fly(real); return; }
        float dt = down ? real : Time.deltaTime;
        if (dt <= 0f) return;
        phase += dt;
        shootLeft -= dt;
        hurtLeft -= dt;
        popLeft -= dt;
        blinkIn -= dt;
        if (blinkIn < -0.13f) blinkIn = Random.Range(1.5f, 4.5f);
        if (jumpLeft > 0f && (jumpLeft -= dt) <= 0f && --jumps > 0) jumpLeft = JumpTime;
        fallen = Mathf.MoveTowards(fallen, down ? 1f : 0f, dt * 4f);
        face = Mathf.MoveTowards(face, faceGoal, dt * 12f);
        sr.sprite = down || hurtLeft > 0f ? hurt : shootLeft > 0f ? shoot : blinkIn < 0f ? blink : normal;
        Pose(phase);
    }

    private void Pose(float t)
    {
        float squash = 0f, hop = 0f, tilt = lean;
        if (gait == Gait.Stand)
        {
            squash = Mathf.Sin(t * 3.4f) * 0.03f;
            tilt += Mathf.Sin(t * 1.7f) * 1.5f;
        }
        else if (gait == Gait.Walk)
        {
            float w = t * speed * 6f, air = Mathf.Abs(Mathf.Sin(w));
            hop = air * 0.11f * height;
            squash = (0.35f - air) * 0.16f;
            tilt += Mathf.Sin(w) * 8f;
            int step = Mathf.FloorToInt(w / Mathf.PI);
            if (step != steps) { steps = step; Landed?.Invoke(); }
        }
        else if (gait == Gait.Fly)
        {
            hop = (0.22f + 0.07f * Mathf.Sin(t * 3f)) * height;
            squash = Mathf.Sin(t * 16f) * 0.09f;
            tilt += Mathf.Sin(t * 2.2f) * 5f;
        }
        else
        {
            squash = Mathf.Sin(t * speed * 7f) * 0.12f;
            tilt += Mathf.Sin(t * speed * 3.5f) * 7f;
        }

        if (shootLeft > 0f)
        {
            float k = Mathf.Sin(shootLeft / ShootTime * Mathf.PI);
            squash -= k * 0.14f;
            hop += k * 0.05f * height;
        }
        if (hurtLeft > 0f)
        {
            float k = hurtLeft / HurtTime;
            squash += k * 0.16f;
            tilt += Mathf.Sin(t * 70f) * k * 7f;
        }
        if (jumpLeft > 0f)
        {
            float k = Mathf.Sin((1f - jumpLeft / JumpTime) * Mathf.PI);
            hop += k * 0.55f * height;
            squash += 0.12f - k * 0.24f;
        }
        if (peck > 0f && gait == Gait.Stand) tilt -= Mathf.Abs(Mathf.Sin(peck * 8f)) * 28f * faceGoal;
        tilt = Mathf.Lerp(tilt, 88f, fallen);

        float size = 1f;
        if (popLeft > 0f)
        {
            float k = 1f - popLeft / PopTime;
            size = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f - (1f - k) * (1f - k);
        }

        float tall = (1f - squash) * size;
        var turn = Quaternion.Euler(0f, 0f, tilt);
        float side = Mathf.Abs(face) < 0.15f ? 0.15f : face;
        sr.transform.localScale = new Vector3(unit * (1f + squash) * size * side, unit * tall, 1f);
        sr.transform.localRotation = turn;
        sr.transform.localPosition = new Vector3(0f, hop - height * 0.5f) + turn * new Vector3(0f, height * 0.5f * tall);

        float near = (1f - Mathf.Clamp01(hop / height) * 0.5f) * size;
        shadow.transform.localPosition = new Vector3(0f, -height * 0.48f);
        shadow.transform.localScale = new Vector3(normal.bounds.size.x * unit * 0.72f * near, height * 0.15f * near, 1f);
    }

    private void Fly(float dt)
    {
        dieLeft -= dt;
        fling.y -= 16f * dt;
        transform.position += fling * dt;
        sr.transform.Rotate(0f, 0f, spin * dt);
        var color = Color.white;
        color.a = Mathf.Clamp01(dieLeft / 0.25f);
        sr.color = color;
        if (dieLeft <= 0f) Release();
    }
}
