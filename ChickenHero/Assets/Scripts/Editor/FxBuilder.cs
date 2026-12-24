using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FxBuilder
{
    private enum Curve { Flat, Grow, Shrink, Pop, Swell }
    private enum Fade { Out, InOut, Late, None }

    private class P
    {
        public int row, col, frames = 1, pick = 1, burst, order = 5, cycles = 1;
        public float life = 0.3f, life2, size = 1f, size2, speed, speed2, rate, distance, gravity, radius, delay, spin, stretch, drag, orbit, rise, noise, angle = 0f, turn, arc = 360f, w = 1f, h = 1f, x, y, alpha = 1f;
        public Color color = Color.white, color2;
        public Curve curve = Curve.Flat; public Fade fade = Fade.Out;
        public string mat = "toon";
        public bool world = true, local, tint, edge, loop, prewarm; public Vector2 box;
    }

    private static Material toon, glow, puff, mist;
    private static Transform root;
    private static bool looping;
    private static float duration;

    private static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    private static Material Mat(string name, float glowing, float core, float edge, float soft = 0f)
    {
        string path = $"Assets/Fx/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Chicken/FxToon")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Fx/fx_sheet.png"));
        m.SetFloat("_Glow", glowing); m.SetFloat("_Core", core); m.SetFloat("_Edge", edge); m.SetFloat("_Soft", soft);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Import()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Fx/fx_sheet.png");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.sRGBTexture = false;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
#pragma warning disable 618
        importer.spritesheet = new[]
        {
            new SpriteMetaData { name = "glow", rect = new Rect(0, 1792, 256, 256), alignment = 0 },
            new SpriteMetaData { name = "tail", rect = new Rect(1280, 1792, 256, 256), alignment = 9, pivot = new Vector2(0.5f, 0.78f) },
            new SpriteMetaData { name = "bolt0", rect = new Rect(0, 768, 256, 256), alignment = 0 },
            new SpriteMetaData { name = "bolt1", rect = new Rect(256, 768, 256, 256), alignment = 0 },
            new SpriteMetaData { name = "bolt2", rect = new Rect(512, 768, 256, 256), alignment = 0 },
            new SpriteMetaData { name = "bolt3", rect = new Rect(768, 768, 256, 256), alignment = 0 },
        };
#pragma warning restore 618
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_5x5 });
        importer.SaveAndReimport();
    }

    private static Sprite Cell(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Fx/fx_sheet.png").OfType<Sprite>().First(s => s.name == name);
    private static Sprite ArtOf(string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Battle/{id}.png");

    private static ParticleSystem.MinMaxCurve Between(float a, float b) => b == 0f ? new ParticleSystem.MinMaxCurve(a) : new ParticleSystem.MinMaxCurve(a, b);

    private static ParticleSystem Add(string name, P p)
    {
        var go = new GameObject((p.tint ? "tint_" : "") + name);
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(p.x, p.y);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duration;
        main.loop = p.loop || looping && p.burst == 0;
        main.prewarm = p.prewarm;
        main.playOnAwake = false;
        main.startDelay = p.delay;
        main.startLifetime = Between(p.life, p.life2);
        main.startSpeed = Between(p.speed, p.speed2);
        if (p.w != 1f || p.h != 1f)
        {
            main.startSize3D = true;
            main.startSizeX = Between(p.size * p.w, p.size2 * p.w);
            main.startSizeY = Between(p.size * p.h, p.size2 * p.h);
        }
        else main.startSize = Between(p.size, p.size2);
        main.startRotation = p.turn == 0f ? new ParticleSystem.MinMaxCurve(-p.angle * Mathf.Deg2Rad) : new ParticleSystem.MinMaxCurve(-p.turn * Mathf.Deg2Rad, p.turn * Mathf.Deg2Rad);
        var c1 = p.color; c1.a = p.alpha;
        var c2 = p.color2 == default ? c1 : p.color2; c2.a = p.alpha;
        main.startColor = p.color2 == default ? new ParticleSystem.MinMaxGradient(c1) : new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = p.gravity;
        main.simulationSpace = p.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = p.rate;
        emission.rateOverDistance = p.distance;
        if (p.burst > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)p.burst) });

        var shape = ps.shape;
        shape.enabled = p.radius > 0f || p.speed != 0f || p.box != default;
        shape.shapeType = p.box != default ? ParticleSystemShapeType.Rectangle : ParticleSystemShapeType.Circle;
        if (p.box != default) shape.scale = new Vector3(p.box.x, p.box.y, 1f);
        shape.radius = Mathf.Max(0.01f, p.radius);
        shape.radiusThickness = p.edge ? 0f : 1f;
        shape.arc = p.arc;
        if (p.arc < 360f) shape.rotation = new Vector3(0f, 0f, 90f - p.arc * 0.5f);

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = sheet.numTilesY = 8;
        if (p.frames > 1)
        {
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Custom;
            sheet.rowIndex = p.row;
            sheet.cycleCount = p.cycles;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, p.cycles > 1 ? 1f : 0.999f));
            if (p.cycles > 1) sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
        }
        else
        {
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            float first = (p.row * 8 + p.col + 0.01f) / 64f, last = (p.row * 8 + p.col + p.pick - 0.01f) / 64f;
            sheet.frameOverTime = p.pick > 1 ? new ParticleSystem.MinMaxCurve(first, last) : new ParticleSystem.MinMaxCurve(first + 0.4f / 64f);
        }

        var fade = ps.colorOverLifetime;
        fade.enabled = p.fade != Fade.None;
        var g = new Gradient();
        var white = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
        if (p.fade == Fade.Out) g.SetKeys(white, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        else if (p.fade == Fade.Late) g.SetKeys(white, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        else g.SetKeys(white, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = p.curve != Curve.Flat;
        var k = p.curve == Curve.Grow ? new AnimationCurve(new Keyframe(0f, 0.2f, 0f, 3.2f), new Keyframe(1f, 1f, 0f, 0f))
            : p.curve == Curve.Shrink ? AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f)
            : p.curve == Curve.Pop ? new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.75f))
            : new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.15f));
        size.size = new ParticleSystem.MinMaxCurve(1f, k);

        if (p.spin != 0f) { var s = ps.rotationOverLifetime; s.enabled = true; s.z = p.turn == 0f || p.cycles < 0 ? new ParticleSystem.MinMaxCurve(p.spin * Mathf.Deg2Rad) : new ParticleSystem.MinMaxCurve(-p.spin * Mathf.Deg2Rad, p.spin * Mathf.Deg2Rad); }
        if (p.drag > 0f) { var d = ps.limitVelocityOverLifetime; d.enabled = true; d.limit = 100f; d.drag = p.drag; }
        if (p.orbit != 0f || p.rise != 0f)
        {
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = v.z = new ParticleSystem.MinMaxCurve(0f, 0f); v.y = new ParticleSystem.MinMaxCurve(p.rise * 0.7f, p.rise * 1.3f);
            if (p.orbit != 0f) { v.space = ParticleSystemSimulationSpace.Local; v.orbitalZ = p.orbit; }
        }
        if (p.noise > 0f) { var n = ps.noise; n.enabled = true; n.strength = p.noise; n.frequency = 0.4f; n.quality = ParticleSystemNoiseQuality.Low; }

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = p.mat == "glow" ? glow : p.mat == "puff" ? puff : p.mat == "mist" ? mist : toon;
        r.sortingOrder = p.order;
        r.renderMode = p.stretch > 0f ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        if (p.stretch > 0f) { r.velocityScale = 0.045f * p.stretch; r.lengthScale = 1.4f; }
        r.alignment = p.local ? ParticleSystemRenderSpace.Local : ParticleSystemRenderSpace.View;
        r.minParticleSize = 0f;
        r.maxParticleSize = 5f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    private static SpriteRenderer Pic(string name, Sprite sprite, float width, float height, Color color, int order, string mat = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (mat != null) sr.sharedMaterial = mat == "glow" ? glow : toon;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1f);
        return sr;
    }

    private static void Make(string id, bool loops, float seconds, Action body)
    {
        root = new GameObject(id).transform;
        looping = loops;
        duration = seconds;
        body();
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"Assets/Resources/Fx/{id}.prefab");
        UnityEngine.Object.DestroyImmediate(root.gameObject);
    }

    private static void Sparks(Color c, int n, float speed, float size = 0.17f, float gravity = 0.8f, bool tint = false) =>
        Add("sparks", new P { row = 0, col = 0, burst = n, life = 0.22f, life2 = 0.48f, speed = speed * 0.4f, speed2 = speed, size = size * 0.7f, size2 = size * 1.4f, gravity = gravity, stretch = 1f, radius = 0.15f, drag = 2f, color = c, order = 7, curve = Curve.Shrink, fade = Fade.None, tint = tint });

    private static void Ring(Color c, float size, float life = 0.3f, int col = 2, int order = 4, bool tint = false, float delay = 0f) =>
        Add("ring", new P { row = 0, col = col, burst = 1, life = life, size = size, curve = Curve.Grow, color = c, order = order, tint = tint, delay = delay });

    private static void Blast(Color main, Color hot, Color smoke, Color ground)
    {
        Add("ground", new P { row = 5, col = 2, burst = 1, life = 1.1f, size = 2f, color = ground, order = -3, mat = "puff", turn = 180f, alpha = 0.85f });
        Add("flash", new P { row = 0, col = 0, burst = 1, life = 0.16f, size = 4.2f, color = main, order = 4, mat = "glow", alpha = 0.8f });
        Add("smoke", new P { row = 3, col = 0, pick = 4, burst = 7, life = 0.5f, life2 = 0.85f, size = 0.7f, size2 = 1.15f, speed = 1.4f, speed2 = 2.8f, radius = 0.35f, drag = 3f, rise = 0.6f, color = smoke, order = 4, mat = "puff", turn = 40f, spin = 40f, curve = Curve.Pop, fade = Fade.Late });
        Add("fire", new P { row = 2, frames = 8, burst = 1, life = 0.42f, size = 2.9f, color = main, order = 5, turn = 180f });
        Add("pops", new P { row = 2, frames = 8, burst = 4, life = 0.3f, life2 = 0.45f, size = 1.1f, size2 = 1.7f, radius = 0.75f, edge = true, delay = 0.05f, color = hot, order = 6, turn = 180f });
        Add("star", new P { row = 5, col = 7, burst = 1, life = 0.13f, size = 2.7f, color = hot, order = 7, turn = 180f, curve = Curve.Pop });
        Ring(hot, 2.7f);
        Sparks(hot, 14, 9f);
    }

    private static void Shards(Color ice, Color pale)
    {
        Add("ground", new P { row = 5, col = 0, burst = 1, life = 1.6f, size = 2.5f, color = ice, order = -3, turn = 180f, fade = Fade.Late });
        Add("flash", new P { row = 0, col = 0, burst = 1, life = 0.16f, size = 4f, color = ice, order = 4, mat = "glow", alpha = 0.8f });
        Add("mist", new P { row = 3, col = 4, pick = 4, burst = 5, life = 0.6f, life2 = 1f, size = 1.1f, size2 = 1.8f, speed = 0.8f, speed2 = 1.6f, radius = 0.4f, drag = 2f, color = pale, order = 4, turn = 180f, spin = 30f, alpha = 0.8f });
        Add("spikes", new P { row = 7, frames = 8, burst = 1, life = 0.6f, size = 3f, color = ice, order = 5, turn = 180f, fade = Fade.None });
        Add("shards", new P { row = 0, col = 7, burst = 11, life = 0.4f, life2 = 0.7f, size = 0.35f, size2 = 0.7f, speed = 4f, speed2 = 8f, radius = 0.3f, gravity = 1.6f, drag = 1f, color = pale, order = 6, turn = 180f, spin = 500f, curve = Curve.Shrink, fade = Fade.None });
        Add("flakes", new P { row = 5, col = 5, burst = 6, life = 0.7f, life2 = 1.2f, size = 0.22f, size2 = 0.42f, speed = 1f, speed2 = 2.4f, radius = 0.8f, drag = 2f, rise = 0.5f, color = Color.white, order = 7, turn = 180f, spin = 120f, fade = Fade.Late });
        Ring(pale, 2.8f);
        Sparks(pale, 8, 7f, 0.13f);
    }

    private static void Meteor(Color main, Color hot, Color smoke, float size)
    {
        Add("halo", new P { row = 0, col = 0, burst = 1, life = 5f, size = size * 2.6f, color = main, order = 3, mat = "glow", world = false, alpha = 0.7f, fade = Fade.None });
        Add("smoke", new P { row = 3, col = 0, pick = 4, distance = 2.2f, life = 0.35f, life2 = 0.6f, size = size * 0.6f, size2 = size * 0.9f, radius = 0.12f, color = smoke, order = 3, mat = "puff", turn = 180f, curve = Curve.Swell });
        Add("flame", new P { row = 2, frames = 8, distance = 5f, life = 0.26f, life2 = 0.4f, size = size * 1.1f, size2 = size * 1.5f, radius = 0.1f, color = main, color2 = hot, order = 4, turn = 180f, curve = Curve.Shrink });
        Add("core", new P { row = 0, col = 1, burst = 1, life = 5f, size = size, color = hot, order = 5, world = false, fade = Fade.None });
        Add("spark", new P { row = 0, col = 0, distance = 3f, life = 0.3f, life2 = 0.5f, size = 0.12f, size2 = 0.24f, speed = 0.6f, speed2 = 2f, radius = 0.2f, color = hot, order = 6, curve = Curve.Shrink, fade = Fade.None });
    }

    private static void Zone(float seconds, Color ground, int row, int col, string mat, float alpha = 1f)
    {
        Add("ground", new P { row = row, col = col, burst = 1, life = seconds, size = 2.35f, color = ground, order = -3, mat = mat, turn = 180f, fade = Fade.InOut, alpha = alpha });
    }

    private static void Strike(Color main, Color pale)
    {
        Add("scorch", new P { row = 5, col = 2, burst = 1, life = 0.8f, size = 1.7f, color = C("#4A3550"), order = -3, mat = "puff", turn = 180f, alpha = 0.7f });
        Add("bolt", new P { row = 4, col = 0, pick = 8, burst = 1, life = 0.16f, size = 9f, w = 1f, h = 0.27f, y = 4.35f, angle = 90f, color = main, order = 8 });
        Add("bolt2", new P { row = 4, col = 0, pick = 8, burst = 1, life = 0.16f, size = 9f, w = 1f, h = 0.17f, y = 4.35f, angle = 90f, delay = 0.09f, color = pale, order = 8 });
        Add("flash", new P { row = 0, col = 0, burst = 1, life = 0.22f, size = 3.6f, color = main, order = 6, mat = "glow", alpha = 0.9f });
        Add("star", new P { row = 5, col = 7, burst = 1, life = 0.15f, size = 1.9f, color = main, order = 8, turn = 180f, curve = Curve.Pop });
        Add("crackle", new P { row = 4, col = 0, pick = 8, burst = 4, life = 0.12f, life2 = 0.3f, size = 0.8f, size2 = 1.3f, radius = 0.5f, delay = 0.06f, color = main, order = 7, turn = 180f });
        Ring(main, 1.9f, 0.24f);
        Sparks(pale, 9, 8f, 0.14f);
    }

    [MenuItem("Tools/Fx/Build")]
    public static void BuildAll()
    {
        Directory.CreateDirectory("Assets/Resources/Fx");
        AssetDatabase.Refresh();
        Import();
        toon = Mat("FxToon", 0.25f, 1f, 3.2f);
        glow = Mat("FxGlow", 1f, 0.35f, 1f);
        puff = Mat("FxPuff", 0f, 0f, 6f);
        mist = Mat("FxMist", 0.2f, 0f, 1f, 1f);
        Color white = Color.white, fire = C("#FF6A1A"), sun = C("#FFC22E"), red = C("#F0321E"), soot = C("#6B4650"), ash = C("#3E2A33"),
            ice = C("#49C8FF"), pale = C("#C4F2FF"), deepIce = C("#2E8BFF"), acid = C("#7BE82C"), moss = C("#3FA51E"), lime = C("#CFFF6A"),
            violet = C("#9A4DFF"), lilac = C("#D9B0FF"), pink = C("#FF5CB0"), rose = C("#FFB3DC"), gold = C("#FFB400"), cream = C("#FFF1D6");

        Make("shot", false, 1f, () =>
        {
            Pic("tail", Cell("tail"), 0.62f, 1.55f, white, 1, "toon");
            Pic("glow", Cell("glow"), 1.1f, 1.1f, new Color(1f, 1f, 1f, 0.55f), 1, "glow");
            Pic("egg", ArtOf("egg"), 0.34f, 0.45f, white, 2);
        });
        Make("arc", false, 1f, () => { for (int i = 0; i < 4; i++) Pic("bolt" + i, Cell("bolt" + i), 1f, 1f, white, 7, "toon"); });
        Make("dust", false, 1f, () => Add("puff", new P { row = 3, col = 0, pick = 4, burst = 5, life = 0.25f, life2 = 0.45f, size = 0.25f, size2 = 0.5f, speed = 1.2f, speed2 = 2.4f, radius = 0.15f, drag = 3f, color = cream, order = 1, mat = "puff", turn = 180f, curve = Curve.Pop }));
        Make("sparkle", false, 1f, () => Add("stars", new P { row = 0, col = 4, rate = 26f, life = 0.3f, life2 = 0.55f, size = 0.35f, size2 = 0.8f, radius = 1f, color = sun, order = 7, curve = Curve.Pop }));
        Make("finale", false, 1f, () =>
        {
            Blast(gold, sun, cream, ash);
            for (int i = 0; i < 6; i++) Add("pop" + i, new P { row = 2, frames = 8, burst = 1, life = 0.45f, size = 2f, size2 = 2.8f, radius = 1.4f, delay = 0.12f + i * 0.1f, color = i % 2 == 0 ? fire : sun, order = 6, turn = 180f });
            Ring(white, 4.5f, 0.45f, 2, 7, false, 0.15f);
            Ring(sun, 6f, 0.6f, 2, 7, false, 0.4f);
            Add("candy", new P { row = 0, col = 4, burst = 18, life = 0.7f, life2 = 1.2f, size = 0.4f, size2 = 0.9f, speed = 4f, speed2 = 10f, drag = 1.5f, color = sun, color2 = white, order = 8, turn = 90f, spin = 300f, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("hit", false, 1f, () =>
        {
            Add("star", new P { row = 5, col = 7, burst = 1, life = 0.12f, size = 0.95f, size2 = 1.25f, color = white, order = 6, turn = 180f, curve = Curve.Pop, tint = true });
            Sparks(white, 4, 6.5f, 0.12f, 1f, true);
        });
        Make("crit", false, 1f, () =>
        {
            Add("star", new P { row = 5, col = 7, burst = 1, life = 0.18f, size = 2f, color = gold, order = 6, turn = 180f, curve = Curve.Pop });
            Add("flare", new P { row = 0, col = 4, burst = 1, life = 0.2f, size = 2.5f, color = sun, order = 7, curve = Curve.Pop });
            Ring(gold, 1.5f, 0.22f);
            Sparks(sun, 8, 9f, 0.15f);
        });
        Make("death", false, 1f, () =>
        {
            Add("star", new P { row = 5, col = 7, burst = 1, life = 0.16f, size = 1.7f, color = white, order = 4, turn = 180f, curve = Curve.Pop, tint = true });
            Add("puff", new P { row = 3, col = 0, pick = 4, burst = 5, life = 0.4f, life2 = 0.65f, size = 0.45f, size2 = 0.8f, speed = 1.4f, speed2 = 2.8f, radius = 0.2f, drag = 3f, rise = 0.5f, color = cream, order = 4, mat = "puff", turn = 40f, spin = 60f, curve = Curve.Pop, fade = Fade.Late });
            Ring(white, 1.6f, 0.25f, 2, 4, true);
            Sparks(white, 5, 5.5f, 0.14f, 1f, true);
        });
        Make("muzzle", false, 1f, () =>
        {
            Add("flash", new P { row = 5, col = 7, burst = 1, life = 0.09f, size = 0.6f, size2 = 0.8f, color = sun, order = 3, turn = 180f, curve = Curve.Pop, tint = true });
            Add("puff", new P { row = 3, col = 0, pick = 4, burst = 2, life = 0.2f, life2 = 0.3f, size = 0.22f, size2 = 0.34f, speed = 0.8f, speed2 = 1.6f, color = cream, order = 1, mat = "puff", turn = 180f });
        });
        Make("ember", false, 1f, () => Add("flame", new P { row = 1, frames = 8, burst = 1, life = 0.35f, life2 = 0.5f, size = 0.55f, size2 = 0.85f, radius = 0.3f, rise = 1.4f, color = fire, color2 = sun, order = 5, fade = Fade.Late }));
        Make("venom", false, 1f, () =>
        {
            Add("mist", new P { row = 3, col = 4, pick = 4, burst = 1, life = 0.5f, life2 = 0.7f, size = 0.6f, size2 = 0.9f, radius = 0.25f, rise = 0.8f, color = acid, order = 4, turn = 180f, alpha = 0.7f });
            Add("bubble", new P { row = 5, col = 4, burst = 1, life = 0.35f, life2 = 0.55f, size = 0.14f, size2 = 0.28f, radius = 0.35f, rise = 1.3f, color = acid, order = 5, curve = Curve.Swell, fade = Fade.Late });
        });
        Make("chill", false, 1f, () =>
        {
            Add("flake", new P { row = 5, col = 5, burst = 2, life = 0.4f, life2 = 0.65f, size = 0.25f, size2 = 0.42f, speed = 0.8f, speed2 = 1.8f, radius = 0.3f, drag = 2f, color = pale, order = 5, turn = 180f, spin = 180f, fade = Fade.Late });
            Add("shard", new P { row = 0, col = 7, burst = 2, life = 0.3f, life2 = 0.45f, size = 0.25f, size2 = 0.4f, speed = 2f, speed2 = 4f, gravity = 1f, color = ice, order = 5, turn = 180f, spin = 400f, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("ring", false, 1f, () => { Ring(white, 2f, 0.28f, 2, 4, true); });
        Make("mark", false, 1f, () => Add("ring", new P { row = 0, col = 2, burst = 1, life = 0.45f, size = 2.2f, color = white, order = -2, curve = Curve.Shrink, fade = Fade.None, alpha = 0.8f, tint = true }));
        Make("cast", false, 1f, () =>
        {
            Add("ring", new P { row = 0, col = 3, burst = 1, life = 0.3f, size = 2.6f, color = white, order = 1, curve = Curve.Grow, tint = true });
            Add("flare", new P { row = 0, col = 4, burst = 1, life = 0.24f, size = 2f, y = 0.9f, color = white, order = 4, curve = Curve.Pop, tint = true });
            Add("motes", new P { row = 0, col = 0, burst = 8, life = 0.3f, life2 = 0.55f, size = 0.14f, size2 = 0.26f, radius = 0.7f, edge = true, rise = 2.6f, color = white, order = 4, curve = Curve.Shrink, fade = Fade.None, tint = true });
        });
        Make("pierce", false, 1f, () =>
        {
            Add("star", new P { row = 5, col = 7, burst = 1, life = 0.14f, size = 1.5f, color = white, order = 6, turn = 180f, curve = Curve.Pop, tint = true });
            Add("cut", new P { row = 0, col = 6, burst = 2, life = 0.2f, size = 1.2f, size2 = 1.7f, color = white, order = 6, turn = 180f, spin = 500f, tint = true });
            Sparks(white, 6, 8f, 0.14f, 0.6f, true);
        });

        Make("comet", true, 1f, () => Meteor(fire, sun, soot, 0.75f));
        Make("comet_hit", false, 1f, () => Blast(fire, sun, soot, ash));
        Make("volcanoegg", true, 1f, () => Meteor(red, fire, ash, 1.05f));
        Make("volcanoegg_hit", false, 1f, () =>
        {
            Blast(red, fire, ash, C("#7A1B12"));
            Add("lava", new P { row = 0, col = 1, burst = 6, life = 0.5f, life2 = 0.8f, size = 0.14f, size2 = 0.3f, speed = 4f, speed2 = 8f, gravity = 2.4f, color = fire, color2 = red, order = 7, curve = Curve.Shrink, fade = Fade.None });
            Add("tongues", new P { row = 1, frames = 8, burst = 5, life = 0.5f, life2 = 0.9f, size = 0.7f, size2 = 1.2f, radius = 0.7f, rise = 0.6f, color = red, color2 = fire, order = 4, fade = Fade.Late });
        });
        Make("glacieregg", true, 1f, () =>
        {
            Add("halo", new P { row = 0, col = 0, burst = 1, life = 5f, size = 3.2f, color = ice, order = 3, mat = "glow", world = false, alpha = 0.7f, fade = Fade.None });
            Add("mist", new P { row = 3, col = 4, pick = 4, distance = 2.4f, life = 0.35f, life2 = 0.6f, size = 0.8f, size2 = 1.3f, radius = 0.15f, color = pale, order = 3, turn = 180f });
            Add("chips", new P { row = 0, col = 7, distance = 2f, life = 0.35f, life2 = 0.55f, size = 0.22f, size2 = 0.4f, speed = 0.5f, speed2 = 2f, radius = 0.3f, color = ice, order = 5, turn = 180f, spin = 400f, curve = Curve.Shrink, fade = Fade.None });
            Add("berg", new P { row = 0, col = 7, burst = 1, life = 5f, size = 2.1f, color = deepIce, order = 5, world = false, local = true, angle = 180f, fade = Fade.None });
            Add("berg2", new P { row = 0, col = 7, burst = 1, life = 5f, size = 1.4f, x = 0.3f, y = 0.35f, color = ice, order = 6, world = false, local = true, angle = 168f, fade = Fade.None });
        });
        Make("glacieregg_hit", false, 1f, () => Shards(ice, pale));

        Make("frost", false, 3f, () =>
        {
            Zone(3f, ice, 5, 0, "toon");
            Add("rune", new P { row = 5, col = 1, burst = 1, life = 3f, size = 2.1f, color = pale, order = -2, spin = 40f, world = false, fade = Fade.InOut, alpha = 0.75f });
            Add("mist", new P { row = 3, col = 4, pick = 4, rate = 4f, life = 0.8f, life2 = 1.2f, size = 0.8f, size2 = 1.3f, radius = 0.6f, rise = 0.2f, color = pale, order = -1, turn = 180f, spin = 30f, fade = Fade.InOut, alpha = 0.5f });
            Add("flakes", new P { row = 5, col = 5, rate = 9f, life = 0.7f, life2 = 1.1f, size = 0.15f, size2 = 0.32f, radius = 0.95f, rise = 0.9f, color = white, order = 5, turn = 180f, spin = 140f, fade = Fade.InOut });
            Add("glint", new P { row = 0, col = 4, rate = 5f, life = 0.25f, life2 = 0.4f, size = 0.35f, size2 = 0.6f, radius = 0.85f, color = pale, order = 5, curve = Curve.Pop });
        });
        Make("blizzardegg", false, 3f, () =>
        {
            Zone(3f, deepIce, 5, 0, "toon");
            Add("rune", new P { row = 5, col = 1, burst = 1, life = 3f, size = 2.2f, color = pale, order = -2, spin = 70f, world = false, fade = Fade.InOut });
            Add("gale", new P { row = 0, col = 6, rate = 11f, life = 0.45f, life2 = 0.7f, size = 1.1f, size2 = 2.3f, color = ice, color2 = pale, order = 5, turn = 180f, spin = 1f, world = false, alpha = 0.6f, fade = Fade.InOut });
            Add("mist", new P { row = 3, col = 4, pick = 4, rate = 8f, life = 0.7f, life2 = 1.1f, size = 1f, size2 = 1.6f, radius = 0.7f, orbit = 2.5f, color = pale, order = 4, turn = 180f, fade = Fade.InOut, alpha = 0.5f, world = false });
            Add("flakes", new P { row = 5, col = 5, rate = 16f, life = 0.6f, life2 = 1f, size = 0.18f, size2 = 0.36f, radius = 1f, edge = true, orbit = 4f, color = white, order = 6, turn = 180f, spin = 240f, fade = Fade.InOut, world = false });
            Add("chips", new P { row = 0, col = 7, rate = 8f, life = 0.4f, life2 = 0.7f, size = 0.22f, size2 = 0.42f, radius = 0.8f, edge = true, orbit = 5f, color = ice, order = 6, turn = 180f, spin = 300f, fade = Fade.InOut, world = false });
        });
        Make("puddle", false, 3f, () =>
        {
            Zone(3f, moss, 5, 3, "puff", 0.95f);
            Add("top", new P { row = 5, col = 3, burst = 1, life = 3f, size = 1.75f, color = acid, order = -2, mat = "puff", turn = 180f, fade = Fade.InOut });
            Add("bubbles", new P { row = 5, col = 4, rate = 9f, life = 0.4f, life2 = 0.8f, size = 0.16f, size2 = 0.42f, radius = 0.8f, rise = 0.35f, color = lime, order = -1, curve = Curve.Swell, fade = Fade.Late });
            Add("fume", new P { row = 3, col = 4, pick = 4, rate = 5f, life = 0.8f, life2 = 1.2f, size = 0.7f, size2 = 1.2f, radius = 0.7f, rise = 0.7f, color = acid, order = 4, turn = 180f, spin = 40f, fade = Fade.InOut, alpha = 0.5f });
        });
        Make("cloudegg", false, 3f, () =>
        {
            Zone(3f, moss, 5, 3, "puff", 0.7f);
            Add("back", new P { row = 3, col = 0, pick = 4, rate = 9f, life = 0.9f, life2 = 1.3f, size = 0.9f, size2 = 1.35f, radius = 0.85f, orbit = 0.9f, color = moss, order = 4, mat = "puff", turn = 30f, spin = 25f, fade = Fade.InOut, alpha = 0.8f, world = false, curve = Curve.Swell });
            Add("front", new P { row = 3, col = 4, pick = 4, rate = 9f, life = 0.8f, life2 = 1.2f, size = 1f, size2 = 1.7f, radius = 0.7f, orbit = 1.4f, color = acid, order = 5, turn = 180f, spin = 50f, fade = Fade.InOut, alpha = 0.7f, world = false });
            Add("bubbles", new P { row = 5, col = 4, rate = 8f, life = 0.5f, life2 = 0.9f, size = 0.16f, size2 = 0.36f, radius = 0.9f, rise = 0.9f, color = lime, order = 6, curve = Curve.Swell, fade = Fade.Late });
        });

        Make("lance", true, 1f, () =>
        {
            Add("halo", new P { row = 0, col = 0, burst = 1, life = 5f, size = 2.6f, color = gold, order = 3, mat = "glow", world = false, alpha = 0.6f, fade = Fade.None });
            Add("tail", new P { row = 0, col = 5, burst = 1, life = 5f, size = 1f, w = 1.3f, h = 3.4f, y = -1.2f, color = gold, order = 4, world = false, local = true, fade = Fade.None });
            Add("tip", new P { row = 0, col = 7, burst = 1, life = 5f, size = 1f, w = 1.3f, h = 2.3f, y = 0.1f, color = sun, order = 6, world = false, local = true, fade = Fade.None });
            Add("stars", new P { row = 0, col = 4, distance = 2f, life = 0.3f, life2 = 0.5f, size = 0.25f, size2 = 0.5f, radius = 0.3f, color = sun, order = 5, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("cometegg", true, 1f, () =>
        {
            Meteor(fire, sun, soot, 1.1f);
            Add("tail", new P { row = 0, col = 5, burst = 1, life = 5f, size = 1f, w = 2.2f, h = 4.6f, y = -1.6f, color = gold, order = 4, world = false, local = true, fade = Fade.None });
            Add("stars", new P { row = 0, col = 4, distance = 1.6f, life = 0.4f, life2 = 0.7f, size = 0.3f, size2 = 0.65f, radius = 0.5f, color = sun, order = 6, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("egg", false, 1f, () =>
        {
            Pic("tail", Cell("tail"), 1.5f, 3.6f, C("#FFE3A0"), 3, "toon");
            Pic("egg", ArtOf("egg"), 1.35f, 1.8f, white, 4);
        });
        Make("shotgunegg", false, 1f, () =>
        {
            Pic("tail", Cell("tail"), 1.6f, 4f, acid, 3, "toon");
            Pic("glow", Cell("glow"), 3f, 3f, new Color(0.48f, 0.91f, 0.17f, 0.6f), 3, "glow");
            Pic("egg", ArtOf("shotgunegg"), 1.4f, 1.85f, white, 4);
        });
        Make("feather", true, 1f, () =>
        {
            Add("halo", new P { row = 0, col = 0, burst = 1, life = 5f, size = 3.4f, color = pink, order = 3, mat = "glow", world = false, alpha = 0.55f, fade = Fade.None });
            Add("tail", new P { row = 0, col = 5, burst = 1, life = 5f, size = 1f, w = 1.7f, h = 4f, y = -1.3f, color = rose, order = 3, world = false, local = true, fade = Fade.None });
            Add("petals", new P { row = 5, col = 6, distance = 1.2f, life = 0.35f, life2 = 0.6f, size = 0.3f, size2 = 0.55f, radius = 0.3f, color = rose, order = 3, turn = 180f, spin = 300f, curve = Curve.Shrink, fade = Fade.None });
            Pic("quill", ArtOf("fx_feather"), 1.5f, 2.2f, white, 4);
        });

        Make("bomb", true, 1f, () =>
        {
            Pic("shell", ArtOf("fx_bomb"), 0.72f, 0.9f, white, 5);
            Add("fuse", new P { row = 0, col = 4, rate = 24f, life = 0.12f, life2 = 0.22f, size = 0.35f, size2 = 0.6f, y = 0.42f, color = sun, order = 6, turn = 90f });
            Add("trail", new P { row = 0, col = 0, distance = 7f, life = 0.25f, life2 = 0.35f, size = 0.4f, size2 = 0.6f, color = violet, order = 3, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("bomb_hit", false, 1f, () => Blast(violet, C("#FFB65C"), C("#55407A"), C("#3B2A55")));
        Make("clusteregg", true, 1f, () =>
        {
            Pic("shell", ArtOf("clusteregg"), 0.62f, 0.8f, white, 5);
            Add("fuse", new P { row = 0, col = 4, rate = 20f, life = 0.12f, life2 = 0.22f, size = 0.3f, size2 = 0.55f, y = 0.42f, color = rose, order = 6, turn = 90f });
            Add("trail", new P { row = 0, col = 0, distance = 7f, life = 0.25f, life2 = 0.4f, size = 0.4f, size2 = 0.6f, color = pink, order = 3, curve = Curve.Shrink, fade = Fade.None });
        });
        Make("clusteregg_hit", false, 1f, () =>
        {
            Blast(pink, rose, C("#FFC9E4"), C("#8A3A66"));
            Add("candy", new P { row = 0, col = 4, burst = 9, life = 0.5f, life2 = 0.8f, size = 0.35f, size2 = 0.7f, speed = 3f, speed2 = 7f, gravity = 1.2f, drag = 1f, color = sun, color2 = rose, order = 7, turn = 90f, spin = 300f, curve = Curve.Shrink, fade = Fade.None });
        });

        Make("bolt_hit", false, 1f, () => Strike(C("#FFD400"), C("#FFF3A0")));
        Make("stormegg_hit", false, 1f, () => Strike(C("#5AA8FF"), C("#FFF04A")));
        Make("plasmaegg_hit", false, 1f, () => Strike(C("#FF3FD0"), C("#FFC0F2")));
        Make("venomegg_hit", false, 1f, () =>
        {
            Strike(C("#6FE01E"), C("#E6FF7A"));
            Add("fume", new P { row = 3, col = 4, pick = 4, burst = 3, life = 0.6f, life2 = 0.9f, size = 0.8f, size2 = 1.3f, radius = 0.4f, rise = 0.6f, color = acid, order = 5, turn = 180f, spin = 40f, alpha = 0.7f });
        });

        Make("twisteregg", false, 4f, () =>
        {
            Add("halo", new P { row = 0, col = 0, burst = 1, life = 4f, size = 3f, color = violet, order = 3, mat = "glow", world = false, alpha = 0.35f, fade = Fade.InOut });
            for (int i = 0; i < 7; i++)
            {
                float k = i / 6f;
                Add("swirl" + i, new P { row = 6, frames = 8, cycles = 11 - i, burst = 1, life = 4f, size = 1f, w = Mathf.Lerp(0.75f, 2.5f, k), h = Mathf.Lerp(0.95f, 2.3f, k), x = Mathf.Sin(i * 1.3f) * 0.08f, y = Mathf.Lerp(-0.95f, 1.05f, k), color = i % 2 == 0 ? lilac : C("#A97BFF"), order = 4 + i % 2, world = false, fade = Fade.InOut });
            }
            Add("dust", new P { row = 3, col = 0, pick = 4, rate = 13f, life = 0.35f, life2 = 0.6f, size = 0.35f, size2 = 0.65f, speed = 0.8f, speed2 = 1.8f, radius = 0.3f, y = -0.95f, color = C("#E9DDF5"), order = 3, mat = "puff", turn = 180f, fade = Fade.Late });
            Add("leaves", new P { row = 5, col = 6, rate = 9f, life = 0.5f, life2 = 0.9f, size = 0.2f, size2 = 0.36f, radius = 0.9f, edge = true, orbit = 7f, color = acid, color2 = sun, order = 6, turn = 180f, spin = 500f, fade = Fade.InOut, world = false });
        });

        Ambient();
        AssetDatabase.SaveAssets();
        Debug.Log("fx built");
    }

    private static void Ambient()
    {
        var wide = new Vector2(7f, 12f);
        Action<string, P> air = (id, p) => Make(id, true, 5f, () => { p.box = wide; p.prewarm = true; p.order = p.order == 5 ? -4 : p.order; p.speed = p.speed == 0f ? 0.001f : p.speed; if (p.fade == Fade.Out) p.fade = Fade.InOut; Add("air", p); });
        air("air_battlebg", new P { row = 5, col = 6, rate = 1.6f, life = 5f, life2 = 8f, size = 0.16f, size2 = 0.26f, rise = -0.5f, noise = 0.5f, color = C("#E8A13A"), color2 = C("#9BC53D"), turn = 180f, spin = 90f, mat = "puff" });
        air("air_bg_den", new P { row = 0, col = 0, rate = 3f, life = 4f, life2 = 7f, size = 0.07f, size2 = 0.16f, rise = 0.15f, noise = 0.3f, color = C("#FFD98A"), alpha = 0.7f });
        air("air_bg_swamp", new P { row = 3, col = 4, mat = "mist", pick = 4, rate = 1.4f, life = 6f, life2 = 9f, size = 2.2f, size2 = 3.6f, noise = 0.25f, color = C("#B9E6A0"), alpha = 0.3f, turn = 180f, spin = 6f });
        air("air_bg_cliff", new P { row = 3, col = 4, mat = "mist", pick = 4, rate = 1.1f, life = 6f, life2 = 9f, size = 2.4f, size2 = 4f, rise = -0.25f, color = Color.white, alpha = 0.34f, turn = 180f });
        air("air_bg_mountain", new P { row = 0, col = 1, rate = 9f, life = 4f, life2 = 7f, size = 0.06f, size2 = 0.17f, rise = -1f, noise = 0.4f, color = Color.white, mat = "puff", order = 9 });
        air("air_bg_moon", new P { row = 0, col = 0, rate = 4f, life = 3f, life2 = 5f, size = 0.14f, size2 = 0.3f, noise = 0.6f, color = C("#FFE96A") });
        air("air_bg_river", new P { row = 0, col = 4, rate = 3f, life = 0.8f, life2 = 1.5f, size = 0.15f, size2 = 0.35f, color = C("#C9FBFF"), curve = Curve.Pop });
        air("air_bg_night", new P { row = 0, col = 0, rate = 4f, life = 3f, life2 = 6f, size = 0.12f, size2 = 0.28f, rise = 0.25f, noise = 0.4f, color = C("#6BFFD0"), color2 = C("#C79BFF") });
        air("air_bg_gold", new P { row = 0, col = 4, rate = 4f, life = 0.7f, life2 = 1.4f, size = 0.2f, size2 = 0.45f, color = C("#FFF0A0"), curve = Curve.Pop });
        air("air_bg_factory", new P { row = 3, col = 4, mat = "mist", pick = 4, rate = 1.6f, life = 4f, life2 = 6f, size = 1.4f, size2 = 2.4f, rise = 0.5f, color = C("#FFF3E0"), alpha = 0.35f, turn = 180f, spin = 10f });
        air("air_farmbg", new P { row = 5, col = 6, rate = 0.8f, life = 6f, life2 = 9f, size = 0.12f, size2 = 0.2f, rise = -0.35f, noise = 0.5f, color = C("#FFFFFF"), color2 = C("#FFC4DD"), turn = 180f, spin = 70f, mat = "puff" });
    }
}
