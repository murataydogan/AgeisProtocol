using UnityEngine;

public sealed class ArcticModelMotion : MonoBehaviour
{
    enum Model
    {
        Engineer, Swarmer, Stalker, Brute, MachineGun, SlowTower, Laser, Core
    }

    static readonly int PoseId = Shader.PropertyToID("_VisualPose");
    static readonly int LightId = Shader.PropertyToID("_VisualLight");

    Model model;
    Transform host;
    Renderer surface;
    MaterialPropertyBlock properties;
    EnemyAI enemy;
    EngineerController engineer;
    TurretController turret;
    GameEconomy economy;
    Vector3 restPosition;
    Quaternion restRotation;
    Vector3 lastPosition;
    Vector4 lastPose;
    Vector4 lastLight;
    float phase;
    float moving;
    float health;
    float hitUntil;
    float auraBlend;
    float upgradeTime = float.NegativeInfinity;
    int level;
    bool wasBroken;

    public static void Attach(GameObject visual, GameObject owner, string modelName, Renderer surface)
    {
        Model kind;
        switch (modelName)
        {
            case "engineer": kind = Model.Engineer; break;
            case "enemy_swarmer": kind = Model.Swarmer; break;
            case "enemy_stalker": kind = Model.Stalker; break;
            case "enemy_brute": kind = Model.Brute; break;
            case "turret_machinegun": kind = Model.MachineGun; break;
            case "turret_slow": kind = Model.SlowTower; break;
            case "turret_laser": kind = Model.Laser; break;
            case "core": kind = Model.Core; break;
            default: return;
        }

        var motion = visual.AddComponent<ArcticModelMotion>();
        motion.model = kind;
        motion.host = owner.transform;
        motion.surface = surface;
        motion.restPosition = visual.transform.localPosition;
        motion.restRotation = visual.transform.localRotation;
        motion.lastPosition = owner.transform.position;
        motion.enemy = owner.GetComponent<EnemyAI>();
        motion.engineer = owner.GetComponent<EngineerController>();
        motion.turret = owner.GetComponent<TurretController>();
        if (kind == Model.Core) motion.economy = GameEconomy.Instance;
        motion.health = motion.ReadHealth();
        motion.level = motion.turret != null ? motion.turret.level : 0;
        motion.wasBroken = motion.turret != null && motion.turret.durability != null
            && motion.turret.durability.IsBroken;

        if (surface.sharedMaterial != null && surface.sharedMaterial.HasProperty(PoseId))
        {
            motion.properties = new MaterialPropertyBlock();
            surface.GetPropertyBlock(motion.properties);
        }
    }

    void LateUpdate()
    {
        float time = Time.time;
        Vector4 pose = Vector4.zero;
        Vector4 light = Vector4.zero;
        if (engineer != null || enemy != null)
        {
            UpdateLocomotion(time, out pose.x);
        }
        else if (turret != null)
        {
            UpdateTurret(time, ref pose, ref light);
        }
        else if (model == Model.Core)
        {
            pose.z = Mathf.Sin(time * 1.8f) * 0.045f;
            light.x = 0.32f + Mathf.Sin(time * 1.8f) * 0.22f;
            light.z = Mathf.Repeat(time * 0.62f, 1f);
            light.w = 0.58f;
        }

        float currentHealth = ReadHealth();
        if (currentHealth < health) hitUntil = Time.unscaledTime + 0.18f;
        health = currentHealth;
        light.y = Mathf.Clamp01((hitUntil - Time.unscaledTime) / 0.18f) * 0.78f;

        if (properties == null || (lastPose == pose && lastLight == light)) return;
        lastPose = pose;
        lastLight = light;
        properties.SetVector(PoseId, pose);
        properties.SetVector(LightId, light);
        surface.SetPropertyBlock(properties);
    }

    float ReadHealth()
    {
        if (enemy != null) return enemy.currentHealth;
        if (economy != null) return economy.coreHealth;
        return 0f;
    }

