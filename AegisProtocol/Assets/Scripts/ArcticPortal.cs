using UnityEngine;

public sealed class ArcticPortal : MonoBehaviour
{
    [SerializeField] Transform outerRing;
    [SerializeField] Transform innerRing;

    public void SetRings(Transform outer, Transform inner)
    {
        outerRing = outer;
        innerRing = inner;
    }

    void Update()
    {
        float time = Time.unscaledTime;
        outerRing.localRotation = Quaternion.AngleAxis(time * 28f, Vector3.right);
        innerRing.localRotation = Quaternion.AngleAxis(-time * 43f, Vector3.right);
        innerRing.localScale = Vector3.one * (1f + Mathf.Sin(time * 2.2f) * 0.035f);
    }
}
