using UnityEngine;

public sealed class ArcticGate : MonoBehaviour
{
    [SerializeField] Transform leftPanel;
    [SerializeField] Transform rightPanel;
    [SerializeField] Renderer warningLamps;
    static readonly int LightId = Shader.PropertyToID("_VisualLight");
    Vector3 leftClosed;
    Vector3 rightClosed;
    MaterialPropertyBlock lampProperties;
    float opened;
    public const float Duration = 1.25f;

    public void Configure(Transform left, Transform right, Renderer lamps)
    {
        leftPanel = left;
        rightPanel = right;
        warningLamps = lamps;
    }

    void Awake()
    {
        leftClosed = leftPanel.localPosition;
        rightClosed = rightPanel.localPosition;
        lampProperties = new MaterialPropertyBlock();
        warningLamps.GetPropertyBlock(lampProperties);
        SetWarning(false);
    }

    public void SetWarning(bool lit) => warningLamps.enabled = lit;



    void Update()
    {
        if (warningLamps.enabled)
        {
            float warningPulse = 0.30f + Mathf.Sin(Time.time * 12f) * 0.20f;
            float gain = Mathf.Lerp(warningPulse, 0.10f, opened) + (opened > 0f && opened < 1f ? 0.25f : 0f);
            lampProperties.SetVector(LightId, new Vector4(gain, 0f, 0f, 0f));
            warningLamps.SetPropertyBlock(lampProperties);
        }

    }

    public void SetProgress(float progress)
    {
        opened = Mathf.Clamp01(progress);
        float travel = Mathf.SmoothStep(0f, 0.48f, opened);
        leftPanel.localPosition = leftClosed - Vector3.forward * travel;
        rightPanel.localPosition = rightClosed + Vector3.forward * travel;

    }
}