    void UpdateLocomotion(float time, out float stride)
    {
        Vector3 position = host.position;
        Vector3 travel = position - lastPosition;
        lastPosition = position;
        travel.y = 0f;
        float dt = Time.deltaTime;
        stride = model == Model.Engineer ? Mathf.Sin(phase) * moving : 0f;
        if (dt <= 0f) return;

        float nominalSpeed = engineer != null ? engineer.moveSpeed : enemy.baseSpeed;
        float distance = travel.magnitude;
        float speedFraction = distance / Mathf.Max(0.01f, nominalSpeed * dt);
        moving = Mathf.MoveTowards(moving, Mathf.Clamp01(speedFraction), dt * 8f);
        float cadence = 8f;
        switch (model)
        {
            case Model.Swarmer: cadence = 17f; break;
            case Model.Stalker: cadence = 7.5f; break;
            case Model.Brute: cadence = 13f; break;
        }

        phase = Mathf.Repeat(phase + distance * cadence, 2f * Mathf.PI);
        float swing = Mathf.Sin(phase);
        float lift = Mathf.Abs(swing);
        float idle = Mathf.Sin(time * 2.6f) * (1f - moving);
        float bob = idle * 0.012f;
        Vector3 angles = Vector3.zero;
        stride = swing * moving;
        switch (model)
        {
            case Model.Engineer:
                bob += lift * moving * 0.027f;
                angles = new Vector3(5f * moving, 0f, idle * 1.6f + stride * 2.4f);
                break;
            case Model.Swarmer:
                bob += lift * moving * 0.043f;
                angles = new Vector3(stride * 7f, 0f, stride * 9f);
                break;
            case Model.Stalker:
                bob += (0.5f - lift) * moving * 0.065f;
                angles = new Vector3(8f * moving, stride * 9f, -stride * 5f);
                break;
            case Model.Brute:
                bob += lift * lift * moving * 0.05f;
                angles = new Vector3(-3f * moving, -stride * 3f, stride * 8f);
                break;
        }

        if (engineer != null && engineer.RepairProgress > 0f)
        {
            angles.x += 18f + 5f * Mathf.Sin(time * 18f);
            stride = Mathf.Sin(time * 18f);
        }
        if (enemy != null && enemy.Attacking)
            angles.x += Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 2f * Mathf.PI)), 4f) * 19f;
        if (model != Model.Engineer) stride = 0f;
        transform.localPosition = restPosition + Vector3.up * bob;
        transform.localRotation = restRotation * Quaternion.Euler(angles);
    }

    void UpdateTurret(float time, ref Vector4 pose, ref Vector4 light)
    {
        if (turret.level != level)
        {
            level = turret.level;
            upgradeTime = time;
        }

        bool broken = turret.durability != null && turret.durability.IsBroken;
        if (broken && !wasBroken) hitUntil = Time.unscaledTime + 0.18f;
        wasBroken = broken;
        if (broken)
        {
            auraBlend = 0f;
            light.x = -0.82f;
            return;
        }

        float shotAge = time - turret.LastShotTime;
        float recovery = model == Model.Laser ? 0.26f : 0.14f;
        float kick = Mathf.Clamp01(1f - shotAge / recovery);
        float idle = 0.08f + Mathf.Sin(time * 2.8f) * 0.07f;
        light.x = idle + (level > 1 ? 0.20f : 0f);
        light.x += 0.9f * Mathf.Clamp01(1f - (time - upgradeTime) / 0.42f);

        switch (model)
        {
            case Model.MachineGun:
                pose.y = -kick * kick * 0.11f;
                light.x += kick * 0.8f + (turret.HasTarget ? 0.16f : 0f);
                break;
            case Model.SlowTower:
                auraBlend = Mathf.MoveTowards(auraBlend, turret.AuraActive ? 1f : 0f, Time.deltaTime * 6f);
                float pulse = Mathf.Lerp(Mathf.Sin(time * 2.5f) * 0.012f, Mathf.Sin(time * 9f) * 0.036f, auraBlend);
                pose.z = pulse;
                light.x += auraBlend * (0.48f + pulse * 6f);
                break;
            case Model.Laser:
                pose.y = -kick * kick * 0.055f;
                float charge = turret.HasTarget ? turret.ShotReadiness : 0f;
                light.x += charge * charge * 0.7f + kick * 1.05f;
                break;
        }
    }
}
