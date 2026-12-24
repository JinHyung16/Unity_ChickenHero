using System.Collections.Generic;
using UnityEngine;

public partial class ChickenGame
{
    private static readonly State[] tabStates = { State.Shop, State.Hero, State.Farm, State.Dungeon };

    private Data.Dungeon dungeon;
    private float score, clock, critical, criticalDamage, bossDamage;
    private int cardsLeft, tier, slot;
    private string loot = "";

    private static bool Menu(State s) => s == State.Shop || s == State.Hero || s == State.Dungeon;
    private bool IsDungeon(DungeonKind kind) => dungeon != null && dungeon.Kind == kinds[(int)kind];
    private static readonly string[] kinds = System.Enum.GetNames(typeof(DungeonKind));
    private int DungeonIndex => Data.Dungeons.IndexOf(dungeon);

    private static int Weekday => (int)System.DateTime.Now.DayOfWeek;

    private void BindLobby()
    {
        for (int i = 0; i < ui.nav.tabs.Length; i++)
        {
            int index = i;
            ui.nav.tabs[i].Clicked += () =>
            {
                if (index >= tabStates.Length) ui.toast.Show("준비 중");
                else if (state != tabStates[index]) GoTo(tabStates[index]);
            };
        }

        ui.top.mail.Clicked += OpenMail;
        ui.top.settings.Clicked += OpenSettings;
        ui.top.mail.gameObject.SetActive(Release.Selling);
        ui.top.settings.gameObject.SetActive(Release.Selling);
        ui.top.plus.Clicked += () => { tab = 2; GoTo(State.Shop); };

        var hero = ui.hero;
        for (int i = 0; i < hero.slots.Length; i++)
        {
            int index = i;
            hero.slots[i].Icon(Art.Get(Data.Equipments[i].IconPath));
            hero.slots[i].Clicked += () => slot = index;
        }
        hero.upgrade.Clicked += () => Improve(Gear.Upgrade(save, slot) ? 1 : 0);
        hero.upgradeAll.Clicked += () => Improve(Gear.UpgradeAll(save));
        hero.merge.Clicked += () => Improve(Gear.MergeAll(save));

        for (int i = 0; i < ui.dungeon.cards.Length; i++)
        {
            int index = i;
            ui.dungeon.cards[i].Clicked += () => OpenDungeon(index);
        }
    }

    private void DeliverProduct(string product, string order)
    {
        if (!Economy.Deliver(save, product, order)) return;
        Economy.Store(save);
        ui.toast.Show("우편 도착!");
    }

    private void OpenMail()
    {
        const string Notice = "<size=75%>상품이 없다면 설정 > 구매 복원</size>\n\n";
        (string, System.Action) close = ("닫기", Present);
        if (save.mails.Count == 0) ui.popup.Show("우편함", Notice + "비어 있어요", close);
        else ui.popup.Show("우편함", Notice + string.Join("\n", save.mails.ConvertAll(mail => { var p = Economy.Product(mail); return $"{p.Name}  <size=85%>{ProductLine(p)}</size>"; })), ("받기", ClaimMail), close);
    }

    private string ProductLine(Data.Product p) => string.Format(p.Description, $"{p.GoldTimes * Economy.AdGold(save):N0}");

    private void ClaimMail()
    {
        Economy.Claim(save);
        Economy.Store(save);
        audioSource.PlayOneShot(pickClip);
        ui.toast.Show("받았어요!");
        Present();
    }

    private void OpenSettings() => ui.popup.Show("설정", "", ("구매 복원", RestorePurchases), ("닫기", Present));

    private void RestorePurchases()
    {
        Present();
        ui.toast.Show("확인 중...");
        iap.Restore(answered => ui.toast.Show(
            !answered ? "스토어 연결 실패"
            : save.mails.Count > 0 ? "우편 도착!"
            : save.noAds ? "이미 받았어요"
            : "복원할 상품이 없어요"));
    }

    private void Improve(int count)
    {
        if (count == 0) return;
        Economy.Store(save);
        audioSource.PlayOneShot(pickClip);
    }

    private void PresentLobby()
    {
        ui.hero.gameObject.SetActive(state == State.Hero);
        ui.dungeon.gameObject.SetActive(state == State.Dungeon);
        ui.nav.gameObject.SetActive(state == State.Farm || Menu(state));
        ui.top.gameObject.SetActive(state == State.Farm || Menu(state));
        if (state == State.Hero)
        {
            ui.hero.portrait.sprite = hen.sprite;
            ui.hero.heroName.text = (Data.Chickens.Find(c => c.Id == save.leaderId) ?? Data.Chickens[0]).Name;
        }
    }

