using UnityEngine;
using UnityEngine.SceneManagement;

// Baslangic menusu, ESC ile acilan duraklatma menusu, Kontroller / Ses / Credits ekranlari (OnGUI).
// Menu aciksa Time.timeScale = 0 olur; BuildingManager, EngineerController ve WaveManager
// GameMenu.IsMenuOpen'a bakarak girdiyi yok sayar.
[DefaultExecutionOrder(-100)]
public class GameMenu : MonoBehaviour
{
    public static GameMenu Instance { get; private set; }

    // "Tekrar Oyna" / "Yeniden Baslat" sonrasi sahne yeniden yuklenir; baslangic menusu atlanir.
    public static bool skipMenuOnce = false;

    private enum Screen_ { None, Start, Pause, Controls, Audio, Credits }
    private Screen_ screen = Screen_.Start;
    private Screen_ backTarget = Screen_.Start;

    public static bool IsMenuOpen => Instance != null && Instance.screen != Screen_.None;
    public static bool BlocksGameplay => IsMenuOpen ||
        (GameStateManager.Instance != null && GameStateManager.Instance.IsEnded);

    private GUIStyle titleStyle, subStyle, bodyStyle, buttonStyle, headStyle;
    private bool stylesReady = false;
    private float volume = 0.8f;
    private Vector2 creditsScroll;
    private float screenOpenedAt;
    private Screen_? queuedScreen;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        volume = PlayerPrefs.GetFloat("aegis_volume", 0.8f);
        AudioListener.volume = volume;

