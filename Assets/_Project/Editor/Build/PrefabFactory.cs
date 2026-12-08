using UnityEditor;
using UnityEngine;
using static BuildKit;

public class PrefabSet
{
    public GameObject jumpDust, beamFx, waterBolt;
    public GameObject player, bomb, waterBomb, explosion, splash, slime, worm, mushroom, goblin, waterBoss, bubble, wave,
        coin, potion, vase, chest, checkpoint;
    public GameObject fly, earthBoss, rock, arrow, dust, shock, rockBreak;
    public GameObject orangeFly, bomber, enemyBomb, windBlade, feather, windBoss;
    public GameObject emberFx, firePatch, emberSlime, armoredGoblin, fireSpark, fireWave, fireBoss;
    public GameObject darkBolt, darkThorn, sourceBoss, corePulseFx;
}

public static class PrefabFactory
{
    public static PrefabSet BuildAll()
    {
        var p = new PrefabSet();
        p.splash = Splash();
        p.explosion = Explosion();
        p.bomb = Bomb("Bomb", Color.white, HitSource.Sword, p.explosion);
        p.waterBomb = Bomb("WaterBomb", new Color(0.55f, 0.85f, 1f), HitSource.Water, p.explosion);
        p.bubble = Bubble(p.splash);
        p.wave = Wave();
        p.coin = Coin();
        p.potion = Potion();
        p.jumpDust = JumpDust();
        p.beamFx = BeamFx();
        p.waterBolt = WaterBolt(p.splash);
        p.player = Player(p.bomb, p.waterBomb, p.jumpDust);
        p.slime = Slime();
        p.worm = Worm();
        p.mushroom = Mushroom();
        p.goblin = Goblin();
        p.waterBoss = WaterGuardian(p.bubble, p.wave);
        p.vase = Vase(p.potion, p.coin);
        p.chest = Chest(p.potion, p.coin);
        p.checkpoint = CheckpointPrefab();
        AssetDatabase.SaveAssets();
        return p;
    }

