using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using GooglePlayGames;
using GooglePlayGames.BasicApi;

public partial class ChickenGame : MonoBehaviour
{
    [SerializeField] private GameUI ui;

    public enum State { Title, Story, Farm, Shop, Hero, Dungeon, Battle, Cards, Paused, Revive, Result, Ending }

    private class Body { public Transform t; public SpriteRenderer sr, tail, glow; public float hp, maxHp, speed, reach, flash, burn, burnTime, slow, slowTime, drift, poison, poisonTime, venom, phase, pushed; public int style; public int pierce, gold; public Body lastHit; public bool boss, immune; public Puppet puppet; public float ember; }

    private readonly List<Body> shots = new List<Body>();
    private readonly List<Body> foes = new List<Body>();
    private readonly Stack<Body> spareShots = new Stack<Body>();
    private readonly List<Body> alive = new List<Body>();
    private readonly HashSet<Body> zapped = new HashSet<Body>();
    private Fx fx;
    private float hurtTime, crackCooldown, cheer, lastX;
    private AudioClip crackClip;
    private readonly List<SpriteRenderer> farmProps = new List<SpriteRenderer>();
    private readonly Stack<SpriteRenderer> spareProps = new Stack<SpriteRenderer>();
    private readonly List<Puppet> walkers = new List<Puppet>();
    private List<Build.Card> offer = new List<Build.Card>();
    private Build build;

    private Economy.Save save;
    private State state;
    private Transform player;
    private SpriteRenderer backdrop;
    private AudioSource audioSource;
    private AudioClip popClip, pickClip, hurtClip, boomClip;
    private Camera cam;
    private Sprite egg;
    private float halfW, halfH, fireTimer, spawnTimer, dragX, damage, interval, haste, popCooldown;
    private int life, maxLife, stage, wave, toSpawn, earned, selectedStage;
    private bool won, revived, blessed, doubled;
    private float banner, refreshIn, linger;
    private bool bonus;
    private Body carrier;
    private SpriteRenderer crate;
    private string bannerText = "";
    private int tab;
    private readonly List<LabelButton> chickenCells = new List<LabelButton>(), decorCells = new List<LabelButton>(), packCells = new List<LabelButton>();
    private Puppet chick;
    private SpriteRenderer hen;
    private Iap iap;
    private string playerName;
    private Economy.Save cloud;
    private bool cloudWaiting;

    private const float IdleAfter = 5f;
    private float touched;