        SetScreen(skipMenuOnce ? Screen_.None : Screen_.Start);
        skipMenuOnce = false;
    }

    void Update()
    {
        if (queuedScreen.HasValue)
        {
            SetScreen(queuedScreen.Value);
            queuedScreen = null;
        }
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (GameStateManager.Instance != null && GameStateManager.Instance.IsEnded) return;

        TogglePauseOrBack();
    }

    void TogglePauseOrBack()
    {
        switch (screen)
        {
            case Screen_.None:
                SetScreen(Screen_.Pause);
                break;
            case Screen_.Pause:
                Resume();
                break;
            case Screen_.Controls:
            case Screen_.Audio:
            case Screen_.Credits:
                SaveAudioSettings();
                SetScreen(backTarget);
                break;
                // Start menusunde ESC bir sey yapmaz
        }
    }

    void SetScreen(Screen_ next)
    {
        screen = next;
        screenOpenedAt = Time.unscaledTime;
        Time.timeScale = screen == Screen_.None ? 1f : 0f;
    }

    void Resume() => SetScreen(Screen_.None);
    void Back()
    {
        SaveAudioSettings();
        queuedScreen = backTarget;
    }

    void SaveAudioSettings()
    {
        if (screen == Screen_.Audio) PlayerPrefs.Save();
    }

    void Open(Screen_ next)
    {
        backTarget = screen;
        queuedScreen = next;
    }

    internal static void Reload(bool startImmediately)
    {
        skipMenuOnce = startImmediately;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Instance == this) Time.timeScale = 1f;
    }

    // ─── OnGUI ──────────────────────────────────────────────────
    void OnGUI()
    {
        if (screen == Screen_.None) return;
        EnsureStyles();
        int previousDepth = GUI.depth;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.depth = -100;
        float scale = ArcticUI.Scale(580f, 556f);
        GUI.matrix = ArcticUI.Matrix(scale);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        ArcticUI.Fill(new Rect(0f, 0f, width, height), ArcticUI.Alpha(ArcticUI.DeepShadow, 0.73f));
        for (int x = 1; x < 12; x++)
            ArcticUI.Fill(new Rect(width * x / 12f, 0f, 1f, height), ArcticUI.Alpha(ArcticUI.GridCyan, 0.08f));
        for (int y = 1; y < 9; y++)
            ArcticUI.Fill(new Rect(0f, height * y / 9f, width, 1f), ArcticUI.Alpha(ArcticUI.GridCyan, 0.08f));

        float slide = Mathf.SmoothStep(10f, 0f, (Time.unscaledTime - screenOpenedAt) / 0.20f);
        var panel = new Rect((width - 516f) * 0.5f, (height - 510f) * 0.5f + slide, 516f, 510f);
        ArcticUI.Panel(panel, ArcticUI.GridCyan, 0.97f);
        var area = new Rect(panel.x + 28f, panel.y + 18f, panel.width - 56f, panel.height - 36f);
        using (new GUILayout.AreaScope(area))
        {
            switch (screen)
            {
                case Screen_.Start: DrawStart(); break;
                case Screen_.Pause: DrawPause(); break;
                case Screen_.Controls: DrawControls(); break;
                case Screen_.Audio: DrawAudio(); break;
                case Screen_.Credits: DrawCredits(); break;
            }
        }
        GUI.matrix = previousMatrix;
        GUI.depth = previousDepth;
    }

    bool Btn(string text)
    {
        Rect area = GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true));
        return ArcticUI.Button(area, text, buttonStyle, ArcticUI.GridCyan, text == "Oyuna Başla" || text == "Devam Et");
    }

    void DrawStart()
    {
        GUILayout.FlexibleSpace();
        titleStyle.normal.textColor = ArcticUI.PolarSnow;
        GUILayout.Label("AEGIS PROTOCOL", titleStyle);
        subStyle.normal.textColor = ArcticUI.GridCyan;
        GUILayout.Label("Kutup Karakolu Savunması", subStyle);
        if (GameEconomy.HighScore > 0)
        {
            subStyle.normal.textColor = ArcticUI.PlasmaCore;
            GUILayout.Label($"Yüksek Skor: {GameEconomy.HighScore}", subStyle);
        }
        GUILayout.Space(12);

        // Oyunun amaci, kazanma ve kaybetme kosullari (odev: amac oyuncuya acikca aktarilmali)
        var goalStyle = new GUIStyle(bodyStyle) { fontSize = 13, alignment = TextAnchor.UpperCenter };
        goalStyle.normal.textColor = ArcticUI.PolarSnow;
        GUILayout.Label(
            "AMAÇ: Enerji Çekirdeğini 7 dalga boyunca koru.\n" +
            "Kule kur, tamir et, yükselt; düşen hurdaları topla.\n" +
            "KAZAN: 7 dalgayı temizle  •  KAYBET: Çekirdek canı 0\n" +
            "SKOR: Her öldürülen yaratık puan kazandırır.",
            goalStyle);
        GUILayout.Space(12);

        if (Btn("Oyuna Başla")) queuedScreen = Screen_.None;
        GUILayout.Space(8);
        if (Btn("Kontroller")) Open(Screen_.Controls);
        GUILayout.Space(8);
        if (Btn("Ses Ayarları")) Open(Screen_.Audio);
        GUILayout.Space(8);
        if (Btn("Credits")) Open(Screen_.Credits);
        GUILayout.FlexibleSpace();
    }

    void DrawPause()
    {
        GUILayout.FlexibleSpace();
        titleStyle.normal.textColor = Color.white;
        GUILayout.Label("DURAKLATILDI", titleStyle);
        GUILayout.Space(28);

        if (Btn("Devam Et")) queuedScreen = Screen_.None;
        GUILayout.Space(8);
        if (Btn("Kontroller")) Open(Screen_.Controls);
        GUILayout.Space(8);
        if (Btn("Ses Ayarları")) Open(Screen_.Audio);
        GUILayout.Space(8);
        if (Btn("Yeniden Başlat")) Reload(true);
        GUILayout.Space(8);
        if (Btn("Ana Menü")) Reload(false);
        GUILayout.FlexibleSpace();
    }

    void DrawControls()
    {
        GUILayout.FlexibleSpace();
        headStyle.normal.textColor = ArcticUI.GridCyan;
        GUILayout.Label("KONTROLLER", headStyle);
        GUILayout.Space(10);
        bodyStyle.normal.textColor = Color.white;
        GUILayout.Label(
            "WASD / Ok tuşları  —  Mühendisi hareket ettir\n" +
            "1 / 2 / 3  —  Machine Gun / Slow Tower / Laser Turret seç\n" +
            "Sol Tık  —  Seçili kuleyi inşa et (mühendise en fazla 2 kare)\n" +
            "Sağ Tık  —  Seçimi iptal et\n" +
            "R (basılı tut 1,5 sn)  —  Yakındaki kuleyi tamir et\n" +
            "E  —  Kuleyi Lv.2'ye yükselt\n" +
            "X  —  Kuleyi sat (toplam yatırımın %60'ı iade)\n" +
            "Space  —  Hazırlık süresini atla, dalgayı başlat\n" +
            "ESC  —  Duraklat / Menü\n\n" +
            "Hurdaya 1 kare yaklaşınca otomatik toplanır; 15 sn sonra kaybolur.",
            bodyStyle);
        GUILayout.Space(16);
        if (Btn("Geri")) Back();
        GUILayout.FlexibleSpace();
    }

    void DrawAudio()
    {
        GUILayout.FlexibleSpace();
        headStyle.normal.textColor = ArcticUI.GridCyan;
        GUILayout.Label("SES AYARLARI", headStyle);
        GUILayout.Space(16);
        bodyStyle.normal.textColor = Color.white;
        GUILayout.Label($"Ana Ses: %{Mathf.RoundToInt(volume * 100f)}", bodyStyle);

        float nv = GUILayout.HorizontalSlider(volume, 0f, 1f, GUILayout.Height(24));
        if (!Mathf.Approximately(nv, volume))
        {
            volume = nv;
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("aegis_volume", volume);
        }

        GUILayout.Space(24);
        if (Btn("Geri")) Back();
        GUILayout.FlexibleSpace();
    }

    void DrawCredits()
    {
        headStyle.normal.textColor = ArcticUI.GridCyan;
        GUILayout.Space(10);
        GUILayout.Label("CREDITS", headStyle);
        GUILayout.Space(6);

        creditsScroll = GUILayout.BeginScrollView(creditsScroll, GUILayout.Height(340));
        bodyStyle.normal.textColor = Color.white;
        GUILayout.Label(
            "Tasarım ve Kod: Murat Aydoğan & Kerem Yıldız\n" +
            "Oyun Motoru: Unity\n\n" +
            "3D Modeller: AegisProtocol için Unity'de kodla üretildi.\n" +
            "Savunma kuleleri, buz yaratıkları, mühendis, enerji çekirdeği ve buz kayası.\n\n" +
            "Ses: AegisProtocol için kodla üretilen özgün sesler.\n" +
            "15 ses efekti, rüzgâr ambiyansı ve üç aşamalı müzik\n" +
            "özgün seslerden üretildi.",
            bodyStyle);
        GUILayout.EndScrollView();

        GUILayout.Space(10);
        if (Btn("Geri")) Back();
    }

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 48, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        subStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        headStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft, wordWrap = true };
        buttonStyle = ArcticUI.ButtonStyle(19);
    }
}
