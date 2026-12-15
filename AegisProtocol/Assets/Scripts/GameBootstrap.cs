using UnityEngine;

// Attach this script to an empty GameObject named "GameBootstrap" in the scene.
// It will auto-create all required managers and the Engineer on Play.
public class GameBootstrap : MonoBehaviour
{
    const float ReferenceAspect = 16f / 9f;
    const float ReferenceFieldOfView = 49f;
    Camera gameCamera;
    float lastCameraAspect;

    void Awake()
    {
        SpawnManager<GameMenu>("GameMenu"); // once: timeScale ve menu durumunu belirler
        SpawnManager<AegisAudio>("AegisAudio");
        SpawnManager<GameEconomy>("GameEconomy");
        SpawnManager<UIManager>("UIManager");
        SpawnManager<GameStateManager>("GameStateManager");
        SpawnManager<BuildingManager>("BuildingManager");
        SpawnManager<WaveManager>("WaveManager");
        SpawnGridManager();
        SpawnEngineer();
        SetupCamera();
        SetupLighting();
    }

    static void SpawnManager<T>(string goName) where T : MonoBehaviour
    {
        if (FindAnyObjectByType<T>() == null)
        {
            new GameObject(goName).AddComponent<T>();
        }
    }

    static void SpawnGridManager()
    {
        if (FindAnyObjectByType<GridManager>() == null)
        {
            GameObject gm = new GameObject("GridManager");
            gm.AddComponent<GridManager>();
        }
    }

    static void SpawnEngineer()
    {
        if (FindAnyObjectByType<EngineerController>() == null)
        {
            // Capsule placeholder until 3D model is imported
            GameObject eng = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            eng.name = "Engineer";
            eng.transform.localScale = new Vector3(0.6f, 0.5f, 0.6f);

            Renderer r = eng.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(r.sharedMaterial);
                r.material.color = new Color(0.95f, 0.76f, 0.19f); // Engineer Yellow
            }

            eng.AddComponent<EngineerController>();
        }
    }

    void SetupCamera()
    {
        Camera cam = gameCamera = Camera.main;
        if (cam == null) return;

        // Isometric-style top-down view covering full 16x10 grid
        // Izgara + portal + cekirdek ust HUD ile alt hotbar arasina sigar (16:9 icin hesaplandi)
        UpdateCameraFraming();
        cam.transform.position = new Vector3(8f, 12.5f, -3f);
        cam.transform.rotation = Quaternion.Euler(62f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(11, 25, 44, 255);
    }

    void LateUpdate() => UpdateCameraFraming();

    void UpdateCameraFraming()
    {
        if (gameCamera == null || Mathf.Approximately(lastCameraAspect, gameCamera.aspect)) return;
        lastCameraAspect = gameCamera.aspect;
        float horizontal = Camera.VerticalToHorizontalFieldOfView(ReferenceFieldOfView, ReferenceAspect);
        gameCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontal, Mathf.Min(lastCameraAspect, ReferenceAspect));
    }

    static void SetupLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.49f, 0.59f, 0.72f);
        foreach (Light light in FindObjectsByType<Light>())
        {
            if (light.type != LightType.Directional) continue;
            light.color = new Color(0.85f, 0.92f, 1f);
            light.intensity = 0.92f;
        }
    }
}
