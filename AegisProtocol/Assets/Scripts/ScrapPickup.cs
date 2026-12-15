using UnityEngine;

public class ScrapPickup : MonoBehaviour
{
    public int scrapAmount = 6;
    public float lifetime = 15f;    // GDD: disappears after 15 seconds
    public float blinkStart = 5f;   // GDD: blinks in final 5 seconds

    private float timer = 0f;
    private Renderer rend;
    private Transform visual;
    private Vector3 visualOrigin;
    private Vector3 visualScale;
    private Quaternion visualRotation;
    private float inverseHostHeight;
    private Transform collector;
    private Vector3 collectedFrom;
    private float collectTime;
    private bool collecting;
    private const float CollectionDuration = 0.24f;

    void Awake()
    {
        Renderer placeholder = GetComponent<Renderer>();
        GameObject art = ArcticEnvironment.Spawn("TechScrap", transform, transform.position);
        if (art != null)
        {
            if (placeholder != null) placeholder.enabled = false;
            visual = art.transform;
            visualOrigin = visual.localPosition;
            visualScale = visual.localScale;
            visualRotation = visual.localRotation;
            inverseHostHeight = 1f / transform.lossyScale.y;
            rend = art.GetComponent<Renderer>();
        }
        else
        {
            rend = placeholder;
            if (placeholder != null)
            {
                var properties = new MaterialPropertyBlock();
                var gold = new Color(1f, 0.84f, 0f);
                properties.SetColor("_Color", gold);
                properties.SetColor("_BaseColor", gold);
                placeholder.SetPropertyBlock(properties);
            }
        }
    }

    public void Initialize(int amount)
    {
        scrapAmount = amount;
    }

    void Update()
    {
        if (collecting)
        {
            AnimateCollection();
            return;
        }

        timer += Time.deltaTime;
        float remaining = lifetime - timer;
        if (visual != null)
        {
            visual.localRotation = visualRotation * Quaternion.Euler(0f, timer * 94f, Mathf.Sin(timer * 3.4f) * 7f);
            float height = (0.09f + Mathf.Sin(timer * 3.4f) * 0.055f) * inverseHostHeight;
            visual.localPosition = visualOrigin + Vector3.up * height;
        }

        // Auto-collect when Engineer is within 1 tile
        if (EngineerController.Instance != null)
        {
            Vector3 offset = transform.position - EngineerController.Instance.transform.position;
            offset.y = 0f;
            float dist = offset.magnitude;
            if (dist <= EngineerController.Instance.scrapPickupRange)
            {
                Collect(EngineerController.Instance.transform);
                return;
            }
        }

        // Blink in last 5 seconds
        if (remaining <= blinkStart && rend != null)
        {
            rend.enabled = Mathf.PingPong(Time.time * 6f, 1f) > 0.5f;
        }

        // Destroy when lifetime ends
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    void Collect(Transform engineer)
    {
        collecting = true;
        if (GameEconomy.Instance != null)
            GameEconomy.Instance.AddScrap(scrapAmount);

        AegisAudio.Play("scrap", 0.6f);
        if (visual == null)
        {
            Destroy(gameObject);
            return;
        }

        collector = engineer;
        collectedFrom = visual.position;
        if (rend != null) rend.enabled = true;
        if (TryGetComponent(out Collider pickupCollider)) pickupCollider.enabled = false;
    }

    void AnimateCollection()
    {
        collectTime += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(collectTime / CollectionDuration);
        if (collector == null || progress >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        float ease = Mathf.SmoothStep(0f, 1f, progress);
        Vector3 target = collector.position + Vector3.up * 0.24f;
        visual.position = Vector3.LerpUnclamped(collectedFrom, target, ease)
            + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 0.24f);
        visual.Rotate(Vector3.up, Time.unscaledDeltaTime * 540f, Space.World);
        visual.localScale = visualScale * Mathf.Lerp(1f, 0.12f, ease);
    }
}