    private static readonly string[] tabNames = { "상점", "영웅", "로비", "던전", "길드" };

    private void RefreshNav()
    {
        if (!ui.nav.gameObject.activeSelf) return;
        ui.top.stamina.text = StaminaLine();
        ui.top.mail.Dot(save.mails.Count > 0);
        bool gear = Gear.MergeAll(save, true) > 0;
        for (int i = 0; i < Data.Equipments.Count; i++) gear |= Gear.CanUpgrade(save, i);
        bool keys = false;
        for (int i = 0; i < Data.Dungeons.Count; i++) keys |= Gear.Unlocked(save, i) && Gear.Keys(save, i) > 0;
        for (int i = 0; i < ui.nav.tabs.Length; i++)
        {
            bool locked = i >= tabStates.Length;
            ui.nav.tabs[i].Set(tabNames[i]);
            ui.nav.tabs[i].Tint(locked ? UiColor.Off : state == tabStates[i] ? UiColor.Play : UiColor.Idle);
            ui.nav.tabs[i].Dot(i == 1 && gear || i == 3 && keys);
        }
    }

    private void RefreshHero()
    {
        var hero = ui.hero;
        for (int i = 0; i < hero.slots.Length; i++)
        {
            int grade = Gear.CoreGrade(save, i);
            hero.slots[i].Set($"Lv.{save.gearLevels[i]}");
            hero.slots[i].Tint(grade > 0 ? UiColor.Vivid(Hex(Data.Cores[grade - 1].ColorHex)) : UiColor.Idle);
            hero.slots[i].Dot(Gear.CanUpgrade(save, i));
        }
        float attack = Economy.Damage(save.house) * (1f + Gear.Stat(save, GearStat.Attack));
        float rate = (1f + Gear.Stat(save, GearStat.Speed)) / Economy.FireInterval(save.feeder);
        hero.stats.text = $"{Pic("gear_beak")}{attack:0.#}<pos=36%>{Pic("gear_heart")}{3 + Mathf.FloorToInt(Gear.Stat(save, GearStat.Life) + 0.001f)}<pos=68%>{Pic("gear_goggles")}{(Gear.BaseCritical + Gear.Stat(save, GearStat.Critical)) * 100f:0.#}%\n"
            + $"{Pic("gear_cape")}{rate:0.0}/초<pos=36%>{Pic("gear_tail")}{(Gear.BaseCriticalDamage + Gear.Stat(save, GearStat.CriticalDamage)) * 100f:0}%<pos=68%>{Pic("gear_shell")}+{Gear.Stat(save, GearStat.BossDamage) * 100f:0}%";

        var part = Data.Equipments[slot];
        int level = save.gearLevels[slot], core = Gear.CoreGrade(save, slot);
        bool max = Gear.IsMax(save, slot);
        string now = Gear.Show(slot, Gear.Value(save, slot, level));
        string next = max ? "" : $" → <color=#7CFF6B>{Gear.Show(slot, Gear.Value(save, slot, level + 1))}</color>";
        var owned = new List<string>();
        foreach (var c in Data.Cores)
            if (Gear.CoreCount(save, slot, c.Id) > 0) owned.Add($"{Gem(c)}{Gear.CoreCount(save, slot, c.Id)}");
        string coreLine = core == 0 ? "" : $"{Data.Cores[core - 1].Name} 코어 +{Data.Cores[core - 1].Bonus * 100f:0}%   {string.Join(" ", owned)}";
        hero.detailIcon.sprite = Art.Get(part.IconPath);
        hero.detail.text = $"{part.Name} Lv.{level}\n{part.StatName} {now}{next}\n<size=75%>{coreLine}</size>";
        hero.upgrade.Set(max ? "MAX" : $"강화\n<size=80%>{Pic("ticket")}{save.tickets[slot]}/{Gear.TicketCost(slot, level)}   {Pic("gold")}{Gear.GoldCost(slot, level):N0}</size>", Gear.CanUpgrade(save, slot));
        bool any = false;
        for (int i = 0; i < Data.Equipments.Count; i++) any |= Gear.CanUpgrade(save, i);
        hero.upgradeAll.Set("모두 강화", any);
        hero.merge.Set($"{Pic("gem")}3 → {Gem(Data.Cores[1])}1", Gear.MergeAll(save, true) > 0);
    }