    private void Awake()
    {
        Data.SelfCheck();
        Economy.SelfCheck();
        Build.SelfCheck();
        Gear.SelfCheck();
        Application.targetFrameRate = 60;
        cam = Camera.main;
        halfH = cam.orthographicSize;
        halfW = halfH * cam.aspect;

        egg = Art.Get("egg");
        backdrop = Make(Art.Get("farmbg"), halfH * 2f, Vector3.zero, -10);
        fx = new Fx(cam, ui.hud.info);

        audioSource = gameObject.AddComponent<AudioSource>();
        popClip = Tone(520f, 0.06f);
        pickClip = Tone(880f, 0.15f);
        hurtClip = Tone(140f, 0.2f);
        boomClip = Crack(0.22f);
        crackClip = Crack(0.07f);

        crate = Make(Art.Get("fx_crate"), 0.8f, Vector3.zero, 3);
        crate.gameObject.SetActive(false);
        for (int i = 0; i < 30; i++) Retire(NewShot());
        Puppet.Warm(20);
        chick = Puppet.Make(Vector3.zero, 2);
        hen = chick.sr;
        player = chick.transform;
        save = Economy.Load();
        Economy.Persist(save);
        selectedStage = save.stage;
        ApplyLeader();
        BindUI();
        iap = new Iap(DeliverProduct);
        if (Release.Selling) iap.Connect();
        if (Release.Monetized) Ads.Init();
        if (!Application.isEditor)
        {
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignIn);
        }
        GoTo(State.Title);
    }

    private void OnSignIn(SignInStatus status)
    {
        if (status != SignInStatus.Success) return;
        playerName = PlayGamesPlatform.Instance.GetUserDisplayName();
        CloudSave.SignIn();
        CloudSync();
    }

    private void CloudSync()
    {
        if (CloudSave.PlayerId == null) return;
        if (!CloudSave.Loaded) CloudSave.Load(OnCloudLoaded);
        else if (!cloudWaiting) CloudSave.Store(JsonUtility.ToJson(save), save.revision);
    }

    private void OnCloudLoaded(string json)
    {
        cloud = json == null ? null : JsonUtility.FromJson<Economy.Save>(json);
        cloudWaiting = true;
        if (state == State.Title || state == State.Farm) GoTo(state);
    }

    private void ApplyCloud()
    {
        if (!cloudWaiting) return;
        cloudWaiting = false;
        save = Economy.Merge(save, cloud, CloudSave.PlayerId);
        Economy.Regen(save, Economy.Now);
        Economy.Persist(save);
        selectedStage = save.stage;
        ApplyLeader();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) CloudSync();
    }

    private static AudioClip Tone(float hz, float seconds)
    {
        var data = new float[(int)(44100 * seconds)];
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Sin(2f * Mathf.PI * hz * i / 44100f) * (1f - (float)i / data.Length) * 0.25f;
        var clip = AudioClip.Create("tone", data.Length, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip Crack(float seconds)
    {
        var data = new float[(int)(44100 * seconds)];
        for (int i = 0; i < data.Length; i++)
        {
            float fade = 1f - (float)i / data.Length;
            data[i] = Random.Range(-1f, 1f) * fade * fade * fade * 0.3f;
        }
        var clip = AudioClip.Create("crack", data.Length, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }

    private SpriteRenderer Make(Sprite sprite, float height, Vector3 pos, int order)
    {
        var sr = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        Place(sr, sprite, height, pos, order);
        return sr;
    }

    private static void Place(SpriteRenderer sr, Sprite sprite, float height, Vector3 pos, int order)
    {
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
    }

    private SpriteRenderer Prop(Sprite sprite, float height, Vector3 pos, int order)
    {
        var sr = spareProps.Count > 0 ? spareProps.Pop() : new GameObject("prop").AddComponent<SpriteRenderer>();
        Place(sr, sprite, height, pos, order);
        sr.gameObject.SetActive(true);
        farmProps.Add(sr);
        return sr;
    }

    private void GoTo(State next)
    {
        state = next;
        touched = Time.unscaledTime;
        cam.cullingMask = Menu(next) ? 0 : ~0;
        bool settled = next == State.Title || next == State.Farm;
        if (settled) ApplyCloud();
        Time.timeScale = next == State.Cards || next == State.Paused || next == State.Revive ? 0f : 1f;
        bool inFarm = next == State.Title || next == State.Story || next == State.Farm || Menu(next) || next == State.Ending;
        player.gameObject.SetActive(!Menu(next));
        SetBackdrop(inFarm ? "farmbg" : dungeon != null || stage < 1 ? "battlebg" : Data.Stages[stage - 1].BackArt);
        if (!inFarm && dungeon != null) backdrop.color *= Color.Lerp(Color.white, Hex(dungeon.TintHex), 0.55f);
        if (inFarm)
        {
            ClearBattle();
            player.position = new Vector3(0f, next == State.Title ? 0f : -0.1f);
            player.localScale = Vector3.one * (next == State.Title ? 2f : 1.15f);
            BuildFarm(next == State.Farm || next == State.Ending);
        }
        Present();
        if (settled) CloudSync();
    }

    private void BuildFarm(bool visible)
    {
        foreach (var prop in farmProps) { prop.gameObject.SetActive(false); spareProps.Push(prop); }
        foreach (var walker in walkers) walker.Release();
        farmProps.Clear();
        walkers.Clear();
        if (!visible) return;

        foreach (var d in Data.Decors)
        {
            if (!save.decorIds.Contains(d.Id)) continue;
            var sprite = Art.Get(d.ArtPath);
            var deco = Prop(sprite, d.Height, new Vector3(d.PositionX * halfW, d.PositionY), -5);
            var size = sprite.bounds.size;
            float fit = Mathf.Min(d.Width / size.x, Mathf.Max(d.Height, 0.8f) / size.y);
            deco.transform.localScale = new Vector3(fit, fit, 1f);
        }

        int slot = 0;
        foreach (var c in Data.Chickens)
        {
            if (c.Id == save.leaderId || !save.chickenIds.Contains(c.Id)) continue;
            var friend = Puppet.Make(new Vector3((slot % 5 - 2) * halfW * 0.38f, 0.3f - slot / 5 * 1f), 1);
            friend.Dress(c.ArtPath, 0.8f * c.Size);
            slot++;
            walkers.Add(friend);
        }

        Prop(Art.Get("house"), 1.4f + 2.5f * save.house / Economy.MaxLevel, new Vector3(-halfW * 0.45f, 1.6f), 0);
        Prop(Art.Get("feeder"), 0.5f + 1.2f * save.feeder / Economy.MaxLevel, new Vector3(halfW * 0.45f, 1.1f), 0);

        for (int i = 0; i < Mathf.CeilToInt(20f * save.nest / Economy.MaxLevel); i++)
            Prop(egg, 0.45f, new Vector3(-halfW + 0.4f + (i % 6) * 0.32f, -0.35f - (i / 6) * 0.4f), 1);
    }

    private void StartBattle()
    {
        Economy.Regen(save, Economy.Now);
        if (save.stamina < Data.Int(ConstantType.StaminaPerBattle)) return;
        save.stamina -= Data.Int(ConstantType.StaminaPerBattle);
        blessed = save.noAds || save.blessed;
        save.blessed = false;
        Economy.Store(save);
        stage = selectedStage;
        dungeon = null;
        cardsLeft = Data.Int(ConstantType.StartCards);
        ResetBattle();
        var st = Data.Stages[stage - 1];
        Banner($"{st.BossName}: \"{st.Taunt}\"", 3f);
        ChooseEgg();
    }

    private void ResetBattle()
    {
        damage = Economy.Damage(save.house) * (1f + Gear.Stat(save, GearStat.Attack)) * (blessed ? 1f + Data.Const(ConstantType.BlessDamage) : 1f);
        critical = Gear.BaseCritical + Gear.Stat(save, GearStat.Critical);
        criticalDamage = Gear.BaseCriticalDamage + Gear.Stat(save, GearStat.CriticalDamage);
        bossDamage = 1f + Gear.Stat(save, GearStat.BossDamage);
        doubled = false;
        cheer = 0f;
        revived = false;
        interval = Economy.FireInterval(save.feeder) / (1f + Gear.Stat(save, GearStat.Speed));
        haste = Mathf.Sqrt(Economy.FireInterval(1) / interval);
        build = new Build();
        life = maxLife = 3 + Mathf.FloorToInt(Gear.Stat(save, GearStat.Life) + 0.001f);
        wave = toSpawn = 0;
        bonus = false;
        loot = "";
        earned = 0;
        won = false;
        GoTo(State.Battle);
        BuildFarm(false);
        player.position = new Vector3(0f, -halfH + 1.6f);
        player.localScale = Vector3.one;
        if (blessed) { fx.Sky(player.position); fx.Flash(new Color(1f, 0.95f, 0.5f, 0.5f)); fx.Shake(0.1f, 0.2f); }
    }

    private void NextWave()
    {
        wave++;
        toSpawn = Mathf.RoundToInt(Economy.WaveSize(wave) * styleCount[Data.Stages[stage - 1].Style]);
        spawnTimer = 0.5f;
        linger = 0f;
        GoTo(State.Battle);
    }

    private void ClearBattle()
    {
        foreach (var b in shots) Retire(b);
        foreach (var b in foes) b.puppet.Release();
        ClearSkills();
        carrier = null;
        crate.gameObject.SetActive(false);
        fx.Clear();
        shots.Clear();
        foes.Clear();
        hurtTime = 0f;
        chick.down = false;
        chick.lean = 0f;
        hen.enabled = true;
    }

    private void EndBattle(bool victory)
    {
        if (dungeon != null) { EndDungeon(); return; }
        won = victory;
        if (stage == save.stage) save.losses = victory ? 0 : save.losses + 1;
        if (victory)
        {
            loot = StageLoot(Data.StageRewards[stage - 1]);
            earned += Data.Stages[stage - 1].ClearBonus;
            if (stage == Economy.MaxStage) save.cleared = true;
            save.stage = Mathf.Max(save.stage, Mathf.Min(stage + 1, Economy.MaxStage));
            selectedStage = save.stage;
        }
        save.gold += earned;
        Economy.Store(save);
        ClearBattle();
        GoTo(State.Result);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (state == State.Battle) GoTo(State.Paused);
            else if (state == State.Paused) GoTo(State.Battle);
            else if (state == State.Farm) GoTo(State.Title);
            else if (Menu(state)) GoTo(State.Farm);
            else if (state == State.Title) Application.Quit();
        }
        if (Input.GetMouseButton(0)) touched = Time.unscaledTime;
        OnDemandRendering.renderFrameInterval = state == State.Battle || Time.unscaledTime - touched < IdleAfter ? 1 : 2;
        banner -= Time.unscaledDeltaTime;
        if (state == State.Farm) Wander();
        AnimateUI();
        refreshIn -= Time.unscaledDeltaTime;
        if (refreshIn <= 0f)
        {
            refreshIn = 0.1f;
            Economy.Regen(save, Economy.Now);
            Refresh();
        }
        if (state != State.Paused) fx.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        if (state != State.Battle) return;

        popCooldown -= Time.deltaTime;
        crackCooldown -= Time.deltaTime;
        Animate();
        Move();
        if (cheer <= 0f) Fire();
        SpawnEnemies();
        StepSkills();
        StepShots();
        StepBurn();
        StepFoes();

        if (dungeon != null) { StepDungeon(); return; }
        if (state == State.Battle) CarryCrate();
        if (state != State.Battle || toSpawn > 0) return;
        linger += Time.deltaTime;
        if (foes.Count > 0 && (linger < 12f || wave >= Data.Stages[stage - 1].Waves)) return;
        if (wave >= Data.Stages[stage - 1].Waves)
        {
            if (cheer <= 0f)
            {
                cheer = 1.5f;
                chick.Jump(4);
                fx.Confetti(halfW, halfH + 0.3f);
                audioSource.PlayOneShot(pickClip);
                Banner("클리어!", cheer);
            }
            cheer -= Time.deltaTime;
            if (cheer <= 0f) EndBattle(true);
            return;
        }
        ChooseEgg();
    }

    private void ChooseEgg()
    {
        offer = build.Offer(3, bonus);
        if (offer.Count == 0) Picked();
        else GoTo(State.Cards);
    }

    private void Move()
    {
        float x = cam.ScreenToWorldPoint(Input.mousePosition).x;
        if (Input.GetMouseButtonDown(0)) dragX = x;
        if (!Input.GetMouseButton(0)) return;
        var p = player.position;
        p.x = Mathf.Clamp(p.x + (x - dragX) * 1.3f, -halfW + 0.5f, halfW - 0.5f);
        player.position = p;
        dragX = x;
    }

    private void Fire()
    {
        fireTimer -= Time.deltaTime;
        if (fireTimer > 0f) return;
        fireTimer = interval;
        chick.Shoot();
        var art = build.lastCombo == null ? null : Art.Get(build.lastCombo.IconPath);
        var tint = art != null || build.last == null ? Color.white : Hex(build.last.ColorHex);
        var blaze = build.last == null ? new Color(1f, 0.72f, 0.2f) : Hex(build.last.ColorHex);
        fx.Muzzle(player.position + Vector3.up * 1.05f, blaze);
        float spread = build.fused.ContainsKey(Build.ShotgunId) ? 1.6f : 0.25f;
        for (int i = 0; i < build.shots; i++)
        {
            float side = i - (build.shots - 1) * 0.5f;
            var sprite = art != null ? art : egg;
            var s = spareShots.Count > 0 ? spareShots.Pop() : NewShot();
            s.t.gameObject.SetActive(true);
            s.sr.sprite = sprite;
            s.sr.color = tint;
            s.tail.color = blaze;
            s.glow.color = new Color(blaze.r, blaze.g, blaze.b, 0.55f);
            s.t.SetPositionAndRotation(player.position + new Vector3(side * 0.3f, 0.9f), Quaternion.FromToRotation(Vector3.up, new Vector3(side * spread, 12f)));
            s.sr.transform.localScale = Vector3.one * ((art != null ? 0.55f : 0.45f) / sprite.bounds.size.y);
            s.pierce = build.pierce;
            s.drift = side * spread;
            s.lastHit = null;
            shots.Add(s);
        }
    }

    private Body NewShot()
    {
        var t = Instantiate(fx.vfx.Prefab("shot")).transform;
        return new Body { t = t, tail = t.GetChild(0).GetComponent<SpriteRenderer>(), glow = t.GetChild(1).GetComponent<SpriteRenderer>(), sr = t.GetChild(2).GetComponent<SpriteRenderer>() };
    }

    private void Retire(Body shot)
    {
        shot.t.gameObject.SetActive(false);
        spareShots.Push(shot);
    }

    private void Animate()
    {
        float pace = Time.deltaTime > 0f ? (player.position.x - lastX) / Time.deltaTime : 0f;
        lastX = player.position.x;
        chick.lean = Mathf.Lerp(chick.lean, Mathf.Clamp(-pace * 4f, -20f, 20f), Time.deltaTime * 14f);
        hurtTime -= Time.deltaTime;
        hen.enabled = hurtTime <= 0f || (int)(hurtTime * 12f) % 2 == 0;
    }

    private static readonly string[] flyers = { "hawk", "owl", "bat", "crow", "ghost" };

    private Puppet MakeFoe(string artPath, float height, Vector3 at, int order, bool boss)
    {
        var puppet = Puppet.Make(at, order);
        puppet.gait = System.Array.Exists(flyers, artPath.EndsWith) ? Puppet.Gait.Fly
            : artPath.EndsWith("snake") || artPath.EndsWith("slime") ? Puppet.Gait.Slide : Puppet.Gait.Walk;
        puppet.Dress(artPath, height);
        if (!boss) return puppet;
        puppet.speed = 0.5f;
        puppet.Landed += () => { fx.Dust(puppet.transform.position + Vector3.down * (height * 0.45f), 0.9f); fx.Shake(0.05f, 0.1f); };
        return puppet;
    }

    private static readonly float[] styleCount = { 1f, 1f, 1f, 1.6f, 0.7f }, styleHp = { 1f, 1f, 0.8f, 0.6f, 1.2f }, styleSpeed = { 1f, 1f, 1.25f, 1f, 0.95f };

    private void SpawnEnemies()
    {
        if (dungeon != null) return;
        var st = Data.Stages[stage - 1];
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        if (toSpawn <= 0)
        {
            if (st.Summon == 0 || !foes.Exists(f => f.boss)) return;
            spawnTimer = 5f;
            for (int i = 0; i < st.Summon; i++) Spawn(st, false, false);
            return;
        }
        spawnTimer = Mathf.Max(0.2f, 0.75f - wave * 0.06f) / styleCount[st.Style];
        toSpawn--;
        bool boss = wave == st.Waves && toSpawn == 0;
        if (boss) { Banner($"{st.BossName} 등장!", 2.5f); spawnTimer = 5f; }
        var body = Spawn(st, boss, !boss && wave > 1 && toSpawn % 8 == 0);
        if (wave % 2 != 0 || toSpawn != Economy.WaveSize(wave) / 2) return;
        body.hp = body.maxHp *= 2f;
        carrier = body;
        crate.gameObject.SetActive(true);
    }

    private Body Spawn(Data.Stage st, bool boss, bool strong)
    {
        float height = boss ? Economy.IsChapterEnd(stage) ? 3.2f : 2.3f : strong ? 1.4f : 1f;
        float x = boss ? 0f : Random.Range(-halfW + 0.6f, halfW - 0.6f);
        var puppet = MakeFoe(boss ? st.BossArt : strong ? st.StrongArt : st.MinionArt, height, new Vector3(x, halfH + height * 0.5f), 0, boss);
        float hp = boss ? Economy.BossHp(stage) : Economy.EnemyHp(stage, wave) * (strong ? 4f : 1f) * styleHp[st.Style];
        hp *= 1f - Economy.Comeback(save, stage);
        var body = new Body
        {
            t = puppet.transform, sr = puppet.sr, puppet = puppet, hp = hp, maxHp = hp, boss = boss,
            speed = boss ? 0.35f : (strong ? 0.8f : 1.3f + wave * 0.08f) * styleSpeed[st.Style],
            style = st.Style, phase = Random.value * 6.28f,
            reach = height * 0.55f,
            gold = st.GoldPerKill * (boss ? 30 : strong ? 4 : 1),
        };
        foes.Add(body);
        return body;
    }

    private void CarryCrate()
    {
        if (carrier == null) return;
        if (foes.Contains(carrier)) { crate.transform.position = carrier.t.position + Vector3.up * (carrier.reach + 0.35f + Mathf.Sin(Time.time * 6f) * 0.05f); return; }
        bonus = carrier.hp <= 0f;
        crate.gameObject.SetActive(false);
        if (bonus) { fx.Coins(crate.transform.position, 6, player); fx.Sparkle(crate.transform.position, 0.8f); }
        carrier = null;
        if (bonus) ChooseEgg();
    }

    private void StepShots()
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i];
            s.t.position += new Vector3(s.drift, 12f) * Time.deltaTime;
            bool gone = s.t.position.y > halfH - 0.7f || Mathf.Abs(s.t.position.x) > halfW + 0.5f;

            for (int j = foes.Count - 1; j >= 0 && !gone; j--)
            {
                var f = foes[j];
                if (f.hp <= 0f || f == s.lastHit || (f.t.position - s.t.position).sqrMagnitude > f.reach * f.reach) continue;

                s.lastHit = f;
                gone = s.pierce-- <= 0;
                Strike(f, s.t.position);
            }

            if (!gone) continue;
            Retire(s);
            shots.RemoveAt(i);
        }
        Bury();
    }

    private void Strike(Body target, Vector3 at)
    {
        bool crit = Random.value < critical;
        float hit = damage * build.damage * (crit ? criticalDamage : 1f);
        Hurt(target, hit, crit);
        var shell = build.last == null ? new Color(1f, 0.93f, 0.8f) : Hex(build.last.ColorHex);
        fx.EggBreak(at, shell, crit);
        fx.Element(at, build.burn > 0f, build.freeze > 0f, build.poison > 0f);
        if (crackCooldown <= 0f) { audioSource.PlayOneShot(crackClip); crackCooldown = 0.06f; }

        if (build.splash > 0f)
        {
            fx.Ring(at, build.splash, shell);
            fx.Shake(0.04f, 0.08f);
            foreach (var f in foes)
                if (f != target && f.hp > 0f && (f.t.position - at).magnitude <= build.splash + f.reach * 0.5f) Hurt(f, hit * 0.5f);
        }

        var from = target;
        zapped.Clear();
        zapped.Add(target);
        for (int n = 0; n < build.chain; n++)
        {
            Body next = null;
            float best = 3f * 3f;
            foreach (var f in foes)
            {
                float distance = (f.t.position - from.t.position).sqrMagnitude;
                if (f.hp > 0f && distance < best && !zapped.Contains(f)) { next = f; best = distance; }
            }
            if (next == null) break;
            fx.Bolt(from.t.position, next.t.position, new Color(1f, 0.83f, 0f));
            Hurt(next, hit * 0.6f);
            zapped.Add(next);
            from = next;
        }
    }

    private void Wound(Body f, float amount)
    {
        if (f.boss) amount *= bossDamage;
        if (f.immune) score += amount;
        else f.hp -= amount;
    }

    private void Hurt(Body f, float amount, bool crit = false, bool quiet = false)
    {
        Wound(f, amount);
        if (!quiet) fx.Number(f.t.position + Vector3.up * (f.reach * 0.6f), f.boss ? amount * bossDamage : amount, crit);
        f.puppet.Hurt();
        f.flash = 0.07f;
        if (!f.boss) f.t.position += Vector3.up * 0.06f;
        if (build.burn > 0f) { f.burn = damage * build.burn; f.burnTime = 2f; }
        if (build.poison > 0f) { f.poison = damage * build.poison; f.poisonTime = 3f; }
        if (build.knock > 0f && !f.boss && Time.time >= f.pushed) { f.pushed = Time.time + 2f; f.t.position += Vector3.up * Mathf.Min(build.knock, halfH + 0.5f - f.t.position.y); }
        if (build.freeze > 0f) { f.slow = Mathf.Min(0.6f, build.freeze) * (f.boss ? 0.5f : 1f); f.slowTime = 1.2f; }
    }

    private void StepBurn()
    {
        foreach (var f in foes)
        {
            if (f.burnTime > 0f)
            {
                f.burnTime -= Time.deltaTime;
                Wound(f, f.burn * Time.deltaTime);
                f.ember -= Time.deltaTime;
                if (f.ember <= 0f) { fx.vfx.Burst("ember", f.t.position, Color.white); f.ember = 0.12f; }
            }
            if (f.poisonTime > 0f)
            {
                f.poisonTime -= Time.deltaTime;
                Wound(f, f.poison * Time.deltaTime);
                f.venom -= Time.deltaTime;
                if (f.venom <= 0f) { fx.vfx.Burst("venom", f.t.position, Color.white); f.venom = 0.2f; }
            }
        }
        Bury();
    }

    private void Bury()
    {
        for (int i = foes.Count - 1; i >= 0; i--)
        {
            var f = foes[i];
            if (f.hp > 0f) continue;
            earned += f.gold;
            if (IsDungeon(DungeonKind.Gear)) score++;
            if (f.poisonTime > 0f) SpreadPoison(f);
            fx.Death(f.t.position, f.reach * 1.8f, f.boss || f.reach > 0.7f ? new Color(0.62f, 0.62f, 0.68f) : new Color(1f, 0.55f, 0.15f));
            fx.Coins(f.t.position, f.boss ? 24 : 2, player);
            if (f.boss) { fx.Finale(f.t.position); fx.Shake(0.3f, 0.5f); fx.Flash(new Color(1f, 1f, 1f, 0.7f)); }
            if (popCooldown <= 0f) { audioSource.PlayOneShot(popClip); popCooldown = 0.05f; }
            f.puppet.Die();
            foes.RemoveAt(i);
        }
    }

    private void SpreadPoison(Body from)
    {
        fx.Ring(from.t.position, 1.6f, new Color(0.5f, 1f, 0.25f));
        foreach (var o in foes)
            if (o != from && o.hp > 0f && (o.t.position - from.t.position).magnitude <= 1.6f) { o.poison = from.poison; o.poisonTime = 3f; }
    }

    private void StepFoes()
    {
        for (int i = foes.Count - 1; i >= 0; i--)
        {
            var f = foes[i];
            f.slowTime -= Time.deltaTime;
            float speed = f.slowTime > 0f ? f.speed * (1f - f.slow) : f.speed;
            f.t.position += Vector3.down * (speed * Time.deltaTime);
            if (f.style == 1)
            {
                var p = f.t.position;
                p.x = Mathf.Clamp(p.x + Mathf.Cos(Time.time * 2.5f + f.phase) * 1.3f * Time.deltaTime, -halfW + 0.5f, halfW - 0.5f);
                f.t.position = p;
            }
            f.flash -= Time.deltaTime;
            f.sr.color = f.flash > 0f ? new Color(1f, 0.45f, 0.45f)
                : f.immune ? Color.white
                : f.slowTime > 0f ? new Color(0.55f, 0.8f, 1f)
                : f.poisonTime > 0f ? new Color(0.6f, 1f, 0.5f)
                : f.burnTime > 0f ? new Color(1f, 0.7f, 0.4f) : Color.white;
            if (f.t.position.y > player.position.y + (f.boss ? f.reach : 0f)) continue;

            life = f.boss ? 0 : life - 1;
            audioSource.PlayOneShot(hurtClip);
            fx.Shake(0.2f, 0.35f);
            fx.Flash(new Color(0.9f, 0.1f, 0.1f, 0.45f));
            hurtTime = 0.8f;
            chick.Hurt();
            fx.Feathers(player.position, 6);
            fx.Death(player.position + Vector3.up * 0.3f, 0.8f, Color.white);
            if (life <= 0 && !revived && dungeon == null && RewardReady)
            {
                hurtTime = 0f;
                hen.enabled = true;
                chick.down = true;
                GoTo(State.Revive);
                return;
            }
            f.puppet.Die();
            foes.RemoveAt(i);
            if (life > 0) continue;
            EndBattle(false);
            return;
        }
    }

    private void Banner(string text, float seconds)
    {
        bannerText = text;
        banner = seconds;
    }

    private void Pick(Build.Card card)
    {
        build.Pick(card);
        audioSource.PlayOneShot(pickClip);
        if (card.augment != null)
        {
            Warm(card.arm);
            Picked();
            Banner($"{card.arm.egg.Name} · {card.augment.Name}", 1.6f);
            fx.Sparkle(player.position, 0.6f + card.augment.Grade * 0.3f);
            return;
        }
        var choice = card.egg;
        Warm(choice);
        Warm(build.arms.Find(a => a.egg == choice));
        Picked();
        if (choice.FirstIngredientId == 0) return;
        Banner($"{choice.Name} 완성!", 1.6f);
        fx.Sky(player.position);
        fx.Flash(new Color(1f, 0.95f, 0.5f, 0.4f));
        chick.Jump();
    }

    private void Picked()
    {
        if (bonus) { bonus = false; GoTo(State.Battle); }
        else if (dungeon == null && (wave > 0 || --cardsLeft <= 0)) NextWave();
        else if (dungeon == null) ChooseEgg();
        else if (--cardsLeft > 0 && offer.Count > 0) ChooseEgg();
        else { cardsLeft = 0; GoTo(State.Battle); }
    }

    private static readonly string[] gradeNames = { "일반", "희귀", "전설" };

    private string CardLabel(Build.Card card)
    {
        if (card.augment != null) return $"{card.augment.Name}\n<size=75%>{gradeNames[card.augment.Grade - 1]} · {card.arm.egg.Name}</size>\n<size=75%>{card.augment.Description}</size>";
        var e = card.egg;
        if (e.FirstIngredientId != 0) return $"{e.Name}\n<size=80%><color=#FFF27A>조합!</color></size>\n<size=75%>{e.Description}</size>";
        int level = build.levels.TryGetValue(e.Id, out int have) ? have + 1 : 1;
        var ready = Data.Combos.Find(c => !build.fused.ContainsKey(c.Id) && (c.FirstIngredientId == e.Id && build.levels.ContainsKey(c.SecondIngredientId) || c.SecondIngredientId == e.Id && build.levels.ContainsKey(c.FirstIngredientId)));
        string hint = ready == null || have > 0 ? "" : $"\n<size=75%><color=#FFE14A>→ {ready.Name}</color></size>";
        return $"{e.Name}\n<size=80%>Lv.{level}</size>\n<size=75%>{e.Description}</size>{hint}";
    }

    private void DoubleGold()
    {
        Reward(() =>
        {
            save.gold += earned;
            earned *= 2;
            save.adDouble++;
            doubled = true;
            Economy.Store(save);
            Present();
        });
    }

    private void Revive()
    {
        Reward(() =>
        {
            revived = true;
            life = maxLife;
            chick.down = false;
            chick.Jump();
            fx.Sky(player.position);
            foreach (var f in foes) f.t.position += Vector3.up * halfH;
            GoTo(State.Battle);
        });
    }

    private bool Free => save.noAds || !Release.Monetized;
    private bool RewardReady => Free || Ads.RewardReady;

    private void Reward(System.Action give)
    {
        if (Free) give();
        else Ads.ShowReward(give);
    }

    private void SetBackdrop(string id)
    {
        fx.vfx.Air(id.Replace("Art/", ""));
        var sprite = Art.Get(id);
        backdrop.sprite = sprite;
        backdrop.color = Color.white;
        float scale = Mathf.Max(halfW * 2f / sprite.bounds.size.x, halfH * 2f / sprite.bounds.size.y) * 1.07f;
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private static readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();

    private static Color Hex(string hex)
    {
        if (!colors.TryGetValue(hex, out var color)) colors[hex] = color = ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        return color;
    }

    private void ApplyLeader()
    {
        var c = Data.Chickens.Find(x => x.Id == save.leaderId) ?? Data.Chickens[0];
        chick.Dress(c.ArtPath, 1.6f * Mathf.Min(c.Size, 1.25f));
    }

    private void Wander()
    {
        foreach (var w in walkers) w.Stroll(-halfW + 0.4f, halfW - 0.4f);
        if (!Input.GetMouseButtonDown(0) || OverUI()) return;
        Vector2 at = cam.ScreenToWorldPoint(Input.mousePosition);
        var near = chick;
        foreach (var w in walkers)
            if (((Vector2)w.transform.position - at).sqrMagnitude < ((Vector2)near.transform.position - at).sqrMagnitude) near = w;
        if (((Vector2)near.transform.position - at).magnitude > 0.8f) return;
        near.Jump(2);
        fx.Heart(near.transform.position);
        audioSource.PlayOneShot(popClip);
    }

    private static bool OverUI() => EventSystem.current != null
        && (Input.touchCount > 0 ? EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : EventSystem.current.IsPointerOverGameObject());

    private int PendingGold => Economy.OfflineGold(save.collectedAt, Economy.Now, Economy.IncomePerMinute(save));

    private void Collect()
    {
        if (state == State.Farm && PendingGold > 0) { fx.Coins(new Vector3(-halfW + 1f, -0.35f), 14, player); chick.Jump(); }
        save.gold += PendingGold;
        save.collectedAt = Economy.Now;
        Economy.Store(save);
    }

    private void Upgrade(int which)
    {
        int level = which == 0 ? save.house : which == 1 ? save.feeder : save.nest;
        if (level >= Economy.MaxLevel) return;
        if (save.gold < Economy.UpgradeCost(level)) { Poor(); return; }

        if (which == 2) Collect();
        save.gold -= Economy.UpgradeCost(level);
        if (which == 0) save.house++;
        else if (which == 1) save.feeder++;
        else save.nest++;
        Economy.Store(save);
        audioSource.PlayOneShot(pickClip);
        BuildFarm(true);
        var spot = which == 0 ? new Vector3(-halfW * 0.45f, 1.6f) : which == 1 ? new Vector3(halfW * 0.45f, 1.1f) : new Vector3(-halfW + 1f, -0.4f);
        fx.Dust(spot + Vector3.down * 0.4f, 1.2f);
        fx.Sparkle(spot, 0.9f);
        chick.Jump();
    }

    private void BindUI()
    {
        ui.title.start.Clicked += () => GoTo(save.intro ? State.Farm : State.Story);
        ui.title.login.Clicked += () => PlayGamesPlatform.Instance.ManuallyAuthenticate(OnSignIn);
        ui.title.privacy.Clicked += () => Application.OpenURL("https://sites.google.com/view/chickenhero");
        ui.title.consent.Clicked += Ads.ChangeConsent;

        var farm = ui.farm;
        farm.adGold.Clicked += WatchForGold;
        farm.bless.Clicked += () => Reward(() => { save.blessed = true; save.adBless++; Economy.Store(save); });
        farm.collect.Clicked += Collect;
        for (int i = 0; i < farm.upgrades.Length; i++)
        {
            int which = i;
            farm.upgrades[i].Clicked += () => Upgrade(which);
        }
        farm.previous.Clicked += () => selectedStage = Mathf.Max(1, selectedStage - 1);
        farm.next.Clicked += () => selectedStage = Mathf.Min(save.stage, selectedStage + 1);
        farm.sortie.Clicked += () =>
        {
            StartBattle();
            if (state != State.Farm) return;
            tab = 2;
            GoTo(State.Shop);
        };

        var shop = ui.shop;
        for (int i = 0; i < shop.tabs.Length; i++)
        {
            int index = i;
            shop.tabs[i].Clicked += () => tab = index;
        }
        foreach (var chicken in Data.Chickens)
        {
            var c = chicken;
            var cell = Instantiate(shop.cellPrefab, shop.chickenGrid);
            cell.Tint(UiColor.Vivid(Hex(c.ColorHex)));
            cell.Icon(Art.Get(c.ArtPath));
            cell.Clicked += () => PickChicken(c);
            chickenCells.Add(cell);
        }
        foreach (var decor in Data.Decors)
        {
            var d = decor;
            var cell = Instantiate(shop.cellPrefab, shop.decorGrid);
            cell.Icon(Art.Get(d.ArtPath));
            cell.Tint(UiColor.Idle);
            cell.Clicked += () => BuyDecor(d);
            decorCells.Add(cell);
        }
        foreach (var product in Data.Products)
        {
            var p = product;
            if (p.Consumable == 0) continue;
            var cell = Instantiate(shop.cellPrefab, shop.packGrid);
            cell.Icon(Art.Get(p.IconPath));
            cell.Tint(UiColor.Idle);
            cell.Clicked += () => { if (iap.Price(p.ProductId) == null) ui.toast.Show("스토어 준비 중"); else iap.Buy(p.ProductId); };
            packCells.Add(cell);
        }
        shop.packGrid.gameObject.SetActive(Release.Selling);
        shop.buyStamina.Clicked += BuyStamina;
        shop.adStamina.Clicked += () => Reward(() => { save.stamina += Data.Int(ConstantType.AdStaminaAmount); save.adStamina++; Economy.Store(save); });
        shop.adGold.Clicked += WatchForGold;
        shop.removeAds.Clicked += () => { if (save.mails.Contains(Economy.RemoveAds)) OpenMail(); else iap.Buy(Economy.RemoveAds); };
        foreach (var card in new[] { shop.buyStamina, shop.adStamina, shop.adGold }) card.Tint(UiColor.Idle);
        shop.removeAds.Tint(UiColor.Play);
        shop.removeAds.gameObject.SetActive(Release.Selling);
        shop.storeStatus.gameObject.SetActive(Release.Selling);
        BindLobby();

        ui.hud.pause.Clicked += () => GoTo(State.Paused);
    }

    private void Present()
    {
        bool battle = state == State.Battle || state == State.Cards || state == State.Paused || state == State.Revive;
        ui.title.gameObject.SetActive(state == State.Title);
        ui.farm.gameObject.SetActive(state == State.Farm);
        ui.shop.gameObject.SetActive(state == State.Shop);
        ui.hud.gameObject.SetActive(battle);
        PresentLobby();
        ui.popup.gameObject.SetActive(false);
        ui.cards.gameObject.SetActive(false);

        if (state == State.Cards)
        {
            var choices = new (string, System.Action)[offer.Count];
            for (int i = 0; i < offer.Count; i++)
            {
                var choice = offer[i];
                choices[i] = (CardLabel(choice), () => Pick(choice));
            }
            ui.cards.Show(bonus ? "상자 보너스!" : offer.Exists(c => c.augment != null) ? "하나 고르기" : "알 고르기", build.Summary(), choices);
            for (int i = 0; i < offer.Count; i++)
            {
                var shown = offer[i].egg ?? offer[i].arm.egg;
                bool combo = shown.FirstIngredientId != 0;
                ui.cards.Button(i).Icon(Art.Get(combo ? shown.IconPath : shown.SkillArt));
                ui.cards.Button(i).Tint(offer[i].augment != null ? UiColor.Grade[offer[i].augment.Grade - 1] : combo ? UiColor.Combo : UiColor.Idle);
            }
        }
        else if (state == State.Story)
            ui.popup.Show("번개 치던 그날 밤", "평범한 닭 치로는 번개를 맞고\n알을 쏘는 영웅이 되었다.\n\n여우, 뱀, 매, 곰, 악어,\n그리고 치킨집 사장까지...\n포식자들이 우리 닭을 너무 잡아먹는다!\n\n치로의 꼬꼬댁 반격이 시작된다.",
                ("반격 시작!", () => { save.intro = true; Economy.Store(save); GoTo(State.Farm); }));
        else if (state == State.Paused)
            ui.popup.Show("일시정지", "", ("계속", () => GoTo(State.Battle)), (dungeon != null ? "보상 받고 나가기" : "포기", () => EndBattle(false)));
        else if (state == State.Revive)
            ui.popup.Show("쓰러졌어요!", "", ($"{AdPic}부활", Revive), ("포기", () => EndBattle(false)));
        else if (state == State.Result && dungeon != null) ShowDungeonResult();
        else if (state == State.Result)
        {
            bool ending = won && stage == Economy.MaxStage;
            var st = Data.Stages[stage - 1];
            string heading = ending ? "농장을 지켜냈다!" : won ? $"{Economy.StageLabel(stage)} 클리어" : $"웨이브 {wave}";
            string line = won ? st.ClearLine : $"{st.BossName}: \"{st.Taunt}\"";
            string body = $"{line}\n\n{Pic("gold")}+{earned:N0}{(doubled ? " x2" : "")}{loot}" + (ending && !Economy.AllCollected(save) ? "\n닭을 모두 모아 보세요" : "")
                + (!won && Economy.Comeback(save, stage) > 0f ? $"\n다음 판 적 체력 -{Mathf.RoundToInt(Economy.Comeback(save, stage) * 100f)}%" : "");
            Economy.NewDay(save);
            bool canDouble = !doubled && earned > 0 && save.adDouble < Data.Int(ConstantType.AdDoubleDaily) && RewardReady;
            if (canDouble) ui.popup.Show(heading, body, ($"{AdPic}{Pic("gold")}x2", DoubleGold), ("로비로", () => GoTo(State.Farm)));
            else ui.popup.Show(heading, body, ("로비로", () => GoTo(State.Farm)));
        }
        else if (state == State.Ending)
            ui.popup.Show("농장 완성!", $"닭 {Data.Chickens.Count}마리를 모두 모았어요\n끝까지 플레이해 줘서 고마워요", ("농장 구경하기", () => GoTo(State.Farm)));
        Refresh();
    }

    private void AnimateUI()
    {
        if (ui.nav.gameObject.activeSelf)
        {
            ui.top.Gold(save.gold);
            ui.nav.Select(System.Array.IndexOf(tabStates, state));
        }
        if (state == State.Hero)
        {
            float breath = Mathf.Sin(Time.unscaledTime * 3f) * 0.02f;
            ui.hero.portrait.rectTransform.localScale = new Vector3(1f + breath, 1f - breath, 1f);
            ui.hero.portrait.sprite = hen.sprite;
        }
        if (!ui.hud.gameObject.activeSelf) return;
        ui.hud.Hearts(Mathf.Max(0, life), IsDungeon(DungeonKind.Gold) ? 0 : maxLife);
        Body boss = null;
        foreach (var f in foes)
            if (f.boss && !f.immune) boss = f;
        ui.hud.bossBar.SetActive(boss != null);
        for (int i = 0; i < ui.hud.skills.Length; i++)
        {
            var arm = i < build.arms.Count ? build.arms[i] : null;
            ui.hud.skills[i].gameObject.SetActive(arm != null);
            if (arm == null) continue;
            ui.hud.skills[i].sprite = ui.hud.covers[i].sprite = Art.Get(arm.egg.FirstIngredientId == 0 ? arm.egg.SkillArt : arm.egg.IconPath);
            ui.hud.covers[i].fillAmount = Mathf.Clamp01(arm.wait / arm.Cooldown);
        }
        if (boss != null) ui.hud.bossFill.fillAmount = Mathf.Clamp01(boss.hp / boss.maxHp);
    }

    private void Refresh()
    {
        RefreshNav();
        if (state == State.Title)
        {
            ui.title.subtitle.text = Economy.AllCollected(save) ? "농장 완성! - 끝 -" : save.cleared ? "포식자를 물리친 전설의 닭" : "번개 맞고 영웅이 된 닭 한 마리";
            ui.title.start.Set("시작하기");
            ui.title.welcome.text = playerName != null ? $"{playerName}님 환영해요" : "";
            ui.title.login.gameObject.SetActive(playerName == null && !Application.isEditor);
            ui.title.consent.gameObject.SetActive(Ads.ConsentChangeable);
        }
        else if (state == State.Farm) RefreshFarm();
        else if (state == State.Shop) RefreshShop();
        else if (state == State.Hero) RefreshHero();
        else if (state == State.Dungeon) RefreshDungeons();
        else if (ui.hud.gameObject.activeSelf)
        {
            ui.hud.info.text = banner > 0f ? $"<size=60%>{bannerText}</size>" : dungeon != null ? DungeonLine() : $"웨이브 {Mathf.Max(1, wave)}/{Data.Stages[stage - 1].Waves}";
            ui.hud.plate.sizeDelta = new Vector2(ui.hud.info.preferredWidth + 90f, ui.hud.info.preferredHeight + 26f);
            ui.hud.pause.gameObject.SetActive(state == State.Battle);
        }
    }

    private string StaminaLine()
    {
        int max = Data.Int(ConstantType.StaminaMax);
        long wait = Data.Int(ConstantType.StaminaRegenSeconds) - (Economy.Now - save.staminaAt);
        string timer = save.stamina < max ? $" {wait / 60}:{wait % 60:00}" : "";
        return $"{save.stamina}/{max}<size=75%>{timer}</size>";
    }

    private static string Pic(string id) => $"<sprite name=\"{id}\">";
    private static string Gem(Data.Core core) => $"<sprite name=\"gem\" color={core.ColorHex}>";
    private string AdPic => Free ? "" : Pic("ad") + " ";

    private int AdGoldAmount => Economy.AdGold(save);

    private void WatchForGold()
    {
        int amount = AdGoldAmount;
        Reward(() => { save.gold += amount; save.adGold++; Economy.Store(save); });
    }

    private void RefreshAdGold(LabelButton target)
    {
        Economy.NewDay(save);
        int left = Data.Int(ConstantType.AdGoldDaily) - save.adGold;
        target.Set($"{AdPic}{(target == ui.farm.adGold && !Free ? "\n" : "")}{Pic("gold")}+{AdGoldAmount:N0}", left > 0 && RewardReady);
    }

    private void RefreshFarm()
    {
        var farm = ui.farm;
        RefreshAdGold(farm.adGold);
        Economy.NewDay(save);
        int blessLeft = Data.Int(ConstantType.AdBlessDaily) - save.adBless;
        string bless = $"{Pic("gear_beak")}+{Mathf.RoundToInt(Data.Const(ConstantType.BlessDamage) * 100)}%";
        if (save.noAds) farm.bless.Set(bless, false);
        else if (save.blessed) farm.bless.Set(bless + " OK", false);
        else farm.bless.Set(Free ? bless : $"{AdPic}\n{bless}", blessLeft > 0 && RewardReady);
        int pending = PendingGold;
        farm.collect.Set($"{Pic("eggs")}\n+{pending:N0}", pending > 0);
        farm.collect.gameObject.SetActive(pending > 0);

        var names = new[] { "공격", "연사", "수입" };
        var levels = new[] { save.house, save.feeder, save.nest };
        for (int i = 0; i < farm.upgrades.Length; i++)
        {
            bool max = levels[i] >= Economy.MaxLevel;
            int cost = Economy.UpgradeCost(levels[i]);
            farm.upgrades[i].Set($"{names[i]} <size=80%>Lv.{levels[i]}</size>");
            farm.upgrades[i].Price(max ? "MAX" : $"{Pic("gold")}{cost:N0}", !max && save.gold >= cost ? UiColor.Spend : UiColor.Off);
        }

        farm.previous.Set("<", selectedStage > 1);
        farm.previous.gameObject.SetActive(selectedStage > 1);
        farm.next.Set(">", selectedStage < save.stage);
        farm.next.gameObject.SetActive(selectedStage < save.stage);
        var st = Data.Stages[selectedStage - 1];
        farm.stage.text = $"<size=65%>스테이지 {Economy.StageLabel(selectedStage)}</size>\n{st.Name}";
        farm.boss.sprite = Art.Get(st.BossArt);
        int battle = Data.Int(ConstantType.StaminaPerBattle);
        farm.sortie.Set(save.stamina >= battle ? $"출격!\n<size=60%>{Pic("energy")}{battle}</size>" : $"{Pic("energy")} 충전");
    }

    private void RefreshShop()
    {
        var shop = ui.shop;
        var tabNames = new[] { "닭", "꾸미기", "충전" };
        for (int i = 0; i < shop.tabs.Length; i++)
        {
            shop.tabs[i].Set(tabNames[i]);
            shop.tabs[i].Tint(tab == i ? UiColor.Play : UiColor.Idle);
            shop.pages[i].SetActive(tab == i);
        }

        for (int i = 0; i < chickenCells.Count; i++)
        {
            var c = Data.Chickens[i];
            bool owned = save.chickenIds.Contains(c.Id), leader = save.leaderId == c.Id;
            chickenCells[i].Set($"{c.Name}{(c.Income > 0 ? $"\n<size=75%>{Pic("gold")}+{c.Income}/분</size>" : "")}");
            chickenCells[i].Price(leader ? "출전 중" : owned ? "출전" : $"{Pic("gold")}{c.Price:N0}", leader ? UiColor.Play : owned ? UiColor.Neutral : save.gold >= c.Price ? UiColor.Spend : UiColor.Off);
        }
        for (int i = 0; i < decorCells.Count; i++)
        {
            var d = Data.Decors[i];
            bool owned = save.decorIds.Contains(d.Id);
            decorCells[i].Set(d.Name);
            decorCells[i].Price(owned ? "완료" : $"{Pic("gold")}{d.Price:N0}", !owned && save.gold >= d.Price ? UiColor.Spend : UiColor.Off);
        }

        shop.buyStamina.Set($"+{Data.Int(ConstantType.StaminaGoldAmount)}");
        shop.buyStamina.Price($"{Pic("gold")}{Data.Int(ConstantType.StaminaGoldCost):N0}", save.gold >= Data.Int(ConstantType.StaminaGoldCost) ? UiColor.Spend : UiColor.Off);
        Economy.NewDay(save);
        int left = Data.Int(ConstantType.AdStaminaDaily) - save.adStamina;
        bool ready = RewardReady;
        shop.adStamina.Set($"+{Data.Int(ConstantType.AdStaminaAmount)}", left > 0 && ready);
        shop.adStamina.Price($"{AdPic}{left}/{Data.Int(ConstantType.AdStaminaDaily)}", left > 0 && ready ? UiColor.Ad : UiColor.Off);
        int goldLeft = Data.Int(ConstantType.AdGoldDaily) - save.adGold;
        shop.adGold.Set($"+{AdGoldAmount:N0}", goldLeft > 0 && ready);
        shop.adGold.Price($"{AdPic}{goldLeft}/{Data.Int(ConstantType.AdGoldDaily)}", goldLeft > 0 && ready ? UiColor.Ad : UiColor.Off);
        if (!Release.Selling) return;
        var packs = Data.Products.FindAll(p => p.Consumable == 1);
        for (int i = 0; i < packCells.Count; i++)
        {
            string cost = iap.Price(packs[i].ProductId);
            packCells[i].Set($"{packs[i].Name}\n<size=75%>{ProductLine(packs[i])}</size>");
            packCells[i].Price(cost ?? "준비 중", cost != null ? UiColor.Play : UiColor.Off);
        }
        string price = iap.Price(Economy.RemoveAds), bless = $"{Pic("gear_beak")}+{Mathf.RoundToInt(Data.Const(ConstantType.BlessDamage) * 100)}%";
        bool mail = save.mails.Contains(Economy.RemoveAds);
        shop.removeAds.Set(save.noAds ? "광고 제거 완료" : mail ? "우편함에서 받기" : $"광고 제거 + 매 판 {bless}\n{price ?? "스토어 준비 중"}", !save.noAds && (mail || price != null));
        shop.storeStatus.text = save.noAds || mail ? "" : iap.Status;
    }

    private void PickChicken(Data.Chicken c)
    {
        if (save.chickenIds.Contains(c.Id))
        {
            save.leaderId = c.Id;
            ApplyLeader();
        }
        else
        {
            Collect();
            if (!Economy.Pay(save, c.Price)) { Poor(); return; }
            save.chickenIds.Add(c.Id);
            if (Economy.AllCollected(save)) GoTo(State.Ending);
        }
        Economy.Store(save);
        audioSource.PlayOneShot(pickClip);
    }

    private void BuyDecor(Data.Decor d)
    {
        if (save.decorIds.Contains(d.Id)) return;
        if (!Economy.Pay(save, d.Price)) { Poor(); return; }
        save.decorIds.Add(d.Id);
        Economy.Store(save);
        audioSource.PlayOneShot(pickClip);
    }

    private void Poor() => ui.toast.Show("골드가 부족해요");

    private void BuyStamina()
    {
        if (!Economy.Pay(save, Data.Int(ConstantType.StaminaGoldCost))) { Poor(); return; }
        save.stamina += Data.Int(ConstantType.StaminaGoldAmount);
        Economy.Store(save);
    }

    private void OnDestroy() => Time.timeScale = 1f;
}
