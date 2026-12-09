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
    bool opening;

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

    public void Open() => opening = true;

    void Update()
    {
        if (warningLamps.enabled)
        {
            float warningPulse = 0.30f + Mathf.Sin(Time.time * 12f) * 0.20f;
            float gain = Mathf.Lerp(warningPulse, 0.10f, opened) + (opening ? 0.25f : 0f);
            lampProperties.SetVector(LightId, new Vector4(gain, 0f, 0f, 0f));
            warningLamps.SetPropertyBlock(lampProperties);
        }

        if (!opening) return;
        opened = Mathf.MoveTowards(opened, 1f, Time.deltaTime / 1.25f);
        float travel = Mathf.SmoothStep(0f, 0.48f, opened);
        leftPanel.localPosition = leftClosed - Vector3.forward * travel;
        rightPanel.localPosition = rightClosed + Vector3.forward * travel;
        if (opened >= 1f) opening = false;
    }
}
