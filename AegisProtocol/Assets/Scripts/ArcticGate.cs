using UnityEngine;

public sealed class ArcticGate : MonoBehaviour
{
    [SerializeField] Transform leftPanel;
    [SerializeField] Transform rightPanel;
    [SerializeField] Renderer warningLamps;
    Vector3 leftClosed;
    Vector3 rightClosed;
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
        SetWarning(false);
    }

    public void SetWarning(bool lit) => warningLamps.enabled = lit;

    public void Open() => opening = true;

    void Update()
    {
        if (!opening) return;
        opened = Mathf.MoveTowards(opened, 1f, Time.deltaTime / 1.25f);
        float travel = Mathf.SmoothStep(0f, 0.48f, opened);
        leftPanel.localPosition = leftClosed - Vector3.forward * travel;
        rightPanel.localPosition = rightClosed + Vector3.forward * travel;
        if (opened >= 1f) opening = false;
    }
}
