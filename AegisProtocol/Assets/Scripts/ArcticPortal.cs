using UnityEngine;

public sealed class ArcticPortal : MonoBehaviour
{
    [SerializeField] Transform outerRing;
    [SerializeField] Transform innerRing;
    static readonly int LightId = Shader.PropertyToID("_VisualLight");
    Quaternion outerRest;
    Quaternion innerRest;
    Vector3 outerScale;
    Vector3 innerScale;
    Renderer innerSurface;
    MaterialPropertyBlock properties;

    public void SetRings(Transform outer, Transform inner)
    {
        outerRing = outer;
        innerRing = inner;
    }

    void Awake()
    {
        outerRest = outerRing.localRotation;
        innerRest = innerRing.localRotation;
        outerScale = outerRing.localScale;
        innerScale = innerRing.localScale;
        innerSurface = innerRing.GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();
        innerSurface.GetPropertyBlock(properties);
    }

    void Update()
    {
        float time = Time.unscaledTime;
        float pulse = Mathf.Sin(time * 2.2f);
        outerRing.localRotation = outerRest * Quaternion.AngleAxis(time * 28f, Vector3.right);
        innerRing.localRotation = innerRest * Quaternion.AngleAxis(-time * 43f, Vector3.right);
        outerRing.localScale = outerScale * (1f - pulse * 0.017f);
        innerRing.localScale = innerScale * (1f + pulse * 0.045f);
        properties.SetVector(LightId, new Vector4(0.28f + pulse * 0.23f, 0f, 0f, 0f));
        innerSurface.SetPropertyBlock(properties);
    }
}
