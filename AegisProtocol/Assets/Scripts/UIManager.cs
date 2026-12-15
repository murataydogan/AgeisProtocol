using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    const float TipDuration = 3.4f;
    static readonly string[] FirstWaveTips =
    {
        "[1] Kule seç. Mühendise yakın, boş bir kareye sol tıkla.",
        "Scrap toplamak için düşmanların bıraktığı hurdaya yaklaş.",
        "Hasarlı bir kuleye yaklaş ve tamir için [R] tuşuna basılı tut.",
        "Yakındaki bir kuleyi Lv.2 yapmak için [E] tuşuna bas."
    };

    static readonly string[] TurretNames = { "Machine Gun", "Slow Tower", "Laser Turret" };
    static readonly Color[] TurretAccents = { ArcticUI.Engineer, ArcticUI.GridCyan, ArcticUI.Portal };

    GameEconomy economy;
    GUIStyle label;
    GUIStyle center;
    GUIStyle emphasis;
    GUIStyle hotbarButton;
    float alertTimer;
    string alertMessage;
    int lastCoreHP;
    float coreHitTimer;
    int recentLoss;
    float floatTimer;
    int floatDmg;
    float displayScore;
    float countRate = 400f;
    int seenCommit;
    float bannerTimer;
    string bannerText;
    float tutorialElapsed;
    int tutorialIndex = -1;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        economy = GameEconomy.Instance;
        if (economy == null) return;
        lastCoreHP = economy.coreHealth;
        displayScore = economy.totalScore;
        economy.OnCoreHealthChanged += OnCoreHealthChanged;
    }

    void OnDestroy()
    {
        if (economy != null) economy.OnCoreHealthChanged -= OnCoreHealthChanged;
    }

    void OnCoreHealthChanged(int hp)
    {
        int damage = lastCoreHP - hp;
        lastCoreHP = hp;
        if (damage <= 0) return;

        recentLoss = coreHitTimer > 0f ? recentLoss + damage : damage;
        coreHitTimer = 1.5f;
        floatDmg = damage;
        floatTimer = 1f;
    }

    void Update()
    {
        float delta = GameMenu.IsMenuOpen ? 0f : Time.unscaledDeltaTime;
        coreHitTimer = Mathf.Max(0f, coreHitTimer - delta);
        floatTimer = Mathf.Max(0f, floatTimer - delta);
        alertTimer = Mathf.Max(0f, alertTimer - Time.deltaTime);
        bannerTimer = Mathf.Max(0f, bannerTimer - delta);

        if (economy != null)
        {
            if (economy.commitCounter != seenCommit)
            {
                seenCommit = economy.commitCounter;
                countRate = Mathf.Max(150f, (economy.totalScore - displayScore) / 1.5f);
                bannerText = $"Dalga {economy.lastCommitWave} Tamamlandı  +{economy.lastWaveCommit}";
                bannerTimer = 3f;
            }
            displayScore = Mathf.MoveTowards(displayScore, economy.totalScore, countRate * delta);
        }

        tutorialIndex = -1;
        if (!GameMenu.BlocksGameplay && WaveManager.Instance != null && WaveManager.Instance.currentWaveIndex == 1
            && tutorialElapsed < FirstWaveTips.Length * TipDuration)
        {
            tutorialIndex = Mathf.FloorToInt(tutorialElapsed / TipDuration);
            tutorialElapsed += Time.deltaTime;
        }
    }

    public void ShowWarningAlert(string message, float duration = 4f)
    {
        alertMessage = message;
        alertTimer = duration;
    }

    static float HudScale => ArcticUI.Scale(800f, 500f);
    static Rect TopBar(float width) => new Rect((width - 704f) * 0.5f, 7f, 704f, 51f);
    static Rect Hotbar(float width, float height) => new Rect((width - 728f) * 0.5f, height - 76f, 728f, 68f);

    static Rect InteractionPanel(float width, float height, TurretController turret)
    {
        Camera camera = Camera.main;
        if (turret == null || camera == null) return Rect.zero;
        Vector3 point = camera.WorldToScreenPoint(turret.transform.position + Vector3.up * 1.8f);
        if (point.z <= 0f) return Rect.zero;
        float scale = HudScale;
        float x = Mathf.Clamp(point.x / scale - 128f, 6f, width - 262f);
        float y = Mathf.Clamp(height - point.y / scale - 150f, 98f, height - 253f);
        return new Rect(x, y, 256f, 132f);
    }

    public bool IsPointerOverUI(Vector3 mousePos)
    {
        if (GameMenu.BlocksGameplay) return true;
        float scale = HudScale;
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        var p = new Vector2(mousePos.x / scale, height - mousePos.y / scale);
        TurretController target = EngineerController.Instance != null ? EngineerController.Instance.InteractionTarget : null;
        return TopBar(width).Contains(p) || Hotbar(width, height).Contains(p)
            || InteractionPanel(width, height, target).Contains(p)
            || (tutorialIndex >= 0 && TutorialPanel(width, height).Contains(p));
    }

    void OnGUI()
    {
        if (GameMenu.IsMenuOpen || economy == null) return;
        EnsureStyles();
        Matrix4x4 previousMatrix = GUI.matrix;
        int previousDepth = GUI.depth;
        GUI.depth = 0;
        float scale = HudScale;
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUI.matrix = ArcticUI.Matrix(scale);
        DrawCoreFeedback(width, height, scale);
        DrawTopHUD(TopBar(width));
        if (GameStateManager.Instance == null || !GameStateManager.Instance.IsEnded)
        {
            var engineer = EngineerController.Instance;
            TurretController turret = engineer != null ? engineer.InteractionTarget : null;
            DrawBottomHotbar(Hotbar(width, height), turret != null);
            Rect panel = InteractionPanel(width, height, turret);
            if (panel.width > 0f) DrawInteractionPanel(panel, engineer, turret);
            if (tutorialIndex >= 0) DrawTutorial(TutorialPanel(width, height));
        }

        DrawNotifications(width, height);
        GUI.matrix = previousMatrix;
        GUI.depth = previousDepth;
    }

    void DrawTopHUD(Rect area)
    {
        ArcticUI.Panel(area, ArcticUI.GridCyan);
        WaveManager wave = WaveManager.Instance;
        int pending = economy.wavePendingScore;
        Text(new Rect(area.x + 12f, area.y + 5f, 124f, 39f), $"{economy.currentScrap} Scrap", emphasis, ArcticUI.Engineer);
        Text(new Rect(area.x + 134f, area.y + 6f, 105f, 38f),
            $"Dalga {wave?.currentWaveIndex ?? 1}/{wave?.TotalWaves ?? 0}", center, ArcticUI.GridCyan);
        Text(new Rect(area.center.x - 106f, area.y + 2f, 212f, 26f),
            $"SKOR  {Mathf.RoundToInt(displayScore)}", emphasis, ArcticUI.PolarSnow);
        Text(new Rect(area.center.x - 74f, area.y + 26f, 148f, 20f), $"+{pending}", center, ArcticUI.GridCyan);

        string phase = wave != null && wave.isPrepPhase ? $"Hazırlık {Mathf.Max(0, Mathf.CeilToInt(wave.prepTimer))} sn" : "Dalga aktif";
        if (GameStateManager.Instance != null && GameStateManager.Instance.IsEnded) phase = "Görev bitti";
        Text(new Rect(area.xMax - 256f, area.y + 6f, 105f, 38f), phase, center, ArcticUI.PolarSnow);
        var core = new Rect(area.xMax - 150f, area.y + 4f, 140f, 25f);
        Text(core, $"Çekirdek {economy.coreHealth}/{economy.maxCoreHealth}", center, ArcticUI.PolarSnow);
        ArcticUI.Bar(new Rect(core.x, area.y + 33f, core.width, 6f),
            economy.maxCoreHealth > 0 ? (float)economy.coreHealth / economy.maxCoreHealth : 0f,
            coreHitTimer > 0f || economy.coreHealth <= economy.maxCoreHealth * 0.3f ? ArcticUI.Gate : ArcticUI.PlasmaCore);
    }

    void DrawBottomHotbar(Rect area, bool inRange)
    {
        ArcticUI.Panel(area, ArcticUI.GridCyan);
        var building = BuildingManager.Instance;
        for (int i = 0; i < TurretNames.Length; i++)
        {
            var type = (TurretType)i;
            int cost = TurretController.BuildCost(type);
            bool affordable = economy.CanAfford(cost);
            bool selected = building != null && building.selectedTurretType == type;
            var slot = new Rect(area.x + 8f + i * 144f, area.y + 7f, 138f, 54f);
            string price = affordable ? $"{cost} Scrap" : $"{cost} Scrap · Yetersiz";
            if (ArcticUI.Button(slot, $"[{i + 1}] {TurretNames[i]}\n{price}", hotbarButton,
                    affordable ? TurretAccents[i] : ArcticUI.Gate, selected) && building != null)
            {
                if (selected) building.DeselectTurret();
                else building.SelectTurret(type);
            }
        }

        float x = area.x + 446f;
        Text(new Rect(x, area.y + 5f, 274f, 20f), "[R] Tamir   [E] Yükselt   [X] Sat", label, ArcticUI.PolarSnow);
        Text(new Rect(x, area.y + 24f, 274f, 20f), "[Space] Dalgayı erken başlat", label, ArcticUI.GridCyan);
        Text(new Rect(x, area.y + 43f, 274f, 20f),
            inRange ? "Sol tık: İnşa   Sağ tık: İptal" : "Etkileşim için bir kuleye yaklaş.", label, ArcticUI.PolarSnow);
    }

    void DrawInteractionPanel(Rect area, EngineerController engineer, TurretController turret)
    {
        ArcticUI.Panel(area, ArcticUI.GridCyan);
        var durability = turret.durability;
        float durabilityRatio = durability != null && durability.maxDurability > 0f
            ? durability.currentDurability / durability.maxDurability : 0f;
        float x = area.x + 10f;
        float width = area.width - 20f;
        Text(new Rect(x, area.y + 5f, width, 21f), $"{TurretNames[(int)turret.turretType]}  Lv.{turret.level}", center, ArcticUI.GridCyan);
        Text(new Rect(x, area.y + 26f, width, 18f),
            $"Dayanıklılık  {durabilityRatio:P0}", label, ArcticUI.PolarSnow);
        ArcticUI.Bar(new Rect(x, area.y + 46f, width, 5f), durabilityRatio,
            durabilityRatio < 0.3f ? ArcticUI.Gate : ArcticUI.GridCyan);
        Text(new Rect(x, area.y + 55f, width, 18f),
            $"[R] Tamir · {turret.repairCost} Scrap · {engineer.repairHoldTimeRequired:0.0} sn", label,
            economy.CanAfford(turret.repairCost) ? ArcticUI.PolarSnow : ArcticUI.Gate);
        Text(new Rect(x, area.y + 73f, width, 18f),
            turret.level < 2 ? $"[E] Yükselt · {turret.upgradeCost} Scrap" : "Lv.2 · En yüksek seviye", label,
            turret.level < 2 && !economy.CanAfford(turret.upgradeCost) ? ArcticUI.Gate : ArcticUI.PolarSnow);
        Text(new Rect(x, area.y + 91f, width, 18f), $"[X] Sat · +{turret.SellRefund} Scrap (%{TurretController.SellRefundRate * 100f:0})",
            label, ArcticUI.Engineer);
        if (engineer.RepairProgress > 0f)
            ArcticUI.Bar(new Rect(x, area.y + 115f, width, 6f), engineer.RepairProgress, ArcticUI.Engineer);
    }

    static Rect TutorialPanel(float width, float height) => new Rect((width - 520f) * 0.5f, height - 109f, 520f, 28f);

    void DrawTutorial(Rect area)
    {
        ArcticUI.Panel(area, ArcticUI.Engineer, 0.87f);
        Text(area, FirstWaveTips[tutorialIndex], center, ArcticUI.PolarSnow);
    }

    void DrawNotifications(float width, float height)
    {
        if (bannerTimer > 0f)
        {
            var area = new Rect((width - 350f) * 0.5f, height - 147f, 350f, 32f);
            float fade = Mathf.Clamp01(bannerTimer / 0.8f);
            ArcticUI.Fill(area, ArcticUI.Alpha(ArcticUI.DeepShadow, 0.85f * fade));
            Text(area, bannerText, emphasis, ArcticUI.Alpha(ArcticUI.GridCyan, fade));
        }
        if (alertTimer > 0f)
        {
            var area = new Rect((width - 346f) * 0.5f, coreHitTimer > 0f ? 98f : 65f, 346f, 30f);
            ArcticUI.Panel(area, ArcticUI.Gate);
            Text(area, alertMessage, emphasis, ArcticUI.PolarSnow);
        }
    }

    void DrawCoreFeedback(float width, float height, float scale)
    {
        if (coreHitTimer > 0f)
        {
            float fade = Mathf.Clamp01(coreHitTimer / 0.45f);
            Color glow = ArcticUI.Alpha(ArcticUI.Gate, 0.44f * fade);
            const float edge = 12f;
            ArcticUI.Fill(new Rect(0f, 0f, width, edge), glow);
            ArcticUI.Fill(new Rect(0f, height - edge, width, edge), glow);
            ArcticUI.Fill(new Rect(0f, edge, edge, height - edge * 2f), glow);
            ArcticUI.Fill(new Rect(width - edge, edge, edge, height - edge * 2f), glow);
            var area = new Rect((width - 346f) * 0.5f, 63f, 346f, 30f);
            ArcticUI.Fill(area, ArcticUI.Alpha(ArcticUI.DeepShadow, 0.92f * fade));
            ArcticUI.Fill(new Rect(area.x, area.y, 2f, area.height), ArcticUI.Alpha(ArcticUI.Gate, fade));
            Text(area, $"ÇEKİRDEK SALDIRI ALTINDA! -{recentLoss} HP",
                emphasis, ArcticUI.Alpha(ArcticUI.PolarSnow, fade));
        }

        Camera camera = Camera.main;
        Transform core = GridManager.Instance != null ? GridManager.Instance.coreTransform : null;
        if (floatTimer <= 0f || camera == null || core == null) return;
        Vector3 point = camera.WorldToScreenPoint(core.position + Vector3.up * 1.5f);
        if (point.z <= 0f) return;
        var damageLabel = new Rect(point.x / scale - 55f, height - point.y / scale - (1f - floatTimer) * 48f, 110f, 28f);
        Text(damageLabel, $"-{floatDmg}", emphasis, ArcticUI.Alpha(ArcticUI.Gate, Mathf.Clamp01(floatTimer * 1.5f)));
    }

    static void Text(Rect area, string text, GUIStyle style, Color tint)
    {
        style.normal.textColor = tint;
        GUI.Label(area, text, style);
    }

    void EnsureStyles()
    {
        if (label != null) return;
        label = ArcticUI.Label(13, TextAnchor.MiddleLeft);
        center = ArcticUI.Label(13, TextAnchor.MiddleCenter, true);
        emphasis = ArcticUI.Label(16, TextAnchor.MiddleCenter, true);
        hotbarButton = ArcticUI.ButtonStyle(13);
    }
}