    private void RefreshDungeons()
    {
        for (int i = 0; i < ui.dungeon.cards.Length; i++)
        {
            var d = Data.Dungeons[i];
            bool open = Gear.Unlocked(save, i);
            var card = ui.dungeon.cards[i];
            card.Icon(open ? Art.Get(d.IconPath) : Art.Get("ui_lock"));
            card.Tint(open ? UiColor.Vivid(Hex(d.TintHex)) : UiColor.Off);
            card.Dot(open && Gear.Keys(save, i) > 0);
            card.Price(open ? $"{Pic("key")}{Gear.Keys(save, i)}/{d.DailyKeys}" : "잠김", open && Gear.Keys(save, i) > 0 ? UiColor.Spend : UiColor.Off);
            card.Set(open
                ? $"{d.Name}\n<size=80%>{RewardPic(d)}   {Pic("trophy")}{save.bestTiers[i]}</size>"
                : $"{d.Name}\n<size=80%>스테이지 {Economy.StageLabel(d.UnlockStage - 1)} 클리어</size>");
        }
    }

    private static string RewardPic(Data.Dungeon d)
    {
        var part = d.Kind == nameof(DungeonKind.Gear) ? Data.Equipments.Find(e => e.Weekday == Weekday) : null;
        return KindPic(d) + (part == null ? "" : PartPic(part));
    }

    private static string KindPic(Data.Dungeon d) => Pic(d.Kind == nameof(DungeonKind.Gold) ? "gold" : d.Kind == nameof(DungeonKind.Core) ? "gem" : "ticket");
    private static string PartPic(Data.Equipment part) => Pic(part.IconPath.Substring("Art/".Length));

    private void OpenDungeon(int index)
    {
        var d = Data.Dungeons[index];
        if (!Gear.Unlocked(save, index)) { ui.toast.Show($"스테이지 {Economy.StageLabel(d.UnlockStage - 1)} 클리어 필요"); return; }
        int best = save.bestTiers[index], keys = Gear.Keys(save, index);
        string body = $"{d.Description}\n\n{Pic("key")}{keys}{(best > 0 ? $"   {Pic("trophy")}{best}" : "")}";
        (string, System.Action) close = ("닫기", Present);
        if (keys > 0 && best > 0) ui.popup.Show(d.Name, body, ("도전", () => StartDungeon(index)), ($"소탕 {KindPic(d)}{Gear.Reward(d, best):N0}", () => Sweep(index)), close);
        else if (keys > 0) ui.popup.Show(d.Name, body, ("도전", () => StartDungeon(index)), close);
        else if (save.adKeys[index] < d.AdKeys && RewardReady)
            ui.popup.Show(d.Name, body, ($"{AdPic}{Pic("key")}+1", () => Reward(() => { save.adKeys[index]++; Economy.Store(save); if (state == State.Dungeon) OpenDungeon(index); })), close);
        else ui.popup.Show(d.Name, body + "\n내일 충전돼요", close);
    }

    private void StartDungeon(int index)
    {
        if (Gear.Keys(save, index) <= 0) return;
        save.keysUsed[index]++;
        Economy.Store(save);
        dungeon = Data.Dungeons[index];
        blessed = save.noAds;
        stage = save.stage;
        score = clock = 0f;
        tier = 0;
        ResetBattle();
        spawnTimer = 1f;
        cardsLeft = dungeon.StartCards;
        if (!IsDungeon(DungeonKind.Gear)) SpawnImmune();
        ChooseEgg();
    }

    private void SpawnImmune()
    {
        string art = IsDungeon(DungeonKind.Gold) ? dungeon.IconPath : Data.Stages[(Weekday + 1) * Economy.StagesPerChapter - 1].BossArt;
        var puppet = MakeFoe(art, 3.2f, new Vector3(0f, halfH - 3.2f), 0, true);
        puppet.gait = Puppet.Gait.Stand;
        foes.Add(new Body { t = puppet.transform, sr = puppet.sr, puppet = puppet, hp = 1f, maxHp = 1f, boss = true, immune = true, reach = 1.5f });
    }

    private void StepDungeon()
    {
        if (state != State.Battle) return;
        clock += Time.deltaTime;
        if (clock >= dungeon.Seconds) { EndDungeon(); return; }
        if (!IsDungeon(DungeonKind.Gold)) SpawnEndless();

        int reached = Gear.Tier(dungeon, score);
        if (reached == tier) return;
        cardsLeft = reached - tier;
        tier = reached;
        fx.Coins(player.position + Vector3.up, 12);
        fx.Sparkle(player.position, 1.2f, 8);
        chick.Jump();
        fx.Flash(new Color(1f, 0.95f, 0.5f, 0.35f));
        ChooseEgg();
    }

