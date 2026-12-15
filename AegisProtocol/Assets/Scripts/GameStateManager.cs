using UnityEngine;

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }
    private bool isGameOver;
    private bool isVictory;
    public bool IsEnded => isGameOver || isVictory;

    private GameEconomy economy;
    private GUIStyle titleStyle;
    private GUIStyle summaryStyle;
    private GUIStyle buttonStyle;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        economy = GameEconomy.Instance;
        if (economy != null) economy.OnGameOver += HandleGameOver;
    }

    public void HandleVictory() => Finish(true);
    void HandleGameOver() => Finish(false);

    void Finish(bool victory)
    {
        if (IsEnded) return;
        isVictory = victory;
        isGameOver = !victory;
        AegisAudio.Play(victory ? "victory" : "game_over", 0.9f, false);
        if (economy != null) economy.SaveHighScore();
        Time.timeScale = 0f;
    }

    void OnGUI()
    {
        if (!IsEnded) return;
        EnsureStyles();
        Matrix4x4 previousMatrix = GUI.matrix;
        int previousDepth = GUI.depth;
        GUI.depth = -50;
        float scale = ArcticUI.Scale(560f, 488f);
        GUI.matrix = ArcticUI.Matrix(scale);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        ArcticUI.Fill(new Rect(0f, 0f, width, height), ArcticUI.Alpha(ArcticUI.DeepShadow, 0.64f));

        var panel = new Rect((width - 476f) * 0.5f, (height - 320f) * 0.5f, 476f, 320f);
        Color accent = isVictory ? ArcticUI.GridCyan : ArcticUI.Gate;
        ArcticUI.Panel(panel, accent, 0.98f);
        titleStyle.normal.textColor = accent;
        GUI.Label(new Rect(panel.x, panel.y + 16f, panel.width, 56f), isVictory ? "ZAFER" : "OYUN BİTTİ", titleStyle);

        WaveManager wave = WaveManager.Instance;
        int waveCount = wave != null ? wave.TotalWaves : 0;
        int reached = wave != null ? wave.currentWaveIndex : 0;
        DrawRow(panel, 80f, $"Ulaşılan dalga  {reached}/{waveCount}", ArcticUI.PolarSnow);
        DrawRow(panel, 113f, $"Toplam skor  {(economy != null ? economy.totalScore : 0)}", ArcticUI.PolarSnow);
        DrawRow(panel, 146f, $"En yüksek skor  {GameEconomy.HighScore}", ArcticUI.Engineer);
        if (economy != null)
        {
            DrawRow(panel, 181f, $"Çekirdek  {economy.coreHealth}/{economy.maxCoreHealth}   ·   Scrap  {economy.currentScrap}", ArcticUI.PolarSnow);
            string details = $"Tamamlanan dalga  {economy.lastCommitWave}";
            if (economy.IsNewHighScore) details += "   ·   Yeni rekor";
            DrawRow(panel, 210f, details, ArcticUI.Engineer);
        }

        if (ArcticUI.Button(new Rect(panel.x + 24f, panel.y + 260f, 205f, 42f),
                "Yeniden Başlat", buttonStyle, accent, true))
            GameMenu.Reload(true);
        if (ArcticUI.Button(new Rect(panel.xMax - 229f, panel.y + 260f, 205f, 42f),
                "Ana Menü", buttonStyle, ArcticUI.GridCyan))
            GameMenu.Reload(false);

        GUI.matrix = previousMatrix;
        GUI.depth = previousDepth;
    }

    void DrawRow(Rect panel, float offset, string content, Color tint)
    {
        summaryStyle.normal.textColor = tint;
        GUI.Label(new Rect(panel.x + 14f, panel.y + offset, panel.width - 28f, 29f), content, summaryStyle);
    }

    void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = ArcticUI.Label(40, TextAnchor.MiddleCenter, true);
        summaryStyle = ArcticUI.Label(18, TextAnchor.MiddleCenter, true);
        buttonStyle = ArcticUI.ButtonStyle(17);
    }

    void OnDestroy()
    {
        if (economy != null) economy.OnGameOver -= HandleGameOver;
    }
}