    public static PrefabSet LoadExistingPlusLevel2()
    {
        GameObject L(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab");
        var p = new PrefabSet
        {
            splash = L("WaterSplashFx"), explosion = L("ExplosionFx"), bomb = L("Bomb"), waterBomb = L("WaterBomb"),
            bubble = L("BossBubble"), wave = L("BossWave"), coin = L("Coin"), potion = L("Potion"), jumpDust = L("JumpDust"),
            beamFx = L("TeleportBeamFx"), waterBolt = L("WaterBolt"), player = L("Player"), slime = L("Slime"), worm = L("Worm"),
            mushroom = L("Mushroom"), goblin = L("Goblin"), waterBoss = L("WaterGuardian"), vase = L("Vase"), chest = L("Chest"),
            checkpoint = L("Checkpoint"),
        };
        if (p.player == null || p.chest == null || p.coin == null) p = BuildAll();
        FxForge.EnsureAll();
        p.dust = DustFx();
        p.rockBreak = RockBreakFx();
        p.arrow = Arrow(p.dust);
        p.rock = Rock(p.rockBreak);
        p.shock = Shock();
        p.fly = Fly();
        p.earthBoss = EarthGuardian(p.rock, p.shock, p.dust);
        AssetDatabase.SaveAssets();
        return p;
    }

    public static PrefabSet LoadExistingPlusLevel3()
    {
        GameObject L(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab");
        PrefabSet p;
        if (L("EarthGuardian") == null || L("Fly") == null || L("Player") == null) p = LoadExistingPlusLevel2();
        else
            p = new PrefabSet
            {
                splash = L("WaterSplashFx"), explosion = L("ExplosionFx"), bomb = L("Bomb"), waterBomb = L("WaterBomb"),
                bubble = L("BossBubble"), wave = L("BossWave"), coin = L("Coin"), potion = L("Potion"), jumpDust = L("JumpDust"),
                beamFx = L("TeleportBeamFx"), waterBolt = L("WaterBolt"), player = L("Player"), slime = L("Slime"), worm = L("Worm"),
                mushroom = L("Mushroom"), goblin = L("Goblin"), waterBoss = L("WaterGuardian"), vase = L("Vase"), chest = L("Chest"),
                checkpoint = L("Checkpoint"), dust = L("DustFx"), rockBreak = L("RockBreakFx"), arrow = L("Arrow"), rock = L("BossRock"),
                shock = L("BossShock"), fly = L("Fly"), earthBoss = L("EarthGuardian"),
            };
        FxForge.EnsureAll();
        p.enemyBomb = EnemyBombPrefab(p.explosion);
        p.orangeFly = OrangeFly();
        p.bomber = BomberGoblin(p.enemyBomb);
        p.windBlade = WindBlade();
        p.feather = Feather();
        p.windBoss = WindGuardian(p.windBlade, p.feather, p.orangeFly);
        AssetDatabase.SaveAssets();
        return p;
    }

    public static PrefabSet LoadExistingPlusLevel4()
    {
        GameObject L(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab");
        PrefabSet p;
        if (L("WindGuardian") == null || L("BomberGoblin") == null || L("OrangeFly") == null) p = LoadExistingPlusLevel3();
        else
            p = new PrefabSet
            {
                splash = L("WaterSplashFx"), explosion = L("ExplosionFx"), bomb = L("Bomb"), waterBomb = L("WaterBomb"),
                bubble = L("BossBubble"), wave = L("BossWave"), coin = L("Coin"), potion = L("Potion"), jumpDust = L("JumpDust"),
                beamFx = L("TeleportBeamFx"), waterBolt = L("WaterBolt"), player = L("Player"), slime = L("Slime"), worm = L("Worm"),
                mushroom = L("Mushroom"), goblin = L("Goblin"), waterBoss = L("WaterGuardian"), vase = L("Vase"), chest = L("Chest"),
                checkpoint = L("Checkpoint"), dust = L("DustFx"), rockBreak = L("RockBreakFx"), arrow = L("Arrow"), rock = L("BossRock"),
                shock = L("BossShock"), fly = L("Fly"), earthBoss = L("EarthGuardian"),
                orangeFly = L("OrangeFly"), bomber = L("BomberGoblin"), enemyBomb = L("EnemyBomb"), windBlade = L("WindBlade"),
                feather = L("BossFeather"), windBoss = L("WindGuardian"),
            };
        FxForge.EnsureAll();
        p.emberFx = FxPrefab("EmberFx", "FX/Fire/EmberBurst_", 0.5f, 16f, 0.6f);
        p.firePatch = FirePatch();
        p.emberSlime = EmberSlime(p.firePatch);
        p.armoredGoblin = ArmoredGoblin();
        p.fireSpark = FireSpark(p.emberFx);
        p.fireWave = FireWave();
        p.fireBoss = FireGuardian(p.fireSpark, p.fireWave, p.firePatch, p.emberSlime);
        AssetDatabase.SaveAssets();
        return p;
    }

    public static PrefabSet LoadExistingPlusLevel5()
    {
        GameObject L(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab");
        PrefabSet p;
        if (L("FireGuardian") == null || L("EmberSlime") == null || L("ArmoredGoblin") == null) p = LoadExistingPlusLevel4();
        else
            p = new PrefabSet
            {
                splash = L("WaterSplashFx"), explosion = L("ExplosionFx"), bomb = L("Bomb"), waterBomb = L("WaterBomb"),
                bubble = L("BossBubble"), wave = L("BossWave"), coin = L("Coin"), potion = L("Potion"), jumpDust = L("JumpDust"),
                beamFx = L("TeleportBeamFx"), waterBolt = L("WaterBolt"), player = L("Player"), slime = L("Slime"), worm = L("Worm"),
                mushroom = L("Mushroom"), goblin = L("Goblin"), waterBoss = L("WaterGuardian"), vase = L("Vase"), chest = L("Chest"),
                checkpoint = L("Checkpoint"), dust = L("DustFx"), rockBreak = L("RockBreakFx"), arrow = L("Arrow"), rock = L("BossRock"),
                shock = L("BossShock"), fly = L("Fly"), earthBoss = L("EarthGuardian"),
                orangeFly = L("OrangeFly"), bomber = L("BomberGoblin"), enemyBomb = L("EnemyBomb"), windBlade = L("WindBlade"),
                feather = L("BossFeather"), windBoss = L("WindGuardian"),
                emberFx = L("EmberFx"), firePatch = L("FirePatch"), emberSlime = L("EmberSlime"), armoredGoblin = L("ArmoredGoblin"),
                fireSpark = L("FireSpark"), fireWave = L("BossFireWave"), fireBoss = L("FireGuardian"),
            };
        FxForge.EnsureAll();
        p.corePulseFx = FxPrefab("CorePulseFx", "FX/Finale/CorePulse_", 0.6f, 12f, 0.7f);
        p.darkBolt = DarkBolt("DarkBolt", 70f, 0f, p.corePulseFx);
        p.darkThorn = DarkBolt("DarkThorn", 0f, 0f, p.corePulseFx);
        p.sourceBoss = SourceTreeBoss(p.darkBolt, p.darkThorn, p.wave, p.windBlade, p.orangeFly, p.dust);
        AssetDatabase.SaveAssets();
        return p;
    }


    static GameObject DarkBolt(string name, float homing, float gravity, GameObject burst)
    {
        var g = new GameObject(name);
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        var frames = Seq("FX/Finale/DarkBolt_", 4);
        var art = ArtRect(frames[0]);
        v.transform.localScale = Vector3.one * 0.6f;
        v.transform.localPosition = new Vector3(-(art.xMax - 0.3f) * 0.6f, -art.center.y * 0.6f, 0f);
        Sr(v, frames[0], "Effects", 3);
        Anim(v, "fly", Clip("fly", frames, 12f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.28f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = gravity;
        pr.lifetime = homing > 0f ? 6f : 4f;
        pr.homing = homing;
        pr.faceVelocity = true;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        return SavePrefab(g, name);
    }

    static GameObject SourceTreeBoss(GameObject bolt, GameObject thorn, GameObject wave, GameObject blade, GameObject orangeFly, GameObject dust)
    {
        var g = new GameObject("SourceTree");
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Box(g, new Vector2(3.4f, 6.2f), new Vector2(0f, 3.1f), false);
        const string b = "Bosses/SourceBoss/";
        var idle = Seq(b + "Idle/SourceBoss_Idle_", 4);
        var v = Child("Visual", g.transform, Vector2.zero);
        v.layer = g.layer;
        FootVisual(v, idle[0], 2.6f);
        Sr(v, idle[0], "Actors", 4);
        var anim = Anim(v, "idle",
            Clip("idle", idle, 5f, true),
            Clip("tell", Seq(b + "Attack/SourceBoss_Attack_", 4), 9f, true),
            Clip("run", Seq(b + "Move/SourceBoss_Move_", 4), 8f, true),
            Clip("jump", Seq(b + "Move/SourceBoss_Move_", 4), 8f, true),
            Clip("death", Seq(b + "Death/SourceBoss_Death_", 4), 4f, false));

        var boss = g.AddComponent<BossController>();
        boss.displayName = "Cây Nguồn Hóa Tối";
        boss.bossIndex = 0;
        boss.isFinalBoss = true;
        boss.maxHp = 60;
        boss.vulnerableOnlyWhileResting = true;
        boss.contactDamage = 1;
        boss.restTimes = new[] { 2.0f, 1.6f, 1.2f };
        boss.spriteFacesRight = false;
        boss.anim = anim;
        boss.playerMask = Mask("Player");

        var core = Child("Core", g.transform, new Vector2(0f, 3.5f));
        core.transform.localScale = Vector3.one * 0.7f;
        var csr = Sr(core, One("Props/Finale/SourceHeartSealed.png"), "Actors", 6);
        var glowGo = Child("CoreLight", g.transform, new Vector2(0f, 3.5f));
        var glow = glowGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        glow.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        glow.color = new Color(1f, 0.45f, 0.75f);
        glow.pointLightOuterRadius = 5f;
        glow.pointLightInnerRadius = 0.6f;
        var cg = g.AddComponent<BossCoreGlow>();
        cg.boss = boss;
        cg.heart = csr;
        cg.sealedSprite = One("Props/Finale/SourceHeartSealed.png");
        cg.openSprite = One("Props/Finale/SourceHeartOpen.png");
        cg.glow = glow;

        var boltP = bolt.GetComponent<Projectile>();
        var thornP = thorn.GetComponent<Projectile>();

        var volley3 = g.AddComponent<BossVolley>();
        volley3.minPhase = 0; volley3.maxPhase = 0; volley3.prefab = boltP; volley3.telegraph = 0.6f;
        volley3.count = 3; volley3.waves = 1; volley3.spread = 22f; volley3.speed = 5f; volley3.lift = 0f;
        volley3.muzzleOffset = new Vector2(0.8f, 3.8f); volley3.cooldown = 4.5f;
        var volley5 = g.AddComponent<BossVolley>();
        volley5.minPhase = 1; volley5.maxPhase = 2; volley5.prefab = boltP; volley5.telegraph = 0.55f;
        volley5.count = 5; volley5.waves = 1; volley5.spread = 18f; volley5.speed = 5.5f; volley5.lift = 0f;
        volley5.muzzleOffset = new Vector2(0.8f, 3.8f); volley5.cooldown = 5f;

        var rain4 = g.AddComponent<BossRain>();
        rain4.minPhase = 0; rain4.maxPhase = 0; rain4.prefab = thornP; rain4.telegraph = 0.6f; rain4.count = 4;
        rain4.interval = 0.32f; rain4.height = 12f; rain4.fallSpeed = 6f; rain4.cooldown = 5f;
        var rain7 = g.AddComponent<BossRain>();
        rain7.minPhase = 1; rain7.maxPhase = 2; rain7.prefab = thornP; rain7.telegraph = 0.6f; rain7.count = 7;
        rain7.interval = 0.25f; rain7.height = 12f; rain7.fallSpeed = 6.5f; rain7.cooldown = 5.5f;

        var waves = g.AddComponent<BossGroundWaves>();
        waves.minPhase = 0; waves.maxPhase = 2; waves.wavePrefab = wave.GetComponent<Projectile>(); waves.waves = 2; waves.gap = 0.75f;
        waves.speed = 7f; waves.cooldown = 5f;

        var roots = g.AddComponent<BossRootEruption>();
        roots.minPhase = 0; roots.maxPhase = 1; roots.count = 3; roots.spacing = 3f; roots.cooldown = 6f;
        roots.rootFrames = Seq("FX/Earth/RootEmerge_", 4); roots.dustFx = dust; roots.playerMask = Mask("Player");
        var roots5 = g.AddComponent<BossRootEruption>();
        roots5.minPhase = 2; roots5.maxPhase = 2; roots5.count = 5; roots5.spacing = 2.6f; roots5.warnTime = 0.6f; roots5.cooldown = 6f;
        roots5.rootFrames = roots.rootFrames; roots5.dustFx = dust; roots5.playerMask = roots.playerMask;

        var gust = g.AddComponent<BossGust>();
        gust.minPhase = 1; gust.maxPhase = 2; gust.stationary = true; gust.telegraph = 0.75f; gust.duration = 2.4f; gust.push = 3.8f;
        gust.blade = blade.GetComponent<Projectile>(); gust.blades = 3; gust.bladeGap = 0.8f; gust.bladeSpeed = 6f; gust.cooldown = 7f;
        gust.streakFrames = Seq("FX/Wind/GustStreak_", 4);

        var pillars = g.AddComponent<BossFirePillars>();
        pillars.minPhase = 1; pillars.maxPhase = 2; pillars.count = 8; pillars.spacing = 1.8f; pillars.cooldown = 6f;
        pillars.warnFrames = new[] { One("FX/Fire/LavaBubble_00.png"), One("FX/Fire/LavaBubble_02.png") };
        pillars.pillarFrames = new[] { One("Props/Mech/Expansion/Fire_JetFX.png") };
        pillars.playerMask = Mask("Player");

        var summon = g.AddComponent<BossSummon>();
        summon.minPhase = 1; summon.maxPhase = 2; summon.prefab = orangeFly.GetComponent<EnemyBase>();
        summon.maxAlive = 2; summon.telegraph = 0.8f; summon.cooldown = 12f;
        summon.spawnPoints = new Transform[0];

        boss.attacks = new BossAttack[] { volley3, volley5, rain4, rain7, waves, roots, roots5, gust, pillars, summon };
        return SavePrefab(g, "SourceTree");
    }


    static GameObject FirePatch()
    {
        var g = new GameObject("FirePatch");
        var jet = One("Props/Mech/Expansion/Fire_JetFX.png");
        var art = ArtRect(jet);
        const float s = 0.35f;
        var v = Child("Flame", g.transform, new Vector2(-art.center.x * s, -art.yMin * s));
        v.transform.localScale = Vector3.one * s;
        var sr = Sr(v, jet, "Effects", 1);
        var c = g.AddComponent<BoxCollider2D>();
        c.size = new Vector2(0.9f, 0.7f);
        c.offset = new Vector2(0f, 0.35f);
        c.isTrigger = true;
        Body(g, RigidbodyType2D.Kinematic, 0f);
        var th = g.AddComponent<TimedHazard>();
        th.sr = sr;
        th.life = 1.8f;
        return SavePrefab(g, "FirePatch");
    }

    static void FootVisual(GameObject visual, Sprite first, float scale)
    {
        var art = ArtRect(first);
        visual.transform.localScale = Vector3.one * scale;
        visual.transform.localPosition = new Vector3(-art.center.x * scale, -art.yMin * scale, 0f);
    }

    static GameObject EmberSlime(GameObject patch)
    {
        var g = EnemyShell<EnemyBase>("EmberSlime", new Vector2(0.8f, 0.65f), new Vector2(0f, 0.33f), out var e, out var sr);
        const string b = "Enemies/EmberSlime/EmberSlime_";
        var idle = Seq(b + "Idle_", 4);
        FootVisual(sr.gameObject, idle[0], 1.2f);
        e.anim = Anim(sr.gameObject, "idle",
            Clip("idle", idle, 8f, true),
            Clip("walk", Seq(b + "Move_", 4), 12f, true),
            Clip("hurt", Seq(b + "Hurt_", 4), 14f, false),
            Clip("death", Seq(b + "Death_", 4), 10f, false));
        e.maxHp = 4; e.patrolSpeed = 1.4f; e.chaseSpeed = 3f; e.sightRange = 5.5f; e.loseRange = 8f;
        e.patrolRange = 2.5f; e.gold = 2; e.knockback = 4f; e.spriteFacesRight = true;
        e.deathSpawn = patch;
        return SavePrefab(g, "EmberSlime");
    }

    static GameObject ArmoredGoblin()
    {
        var g = EnemyShell<MeleeEnemy>("ArmoredGoblin", new Vector2(0.85f, 1.2f), new Vector2(0f, 0.6f), out var e, out var sr);
        const string b = "Enemies/ArmoredGoblin/ArmoredGoblin_";
        var idle = Seq(b + "Idle_", 4);
        var atk = Seq(b + "Attack_", 4);
        FootVisual(sr.gameObject, idle[0], 1.15f);
        e.anim = Anim(sr.gameObject, "idle",
            Clip("idle", idle, 6f, true),
            Clip("walk", Seq(b + "Move_", 4), 9f, true),
            Clip("tell", Pick(atk, 0, 1), 4f, true),
            Clip("attack", Pick(atk, 2, 3), 10f, false),
            Clip("hurt", Seq(b + "Hurt_", 4), 12f, false),
            Clip("death", Seq(b + "Death_", 4), 8f, false));
        e.maxHp = 8; e.patrolSpeed = 1.2f; e.chaseSpeed = 2.6f; e.sightRange = 8f; e.loseRange = 12f;
        e.patrolRange = 3f; e.gold = 8; e.knockback = 0f; e.spriteFacesRight = true; e.superArmor = true;
        e.attackRange = 1.6f; e.telegraph = 0.7f; e.recover = 1.1f; e.strikeDamage = 2;
        e.strikeSize = new Vector2(1.6f, 1.1f); e.strikeOffset = 0.9f;
        return SavePrefab(g, "ArmoredGoblin");
    }

    static GameObject FireSpark(GameObject burst)
    {
        var g = new GameObject("FireSpark");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        var frames = Seq("FX/Fire/FireProjectile_", 4);
        var art = ArtRect(frames[0]);
        v.transform.localScale = Vector3.one * 0.55f;
        v.transform.localPosition = new Vector3(-(art.xMax - 0.25f) * 0.55f, -art.center.y * 0.55f, 0f);
        Sr(v, frames[0], "Effects", 3);
        Anim(v, "fly", Clip("fly", frames, 14f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.25f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0.6f;
        pr.lifetime = 4f;
        pr.faceVelocity = true;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        return SavePrefab(g, "FireSpark");
    }

    static GameObject FireWave()
    {
        var g = new GameObject("BossFireWave");
        g.layer = Layer("Projectile");
        var jet = One("Props/Mech/Expansion/Fire_JetFX.png");
        var art = ArtRect(jet);
        const float s = 0.45f;
        var v = Child("Visual", g.transform, new Vector2(-art.center.x * s, -0.3f - art.yMin * s));
        v.transform.localScale = Vector3.one * s;
        Sr(v, jet, "Effects", 2);
        Box(g, new Vector2(0.9f, 1.1f), new Vector2(0f, 0.25f), true);
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 2f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        return SavePrefab(g, "BossFireWave");
    }

    static GameObject FireGuardian(GameObject spark, GameObject wave, GameObject patch, GameObject emberSlime)
    {
        var g = new GameObject("FireGuardian");
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Box(g, new Vector2(3f, 1.9f), new Vector2(0f, 0.95f), false);
        const string b = "Bosses/FireGuardian/";
        var idle = Seq(b + "Idle/FireGuardian_Idle_", 4);
        var v = Child("Visual", g.transform, Vector2.zero);
        v.layer = g.layer;
        FootVisual(v, idle[0], 1.25f);
        Sr(v, idle[0], "Actors", 6);
        var move = Seq(b + "Move/FireGuardian_Move_", 4);
        var anim = Anim(v, "idle",
            Clip("idle", idle, 6f, true),
            Clip("tell", Seq(b + "Attack/FireGuardian_Attack_", 4), 10f, true),
            Clip("run", move, 14f, true),
            Clip("jump", move, 10f, true),
            Clip("death", Seq(b + "Death/FireGuardian_Death_", 4), 5f, false));

        var boss = g.AddComponent<BossController>();
        boss.displayName = "Thủ Hộ Lửa";
        boss.bossIndex = 3;
        boss.maxHp = 36;
        boss.contactDamage = 1;
        boss.restTimes = new[] { 1.8f, 1.4f, 1.1f };
        boss.spriteFacesRight = true;
        boss.anim = anim;
        boss.playerMask = Mask("Player");
        var sparkP = spark.GetComponent<Projectile>();
        var waveP = wave.GetComponent<Projectile>();

        var charge = g.AddComponent<BossWallCharge>();
        charge.minPhase = 0; charge.maxPhase = 1; charge.telegraph = 0.7f; charge.speed = 12f; charge.stun = 1.1f;
        charge.trailPrefab = patch; charge.cooldown = 4f;
        var charge2 = g.AddComponent<BossWallCharge>();
        charge2.minPhase = 2; charge2.maxPhase = 2; charge2.telegraph = 0.6f; charge2.speed = 13f; charge2.stun = 1f;
        charge2.repeats = 2; charge2.trailPrefab = patch; charge2.cooldown = 5f;

        var volley = g.AddComponent<BossVolley>();
        volley.minPhase = 0; volley.maxPhase = 2; volley.prefab = sparkP; volley.telegraph = 0.5f;
        volley.count = 2; volley.waves = 2; volley.spread = 16f; volley.speed = 9f; volley.lift = 28f; volley.waveGap = 0.45f;
        volley.muzzleOffset = new Vector2(1.4f, 1.3f); volley.cooldown = 4.5f;

        var pillars = g.AddComponent<BossFirePillars>();
        pillars.minPhase = 0; pillars.maxPhase = 1; pillars.count = 6; pillars.spacing = 1.8f; pillars.cooldown = 5.5f;
        pillars.warnFrames = new[] { One("FX/Fire/LavaBubble_00.png"), One("FX/Fire/LavaBubble_02.png") };
        pillars.pillarFrames = new[] { One("Props/Mech/Expansion/Fire_JetFX.png") };
        pillars.playerMask = Mask("Player");
        var pillars2 = g.AddComponent<BossFirePillars>();
        pillars2.minPhase = 2; pillars2.maxPhase = 2; pillars2.count = 9; pillars2.spacing = 1.7f; pillars2.step = 0.13f; pillars2.cooldown = 6f;
        pillars2.warnFrames = pillars.warnFrames; pillars2.pillarFrames = pillars.pillarFrames; pillars2.playerMask = pillars.playerMask;

        var rain4 = g.AddComponent<BossRain>();
        rain4.minPhase = 1; rain4.maxPhase = 1; rain4.prefab = sparkP; rain4.telegraph = 0.55f; rain4.count = 4;
        rain4.interval = 0.3f; rain4.height = 9f; rain4.fallSpeed = 6f; rain4.cooldown = 5f;
        var rain6 = g.AddComponent<BossRain>();
        rain6.minPhase = 2; rain6.maxPhase = 2; rain6.prefab = sparkP; rain6.telegraph = 0.55f; rain6.count = 6;
        rain6.interval = 0.26f; rain6.height = 9f; rain6.fallSpeed = 6.5f; rain6.cooldown = 5.5f;

        var stomp = g.AddComponent<BossLeapSlam>();
        stomp.minPhase = 1; stomp.maxPhase = 2; stomp.telegraph = 0.55f; stomp.height = 2.6f; stomp.airTime = 0.75f;
        stomp.repeats = 1; stomp.shockPrefab = waveP; stomp.shockSpeed = 8f; stomp.cooldown = 6f; stomp.recover = 0.9f;

        var summon = g.AddComponent<BossSummon>();
        summon.minPhase = 2; summon.maxPhase = 2; summon.prefab = emberSlime.GetComponent<EnemyBase>();
        summon.maxAlive = 2; summon.telegraph = 0.8f; summon.cooldown = 12f;
        summon.spawnPoints = new Transform[0];

        boss.attacks = new BossAttack[] { charge, charge2, volley, pillars, pillars2, rain4, rain6, stomp, summon };
        return SavePrefab(g, "FireGuardian");
    }


    static GameObject EnemyBombPrefab(GameObject explosion)
    {
        var g = new GameObject("EnemyBomb");
        g.layer = Layer("Projectile");
        var ground = Frames("Props/bomb_on_ground_anim_strip_8.png");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 1.3f;
        var art = ArtRect(ground[1]);
        v.transform.localPosition = new Vector3(0f, -0.2f - art.yMin * 1.3f, 0f);
        var sr = Sr(v, null, "Effects", 3);
        var a = Anim(v, "fly",
            Clip("fly", Frames("Props/bomb_thrown_anim_strip_3.png"), 12f, true),
            Clip("fuse", ground, 11f, true));
        var ringS = One("FX/Wind/DangerRing_00.png");
        var ringGo = Child("Ring", g.transform, Vector2.zero);
        var ring = Sr(ringGo, ringS, "Effects", 1);
        ring.color = new Color(1f, 0.3f, 0.25f, 0.3f);
        ringGo.transform.localScale = Vector3.one * (1.2f * 2f / ringS.bounds.size.x);
        var eb = g.AddComponent<EnemyBomb>();
        eb.anim = a;
        eb.sr = sr;
        eb.ring = ring;
        eb.radius = 1.2f;
        eb.fuse = 0.75f;
        eb.playerMask = Mask("Player");
        eb.groundMask = Mask("Ground");
        eb.explosionFx = explosion;
        return SavePrefab(g, "EnemyBomb");
    }

    static GameObject OrangeFly()
    {
        var g = EnemyShell<FlyingEnemy>("OrangeFly", new Vector2(0.55f, 0.45f), Vector2.zero, out var e, out var sr);
        sr.transform.localScale = Vector3.one * 1.5f;
        var flyFrames = Frames("Enemies/fly/orange_fly_idle_or_flying_anim_strip_3.png");
        e.anim = Anim(sr.gameObject, "walk",
            Clip("idle", flyFrames, 12f, true),
            Clip("walk", flyFrames, 15f, true),
            Clip("hurt", Frames("Enemies/fly/orange_fly_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/fly/orange_fly_death_anim_strip_5.png"), 12f, false));
        e.maxHp = 2; e.patrolSpeed = 1.8f; e.chaseSpeed = 3.1f; e.sightRange = 6f; e.loseRange = 9f;
        e.patrolRange = 2.5f; e.gold = 2; e.knockback = 4f; e.spriteFacesRight = false;
        return SavePrefab(g, "OrangeFly");
    }

    static GameObject BomberGoblin(GameObject bomb)
    {
        var g = EnemyShell<BomberEnemy>("BomberGoblin", new Vector2(0.7f, 0.9f), new Vector2(0f, 0.45f), out var e, out var sr);
        var idle = Frames("Enemies/bomber_goblin/bomber_goblin_idle_anim_strip_4.png");
        var atk = Frames("Enemies/bomber_goblin/bomber_goblin_attack_anim_strip_6.png");
        e.anim = Anim(sr.gameObject, "idle",
            Clip("idle", idle, 6f, true),
            Clip("walk", idle, 10f, true),
            Clip("tell", Pick(atk, 0, 1, 2, 3), 6f, true),
            Clip("attack", Pick(atk, 4, 5), 10f, false),
            Clip("hurt", Frames("Enemies/bomber_goblin/bomber_goblin_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/bomber_goblin/bomber_goblin_death_anim_strip_6.png"), 12f, false));
        e.maxHp = 4; e.patrolSpeed = 0.8f; e.chaseSpeed = 0f; e.sightRange = 9f; e.loseRange = 11f;
        e.patrolRange = 0.8f; e.gold = 3; e.knockback = 2.5f; e.spriteFacesRight = true;
        e.bombPrefab = bomb.GetComponent<EnemyBomb>();
        e.throwRange = 9f; e.telegraph = 0.8f; e.cooldown = 2.4f;
        return SavePrefab(g, "BomberGoblin");
    }

    static GameObject WindBlade()
    {
        var g = new GameObject("WindBlade");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 0.7f;
        var frames = Seq("FX/Wind/WindProjectile_", 4);
        var art = ArtRect(frames[0]);
        v.transform.localPosition = -(Vector3)art.center * 0.7f;
        Sr(v, frames[0], "Effects", 3);
        Anim(v, "fly", Clip("fly", frames, 14f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.3f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 6f;
        pr.faceVelocity = true;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        return SavePrefab(g, "WindBlade");
    }

    static GameObject Feather()
    {
        var g = new GameObject("BossFeather");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 0.6f;
        var frames = Seq("FX/Wind/Feather_", 4);
        var art = ArtRect(frames[0]);
        v.transform.localPosition = -(Vector3)art.center * 0.6f;
        Sr(v, frames[0], "Effects", 3).color = new Color(0.85f, 1f, 0.95f);
        Anim(v, "fly", Clip("fly", frames, 10f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.28f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 4f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        return SavePrefab(g, "BossFeather");
    }

    static GameObject WindGuardian(GameObject blade, GameObject feather, GameObject orangeFly)
    {
        var g = new GameObject("WindGuardian");
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Box(g, new Vector2(2.4f, 1.5f), Vector2.zero, false);
        const string b = "Bosses/WindGuardian/";
        const float scale = 1.3f;
        var idle = Seq(b + "Idle/WindGuardian_Idle_", 4);
        var art = ArtRect(idle[0]);
        var v = Child("Visual", g.transform, -(Vector2)art.center * scale);
        v.layer = g.layer;
        v.transform.localScale = Vector3.one * scale;
        Sr(v, idle[0], "Actors", 6);
        var move = Seq(b + "Move/WindGuardian_Move_", 4);
        var anim = Anim(v, "idle",
            Clip("idle", idle, 7f, true),
            Clip("tell", Seq(b + "Attack/WindGuardian_Attack_", 4), 10f, true),
            Clip("run", move, 12f, true),
            Clip("jump", move, 10f, true),
            Clip("death", Seq(b + "Death/WindGuardian_Death_", 4), 5f, false));
        var bob = v.AddComponent<Bob>();
        bob.amplitude = 0.12f;
        bob.speed = 3f;

        var boss = g.AddComponent<BossController>();
        boss.displayName = "Thủ Hộ Gió";
        boss.bossIndex = 2;
        boss.maxHp = 30;
        boss.contactDamage = 1;
        boss.restTimes = new[] { 2.0f, 1.6f, 1.3f };
        boss.spriteFacesRight = true;
        boss.anim = anim;
        boss.playerMask = Mask("Player");
        var bladeP = blade.GetComponent<Projectile>();
        var featherP = feather.GetComponent<Projectile>();

        var swoop1 = g.AddComponent<BossSwoop>();
        swoop1.minPhase = 0; swoop1.maxPhase = 0; swoop1.telegraph = 0.6f; swoop1.diveSpeed = 11f; swoop1.sweepSpeed = 8f;
        swoop1.riseSpeed = 6f; swoop1.diveDepth = 5.2f; swoop1.sweepLength = 9f; swoop1.cooldown = 4.5f;
        var swoop2 = g.AddComponent<BossSwoop>();
        swoop2.minPhase = 1; swoop2.maxPhase = 1; swoop2.telegraph = 0.55f; swoop2.diveSpeed = 13.75f; swoop2.sweepSpeed = 10f;
        swoop2.riseSpeed = 7f; swoop2.diveDepth = 5.2f; swoop2.sweepLength = 10f; swoop2.cooldown = 4.5f;
        var swoop3 = g.AddComponent<BossSwoop>();
        swoop3.minPhase = 2; swoop3.maxPhase = 2; swoop3.telegraph = 0.5f; swoop3.diveSpeed = 13.75f; swoop3.sweepSpeed = 10f;
        swoop3.riseSpeed = 7.5f; swoop3.diveDepth = 5.2f; swoop3.sweepLength = 10f; swoop3.repeats = 2; swoop3.cooldown = 6f;

        var volley3 = g.AddComponent<BossVolley>();
        volley3.minPhase = 0; volley3.maxPhase = 0; volley3.prefab = bladeP; volley3.telegraph = 0.55f;
        volley3.count = 3; volley3.waves = 1; volley3.spread = 16f; volley3.speed = 7f; volley3.lift = 0f;
        volley3.muzzleOffset = new Vector2(0.9f, -0.2f); volley3.cooldown = 4.5f;
        var volley5 = g.AddComponent<BossVolley>();
        volley5.minPhase = 1; volley5.maxPhase = 2; volley5.prefab = bladeP; volley5.telegraph = 0.55f;
        volley5.count = 5; volley5.waves = 1; volley5.spread = 13f; volley5.speed = 7.5f; volley5.lift = 0f;
        volley5.muzzleOffset = new Vector2(0.9f, -0.2f); volley5.cooldown = 5f;

        var rain = g.AddComponent<BossRain>();
        rain.minPhase = 0; rain.maxPhase = 1; rain.prefab = featherP; rain.telegraph = 0.6f; rain.count = 5;
        rain.interval = 0.32f; rain.height = 8f; rain.fallSpeed = 5f; rain.cooldown = 5.5f;
        var rain2 = g.AddComponent<BossRain>();
        rain2.minPhase = 2; rain2.maxPhase = 2; rain2.prefab = featherP; rain2.telegraph = 0.6f; rain2.count = 8;
        rain2.interval = 0.26f; rain2.height = 8f; rain2.fallSpeed = 5.5f; rain2.cooldown = 6f;

        var gust = g.AddComponent<BossGust>();
        gust.minPhase = 1; gust.maxPhase = 2; gust.telegraph = 0.75f; gust.duration = 2.6f; gust.push = 4f;
        gust.blade = bladeP; gust.blades = 3; gust.bladeGap = 0.8f; gust.bladeSpeed = 6.5f; gust.cooldown = 7f;
        gust.streakFrames = Seq("FX/Wind/GustStreak_", 4);

        var summon = g.AddComponent<BossSummon>();
        summon.minPhase = 2; summon.maxPhase = 2; summon.prefab = orangeFly.GetComponent<EnemyBase>();
        summon.maxAlive = 2; summon.telegraph = 0.8f; summon.cooldown = 12f;
        summon.spawnPoints = new Transform[0];

        boss.attacks = new BossAttack[] { swoop1, swoop2, swoop3, volley3, volley5, rain, rain2, gust, summon };
        return SavePrefab(g, "WindGuardian");
    }


    static GameObject FxPrefab(string name, string seq, float scale, float fps, float life)
    {
        var g = new GameObject(name);
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * scale;
        Sr(v, null, "Effects", 5);
        var a = Anim(v, "play", Clip("play", Seq(seq, 4), fps, false));
        var fx = g.AddComponent<FxOnce>();
        fx.anim = a;
        fx.maxLife = life;
        return SavePrefab(g, name);
    }

    static GameObject DustFx() => FxPrefab("DustFx", "FX/Earth/DustBurst_", 0.45f, 14f, 0.8f);
    static GameObject RockBreakFx() => FxPrefab("RockBreakFx", "FX/Earth/RockFall_", 0.6f, 14f, 0.8f);

    static GameObject Arrow(GameObject burst)
    {
        var g = new GameObject("Arrow");
        g.layer = Layer("Projectile");
        Sr(Child("Visual", g.transform, Vector2.zero), One("FX/Earth/Arrow_00.png"), "Effects", 3);
        var c = g.AddComponent<BoxCollider2D>();
        c.size = new Vector2(0.9f, 0.25f);
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 4f;
        pr.faceVelocity = true;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        return SavePrefab(g, "Arrow");
    }

    static GameObject Rock(GameObject burst)
    {
        var g = new GameObject("BossRock");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 0.55f;
        Sr(v, One("FX/Earth/Boulder_00.png"), "Effects", 2);
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.32f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0.5f;
        pr.lifetime = 4f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        return SavePrefab(g, "BossRock");
    }

    static GameObject Shock()
    {
        var g = new GameObject("BossShock");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, new Vector2(0f, 0.55f));
        v.transform.localScale = Vector3.one * 0.5f;
        Sr(v, null, "Effects", 2);
        Anim(v, "fly", Clip("fly", Seq("FX/Earth/GroundShockwave_", 4), 12f, true));
        Box(g, new Vector2(1f, 0.6f), new Vector2(0f, 0.1f), true);
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 1.8f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        return SavePrefab(g, "BossShock");
    }

    static GameObject Fly()
    {
        var g = EnemyShell<FlyingEnemy>("Fly", new Vector2(0.55f, 0.45f), Vector2.zero, out var e, out var sr);
        sr.transform.localScale = Vector3.one * 1.5f;
        var flyFrames = Frames("Enemies/fly/blue_fly_idle_or_flying_anim_strip_3.png");
        e.anim = Anim(sr.gameObject, "walk",
            Clip("idle", flyFrames, 10f, true),
            Clip("walk", flyFrames, 12f, true),
            Clip("hurt", Frames("Enemies/fly/blue_fly_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/fly/blue_fly_death_anim_strip_5.png"), 12f, false));
        e.maxHp = 2; e.patrolSpeed = 1.4f; e.chaseSpeed = 2.4f; e.sightRange = 6f; e.loseRange = 9f;
        e.patrolRange = 2.5f; e.gold = 1; e.knockback = 4f; e.spriteFacesRight = false;
        return SavePrefab(g, "Fly");
    }

    static GameObject EarthGuardian(GameObject rock, GameObject shock, GameObject dust)
    {
        var g = new GameObject("EarthGuardian");
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Box(g, new Vector2(2.6f, 2.3f), new Vector2(0f, 1.2f), false);
        var v = Child("Visual", g.transform, new Vector2(0f, -0.15f));
        v.layer = g.layer;
        Sr(v, null, "Actors", 6);
        const string b = "Bosses/EarthGuardian/";
        var move = Seq(b + "Move/EarthGuardian_Move_", 4);
        var anim = Anim(v, "idle",
            Clip("idle", Seq(b + "Idle/EarthGuardian_Idle_", 4), 5f, true),
            Clip("tell", Seq(b + "Attack/EarthGuardian_Attack_", 4), 8f, true),
            Clip("run", move, 12f, true),
            Clip("jump", move, 8f, true),
            Clip("death", Seq(b + "Death/EarthGuardian_Death_", 4), 5f, false));

        var boss = g.AddComponent<BossController>();
        boss.displayName = "Thủ Hộ Đất";
        boss.bossIndex = 1;
        boss.maxHp = 26;
        boss.contactDamage = 1;
        boss.restTimes = new[] { 2.4f, 2.0f, 1.6f };
        boss.spriteFacesRight = true;
        boss.anim = anim;
        boss.playerMask = Mask("Player");
        var shot = rock.GetComponent<Projectile>();
        var wave = shock.GetComponent<Projectile>();

        var charge = g.AddComponent<BossCharge>();
        charge.minPhase = 0; charge.maxPhase = 2; charge.telegraph = 0.8f; charge.speed = 9f; charge.maxTime = 0.5f;
        charge.recover = 0.9f; charge.cooldown = 4.5f;

        var rain3 = g.AddComponent<BossRain>();
        rain3.minPhase = 0; rain3.maxPhase = 0; rain3.prefab = shot; rain3.telegraph = 0.6f; rain3.count = 3;
        rain3.interval = 0.35f; rain3.height = 7f; rain3.fallSpeed = 5f; rain3.cooldown = 5f;

        var rain5 = g.AddComponent<BossRain>();
        rain5.minPhase = 1; rain5.maxPhase = 1; rain5.prefab = shot; rain5.telegraph = 0.6f; rain5.count = 5;
        rain5.interval = 0.3f; rain5.height = 7f; rain5.fallSpeed = 5.5f; rain5.cooldown = 5.5f;

        var leap = g.AddComponent<BossLeapSlam>();
        leap.minPhase = 0; leap.maxPhase = 1; leap.telegraph = 0.6f; leap.height = 3f; leap.airTime = 0.9f;
        leap.repeats = 1; leap.shockPrefab = wave; leap.shockSpeed = 7f; leap.cooldown = 6f; leap.recover = 1.2f;
        var leap2 = g.AddComponent<BossLeapSlam>();
        leap2.minPhase = 2; leap2.maxPhase = 2; leap2.telegraph = 0.6f; leap2.height = 3f; leap2.airTime = 0.85f;
        leap2.repeats = 2; leap2.gapBetween = 0.45f; leap2.shockPrefab = wave; leap2.shockSpeed = 7.5f; leap2.cooldown = 7f; leap2.recover = 1.3f;

        var roots3 = g.AddComponent<BossRootEruption>();
        roots3.minPhase = 1; roots3.maxPhase = 1; roots3.count = 3; roots3.spacing = 3f; roots3.cooldown = 6f;
        roots3.rootFrames = Seq("FX/Earth/RootEmerge_", 4); roots3.dustFx = dust; roots3.playerMask = Mask("Player");
        var roots5 = g.AddComponent<BossRootEruption>();
        roots5.minPhase = 2; roots5.maxPhase = 2; roots5.count = 5; roots5.spacing = 2.6f; roots5.warnTime = 0.6f; roots5.cooldown = 6.5f;
        roots5.rootFrames = Seq("FX/Earth/RootEmerge_", 4); roots5.dustFx = dust; roots5.playerMask = Mask("Player");

        var throwRocks = g.AddComponent<BossVolley>();
        throwRocks.minPhase = 1; throwRocks.maxPhase = 2; throwRocks.prefab = shot; throwRocks.telegraph = 0.55f;
        throwRocks.count = 2; throwRocks.waves = 1; throwRocks.spread = 14f; throwRocks.speed = 8f; throwRocks.lift = 35f;
        throwRocks.muzzleOffset = new Vector2(1.2f, 1.8f); throwRocks.cooldown = 5.5f;

        var rain7 = g.AddComponent<BossRain>();
        rain7.minPhase = 2; rain7.maxPhase = 2; rain7.prefab = shot; rain7.telegraph = 0.6f; rain7.count = 7;
        rain7.interval = 0.28f; rain7.height = 7f; rain7.fallSpeed = 6f; rain7.cooldown = 6f;

        boss.attacks = new BossAttack[] { charge, rain3, rain5, rain7, leap, leap2, roots3, roots5, throwRocks };
        return SavePrefab(g, "EarthGuardian");
    }


    static GameObject Splash()
    {
        var g = new GameObject("WaterSplashFx");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 0.35f;
        Sr(v, null, "Effects", 5);
        var a = Anim(v, "play", Clip("play", Seq("FX/Water/WaterSplash_", 4), 16f, false));
        var fx = g.AddComponent<FxOnce>();
        fx.anim = a;
        fx.maxLife = 1f;
        return SavePrefab(g, "WaterSplashFx");
    }

    static GameObject ShotBase(string name, Color tint, float scale, float radius)
    {
        var g = new GameObject(name);
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.layer = g.layer;
        v.transform.localScale = Vector3.one * scale;
        var sr = Sr(v, null, "Effects", 2);
        sr.color = tint;
        Anim(v, "fly", Clip("fly", Frames("Props/orb_anim_strip_6.png"), 14f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = radius;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        return g;
    }

    static GameObject JumpDust()
    {
        var g = new GameObject("JumpDust");
        Sr(g, null, "Effects", 1);
        var a = Anim(g, "land",
            Clip("takeoff", Frames("Hero/herochar_before_jump_dust_anim_strip_4.png"), 16f, false),
            Clip("land", Frames("Hero/herochar_after_jump_dust_anim_strip_4.png"), 16f, false));
        var fx = g.AddComponent<FxOnce>();
        fx.anim = a;
        fx.clip = "";
        fx.maxLife = 0.6f;
        return SavePrefab(g, "JumpDust");
    }

    static GameObject BeamFx()
    {
        var g = new GameObject("TeleportBeamFx");
        var v = Child("Visual", g.transform, new Vector2(0f, 0.84f));
        v.transform.localScale = Vector3.one * 0.6f;
        Sr(v, null, "Effects", 8).color = new Color(0.55f, 0.95f, 1f);
        var a = Anim(v, "play", Clip("play", Seq("FX/Finale/AltarBeam_", 4), 10f, false));
        var fx = g.AddComponent<FxOnce>();
        fx.anim = a;
        fx.maxLife = 0.8f;
        return SavePrefab(g, "TeleportBeamFx");
    }

    static GameObject WaterBolt(GameObject burst)
    {
        var g = ShotBase("WaterBolt", new Color(0.5f, 0.9f, 1f), 1.4f, 0.22f);
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 6f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        pr.burstOffset = new Vector2(0f, 0.3f);
        return SavePrefab(g, "WaterBolt");
    }

    static GameObject Explosion()
    {
        var g = new GameObject("ExplosionFx");
        var v = Child("Visual", g.transform, Vector2.zero);
        Sr(v, null, "Effects", 6);
        var a = Anim(v, "play", Clip("play", Frames("Props/explosion_anim_strip_10.png"), 22f, false));
        var fx = g.AddComponent<FxOnce>();
        fx.anim = a;
        fx.maxLife = 1f;
        return SavePrefab(g, "ExplosionFx");
    }

    static GameObject Bomb(string name, Color tint, HitSource source, GameObject burst)
    {
        var g = new GameObject(name);
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, Vector2.zero);
        v.layer = g.layer;
        Sr(v, null, "Effects", 2).color = tint;
        Anim(v, "fly", Clip("fly", Frames("Props/bomb_thrown_anim_strip_3.png"), 12f, true));
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.25f;
        c.isTrigger = true;
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = true;
        pr.damage = 2;
        pr.source = source;
        pr.gravityScale = 1.6f;
        pr.lifetime = 3f;
        pr.explodeRadius = 1.3f;
        pr.targetMask = Mask("Enemy", "Interactable");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        pr.burstOffset = new Vector2(0f, 0.95f);
        return SavePrefab(g, name);
    }

    static GameObject Bubble(GameObject burst)
    {
        var g = ShotBase("BossBubble", new Color(0.45f, 0.75f, 1f), 1.8f, 0.25f);
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0.6f;
        pr.lifetime = 3f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        pr.burstPrefab = burst;
        pr.burstOffset = new Vector2(0f, 0.55f);
        return SavePrefab(g, "BossBubble");
    }

    static GameObject Wave()
    {
        var g = new GameObject("BossWave");
        g.layer = Layer("Projectile");
        var v = Child("Visual", g.transform, new Vector2(0f, 0.65f));
        v.transform.localScale = Vector3.one * 0.5f;
        Sr(v, null, "Effects", 2);
        Anim(v, "fly", Clip("fly", Seq("FX/Water/WaterWave_", 4), 12f, true));
        Box(g, new Vector2(1f, 0.5f), Vector2.zero, true);
        var rb = Body(g, RigidbodyType2D.Dynamic, 0f);
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var pr = g.AddComponent<Projectile>();
        pr.fromPlayer = false;
        pr.damage = 1;
        pr.source = HitSource.Enemy;
        pr.gravityScale = 0f;
        pr.lifetime = 1.6f;
        pr.targetMask = Mask("Player");
        pr.groundMask = Mask("Ground");
        return SavePrefab(g, "BossWave");
    }


    static GameObject Coin()
    {
        var g = new GameObject("Coin");
        Sr(g, null, "Props", 5);
        var a = Anim(g, "spin", Clip("spin", Frames("Props/coin_anim_strip_6.png"), 10f, true));
        a.randomStartFrame = true;
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.35f;
        c.isTrigger = true;
        var pk = g.AddComponent<Pickup>();
        pk.kind = PickupKind.Coin;
        pk.amount = 1;
        pk.persistent = true;
        return SavePrefab(g, "Coin");
    }

    static GameObject Potion()
    {
        var g = new GameObject("Potion");
        Sr(g, One("Props/health_potion.png"), "Props", 5);
        Box(g, new Vector2(0.7f, 0.8f), Vector2.zero, true);
        var pk = g.AddComponent<Pickup>();
        pk.kind = PickupKind.Potion;
        pk.amount = 1;
        g.AddComponent<Bob>().amplitude = 0.08f;
        return SavePrefab(g, "Potion");
    }

    static GameObject Vase(GameObject potion, GameObject coin)
    {
        var g = new GameObject("Vase");
        g.layer = Layer("Interactable");
        var v = Child("Visual", g.transform, Vector2.zero);
        Sr(v, One("Props/vase.png"), "Props", 3);
        var a = Anim(v, "idle",
            Clip("idle", new[] { One("Props/vase.png") }, 1f, true),
            Clip("open", Frames("Props/vase_breaking_anim_strip_5.png"), 14f, false));
        Box(g, new Vector2(0.7f, 0.9f), Vector2.zero, true);
        var lc = g.AddComponent<LootContainer>();
        lc.anim = a;
        lc.drops = new[] { coin };
        return SavePrefab(g, "Vase");
    }

    static GameObject Chest(GameObject potion, GameObject coin)
    {
        var g = new GameObject("Chest");
        g.layer = Layer("Interactable");
        var v = Child("Visual", g.transform, Vector2.zero);
        Sr(v, null, "Props", 3);
        var a = Anim(v, "idle",
            Clip("idle", Frames("Props/loot_box_anim_strip_12.png"), 8f, true),
            Clip("open", Frames("Props/loot_box_anim_opening_strip_6.png"), 12f, false));
        Box(g, new Vector2(1.4f, 1f), new Vector2(0f, 0.2f), true);
        var lc = g.AddComponent<LootContainer>();
        lc.anim = a;
        lc.openedSprite = One("Props/loot_box_open.png");
        lc.drops = new[] { potion, coin, coin };
        lc.openWithE = true;
        lc.destroyAfterOpen = false;
        return SavePrefab(g, "Chest");
    }

    static GameObject CheckpointPrefab()
    {
        var g = new GameObject("Checkpoint");
        var v = Child("Visual", g.transform, new Vector2(0f, 0.625f));
        var sr = Sr(v, null, "Props", 4);
        var idle = Frames("Props/save_point_anim_strip_9.png");
        var a = Anim(v, "idle",
            Clip("idle", Pick(idle, 0), 1f, true),
            Clip("active", idle, 8f, true),
            Clip("saving", Frames("Props/save_point_saving_anim_strip_3.png"), 8f, true));
        Box(g, new Vector2(2f, 2f), new Vector2(0f, 1f), true);
        var cp = g.AddComponent<Checkpoint>();
        cp.sr = sr;
        cp.anim = a;
        return SavePrefab(g, "Checkpoint");
    }


    static GameObject Player(GameObject bomb, GameObject waterBomb, GameObject jumpDust)
    {
        var g = new GameObject("Player");
        g.tag = "Player";
        g.layer = Layer("Player");
        var rb = Body(g, RigidbodyType2D.Dynamic, 3.5f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var col = Box(g, new Vector2(0.55f, 0.85f), new Vector2(0f, 0.425f), false);
        col.sharedMaterial = NoFriction;

        var visual = Child("Visual", g.transform, Vector2.zero);
        visual.layer = g.layer;
        var sr = Sr(visual, null, "Actors", 10);
        var down = Frames("Hero/herochar_jump_down_anim_strip_3.png");
        var attack = Frames("Hero/herochar_attack_anim_strip_4(new).png");
        var anim = Anim(visual, "idle",
            Clip("idle", Frames("Hero/herochar_idle_anim_strip_4.png"), 6f, true),
            Clip("run", Frames("Hero/herochar_run_anim_strip_6.png"), 12f, true),
            Clip("jumpup", Frames("Hero/herochar_jump_up_anim_strip_3.png"), 10f, false),
            Clip("jumpdown", down, 10f, false),
            Clip("roll", Pick(down, 1), 1f, true),
            Clip("hurt", Frames("Hero/herochar_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Hero/herochar_death_anim_strip_8.png"), 10f, false),
            Clip("attack", attack, 16f, false),
            Clip("heavy", attack, 9f, false),
            Clip("push", Frames("Hero/herochar_pushing_foward_anim_strip_6.png"), 8f, true),
            Clip("jumpdouble", Frames("Hero/herochar_jump_double_anim_strip_3.png"), 14f, false),
            Clip("swim", Frames("Hero/herochar_run_anim_strip_6.png"), 7f, true),
            Clip("swimidle", Frames("Hero/herochar_idle_anim_strip_4.png"), 4f, true),
            Clip("swimstroke", Frames("Hero/herochar_jump_up_anim_strip_3.png"), 9f, false),
            Clip("swimdash", Frames("Hero/herochar_jump_double_anim_strip_3.png"), 14f, true));

        FxForge.EnsureAll();
        var bub = Child("Bubbles", g.transform, Vector2.zero);
        var be = bub.AddComponent<BubbleEmitter>();
        be.frames = Seq("FX/Water/Bubble_", 4);
        be.rate = 0f;
        be.riseSpeed = 1.6f;
        be.lifetime = 1.5f;
        be.sortingLayer = "Effects";

        var ground = Child("GroundCheck", g.transform, Vector2.zero);
        var fire = Child("FirePoint", g.transform, new Vector2(0.6f, 0.5f));

        var slash = Child("SlashFx", g.transform, new Vector2(0.55f, 0f));
        Sr(slash, null, "Effects", 12);
        var slashAnim = Anim(slash, "slash", Clip("slash", Frames("Hero/sword_effect_strip_4(new).png"), 16f, false));
        slash.SetActive(false);

        var pc = g.AddComponent<PlayerController>();
        var combat = g.AddComponent<PlayerCombat>();
        var health = g.AddComponent<PlayerHealth>();
        pc.visual = visual.transform;
        pc.groundCheck = ground.transform;
        pc.groundMask = Mask("Ground");
        pc.jumpDustPrefab = jumpDust;
        pc.bubbles = be;
        combat.anim = anim;
        combat.slashFx = slashAnim;
        combat.firePoint = fire.transform;
        combat.projectilePrefab = bomb.GetComponent<Projectile>();
        combat.waterBombPrefab = waterBomb.GetComponent<Projectile>();
        combat.hitMask = Mask("Enemy", "Interactable");
        health.sprite = sr;
        return SavePrefab(g, "Player");
    }


    static GameObject EnemyShell<T>(string name, Vector2 colSize, Vector2 colOffset, out T brain, out SpriteRenderer sr) where T : EnemyBase
    {
        var g = new GameObject(name);
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Dynamic, 3f);
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = Box(g, colSize, colOffset, false);
        col.sharedMaterial = NoFriction;
        var v = Child("Visual", g.transform, Vector2.zero);
        v.layer = g.layer;
        sr = Sr(v, null, "Actors", 5);
        brain = g.AddComponent<T>();
        brain.groundMask = Mask("Ground");
        brain.playerMask = Mask("Player");
        return g;
    }

    static GameObject Slime()
    {
        var g = EnemyShell<EnemyBase>("Slime", new Vector2(0.8f, 0.7f), new Vector2(0f, 0.35f), out var e, out var sr);
        e.anim = Anim(sr.gameObject, "idle",
            Clip("idle", Frames("Enemies/slime/slime_idle_anim_strip_5.png"), 8f, true),
            Clip("walk", Frames("Enemies/slime/slime_walk_anim_strip_15.png"), 14f, true),
            Clip("hurt", Frames("Enemies/slime/slime_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/slime/slime_death_anim_strip_6.png"), 12f, false));
        e.maxHp = 3; e.patrolSpeed = 1f; e.chaseSpeed = 2.2f; e.sightRange = 5f; e.loseRange = 8f;
        e.patrolRange = 3f; e.gold = 1; e.knockback = 4f; e.spriteFacesRight = false;
        return SavePrefab(g, "Slime");
    }

    static GameObject Worm()
    {
        var g = EnemyShell<EnemyBase>("Worm", new Vector2(0.8f, 0.35f), new Vector2(0f, 0.18f), out var e, out var sr);
        var walk = Frames("Enemies/worm/worm_walk_anim_strip_6.png");
        e.anim = Anim(sr.gameObject, "walk",
            Clip("idle", walk, 6f, true),
            Clip("walk", walk, 10f, true),
            Clip("hurt", Frames("Enemies/worm/worm_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/worm/worm_death_anim_strip_6.png"), 12f, false));
        e.maxHp = 2; e.patrolSpeed = 1f; e.chaseSpeed = 0f; e.sightRange = 0f;
        e.patrolRange = 2.5f; e.gold = 1; e.knockback = 3f; e.spriteFacesRight = true;
        return SavePrefab(g, "Worm");
    }

    static GameObject Mushroom()
    {
        var g = EnemyShell<EnemyBase>("Mushroom", new Vector2(0.8f, 0.85f), new Vector2(0f, 0.43f), out var e, out var sr);
        var walk = Frames("Enemies/mushroom/mushroom_walk_anim_strip_8.png");
        e.anim = Anim(sr.gameObject, "walk",
            Clip("idle", Pick(walk, 0, 1), 3f, true),
            Clip("walk", walk, 8f, true),
            Clip("hurt", Frames("Enemies/mushroom/mushroom_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/mushroom/mushroom_death_anim_strip_6.png"), 12f, false));
        e.maxHp = 4; e.patrolSpeed = 0.8f; e.chaseSpeed = 0f; e.sightRange = 0f;
        e.patrolRange = 2.5f; e.gold = 2; e.knockback = 2f; e.spriteFacesRight = true;
        return SavePrefab(g, "Mushroom");
    }

    static GameObject Goblin()
    {
        var g = EnemyShell<MeleeEnemy>("Goblin", new Vector2(0.7f, 0.9f), new Vector2(0f, 0.45f), out var e, out var sr);
        var atk = Frames("Enemies/goblin/goblin_attack_anim_strip_4.png");
        e.anim = Anim(sr.gameObject, "idle",
            Clip("idle", Frames("Enemies/goblin/goblin_idle_anim_strip_4.png"), 6f, true),
            Clip("walk", Frames("Enemies/goblin/goblin_run_anim_strip_6.png"), 12f, true),
            Clip("tell", Pick(atk, 0, 1), 4f, true),
            Clip("attack", Pick(atk, 2, 3), 10f, false),
            Clip("hurt", Frames("Enemies/goblin/goblin_hit_anim_strip_3.png"), 12f, false),
            Clip("death", Frames("Enemies/goblin/goblin_death_anim_strip_6.png"), 12f, false));
        e.maxHp = 5; e.patrolSpeed = 1.5f; e.chaseSpeed = 3f; e.sightRange = 6f; e.loseRange = 9f;
        e.patrolRange = 3f; e.gold = 3; e.knockback = 3f; e.spriteFacesRight = true;
        e.attackRange = 1.4f; e.telegraph = 0.6f; e.recover = 1.5f;
        return SavePrefab(g, "Goblin");
    }


    static GameObject WaterGuardian(GameObject bubble, GameObject wave)
    {
        var g = new GameObject("WaterGuardian");
        g.layer = Layer("Enemy");
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Box(g, new Vector2(2.8f, 2.0f), new Vector2(0f, 1.1f), false);

        var v = Child("Visual", g.transform, new Vector2(0f, -0.125f));
        v.layer = g.layer;
        Sr(v, null, "Actors", 6);
        const string b = "Bosses/WaterGuardian/";
        var move = Seq(b + "Move/WaterGuardian_Move_", 4);
        var anim = Anim(v, "idle",
            Clip("idle", Seq(b + "Idle/WaterGuardian_Idle_", 4), 6f, true),
            Clip("tell", Seq(b + "Attack/WaterGuardian_Attack_", 4), 8f, true),
            Clip("run", move, 10f, true),
            Clip("jump", move, 8f, true),
            Clip("death", Seq(b + "Death/WaterGuardian_Death_", 4), 5f, false));

        var boss = g.AddComponent<BossController>();
        boss.displayName = "Thủ Hộ Nước";
        boss.bossIndex = 0;
        boss.maxHp = 18;
        boss.contactDamage = 1;
        boss.restTimes = new[] { 2.4f, 2.0f, 1.6f };
        boss.spriteFacesRight = true;
        boss.anim = anim;
        boss.playerMask = Mask("Player");

        var shot = bubble.GetComponent<Projectile>();
        var shock = wave.GetComponent<Projectile>();

        var leap = g.AddComponent<BossLeapSlam>();
        leap.minPhase = 0; leap.maxPhase = 2; leap.telegraph = 0.5f; leap.height = 3.5f; leap.airTime = 0.9f;
        leap.repeats = 1; leap.shockPrefab = shock; leap.shockSpeed = 7f; leap.cooldown = 4.5f; leap.recover = 1.2f;

        var volley1 = g.AddComponent<BossVolley>();
        volley1.minPhase = 0; volley1.maxPhase = 0; volley1.prefab = shot; volley1.telegraph = 0.5f;
        volley1.count = 1; volley1.waves = 1; volley1.spread = 0f; volley1.speed = 8f; volley1.lift = 22f;
        volley1.muzzleOffset = new Vector2(1.3f, 1.2f); volley1.cooldown = 5f;

        var volley3 = g.AddComponent<BossVolley>();
        volley3.minPhase = 1; volley3.maxPhase = 2; volley3.prefab = shot; volley3.telegraph = 0.5f;
        volley3.count = 3; volley3.waves = 1; volley3.spread = 12f; volley3.speed = 8.5f; volley3.lift = 18f;
        volley3.muzzleOffset = new Vector2(1.3f, 1.2f); volley3.cooldown = 5.5f;

        var leap2 = g.AddComponent<BossLeapSlam>();
        leap2.minPhase = 2; leap2.maxPhase = 2; leap2.telegraph = 0.5f; leap2.height = 3.5f; leap2.airTime = 0.8f;
        leap2.repeats = 2; leap2.gapBetween = 0.45f; leap2.shockPrefab = shock; leap2.shockSpeed = 7.5f; leap2.cooldown = 7f; leap2.recover = 1.4f;

        boss.attacks = new BossAttack[] { leap, volley1, volley3, leap2 };
        return SavePrefab(g, "WaterGuardian");
    }
}