    private void SpawnEndless()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = Mathf.Max(0.3f, 1.1f - clock * 0.01f);
        bool gear = IsDungeon(DungeonKind.Gear);
        float height = gear ? Random.Range(0.9f, 1.3f) : 1f;
        var puppet = MakeFoe(gear ? dungeon.IconPath : Data.Stages[Random.Range(0, save.stage)].MinionArt, height, new Vector3(Random.Range(-halfW + 0.6f, halfW - 0.6f), halfH + 0.6f), 1, false);
        float hp = Data.Const(ConstantType.EnemyHp) * Mathf.Pow(2f, clock / dungeon.HealthDoubleSeconds);
        foes.Add(new Body { t = puppet.transform, sr = puppet.sr, puppet = puppet, hp = hp, maxHp = hp, speed = Mathf.Min(3f, 1.3f + clock * 0.01f), reach = height * 0.55f });
    }

    private string DungeonLine()
    {
        string left = $"{Mathf.CeilToInt(Mathf.Max(0f, dungeon.Seconds - clock))}초";
        string next = tier >= dungeon.MaxTier ? "최고 단계!" : $"다음 {Mathf.CeilToInt(Gear.Threshold(dungeon, tier + 1) - score):N0}";
        return $"{tier}단계 · {left}\n<size=60%>{next}</size>";
    }

    private void EndDungeon()
    {
        tier = Gear.Tier(dungeon, score);
        won = tier > save.bestTiers[DungeonIndex];
        save.bestTiers[DungeonIndex] = Mathf.Max(tier, save.bestTiers[DungeonIndex]);
        Grant();
    }

    private void Sweep(int index)
    {
        if (Gear.Keys(save, index) <= 0 || save.bestTiers[index] <= 0) return;
        save.keysUsed[index]++;
        dungeon = Data.Dungeons[index];
        tier = save.bestTiers[index];
        won = false;
        Grant();
    }

    private void Grant()
    {
        int amount = Gear.Reward(dungeon, tier);
        var got = new int[Data.Equipments.Count];
        if (amount == 0) loot = "\n1단계부터 보상이 나와요";
        else if (IsDungeon(DungeonKind.Gold)) { save.gold += amount; loot = $"\n{Pic("gold")}+{amount:N0}"; }
        else if (IsDungeon(DungeonKind.Gear)) { Gear.GiveTickets(save, amount, Weekday, got); loot = Listed(Pic("ticket"), got); }
        else
        {
            int grade = Gear.RewardGrade(tier);
            for (int i = 0; i < amount; i++) { int part = Random.Range(0, got.Length); Gear.AddCore(save, part, grade); got[part]++; }
            loot = Listed(Gem(Data.Cores[grade - 1]), got);
        }
        Economy.Store(save);
        ClearBattle();
        GoTo(State.Result);
    }

    private static string Listed(string what, int[] got)
    {
        var lines = new List<string>();
        for (int i = 0; i < got.Length; i++)
            if (got[i] > 0) lines.Add($"{PartPic(Data.Equipments[i])}{got[i]}");
        return $"\n{what} {string.Join(" ", lines)}";
    }

    private string StageLoot(Data.StageReward reward)
    {
        var got = new int[Data.Equipments.Count];
        Gear.GiveTickets(save, reward.Tickets, 0, got);
        string text = Listed(Pic("ticket"), got);
        if (Random.value < reward.CoreChance)
        {
            int part = Random.Range(0, got.Length);
            Gear.AddCore(save, part, reward.CoreGrade);
            text += $"\n{Gem(Data.Cores[reward.CoreGrade - 1])} {PartPic(Data.Equipments[part])}1";
        }
        return text;
    }

    private void ShowDungeonResult()
    {
        int index = DungeonIndex;
        string body = $"{tier}단계{(won ? "  새 기록!" : "")}{loot}";
        System.Action leave = () => GoTo(State.Dungeon);
        if (Gear.Keys(save, index) > 0) ui.popup.Show(dungeon.Name, body, ($"다시  {Pic("key")}{Gear.Keys(save, index)}", () => StartDungeon(index)), ("나가기", leave));
        else ui.popup.Show(dungeon.Name, body, ("나가기", leave));
    }
}
