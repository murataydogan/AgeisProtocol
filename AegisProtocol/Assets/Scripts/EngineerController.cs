using UnityEngine;

public class EngineerController : MonoBehaviour
{
    public static EngineerController Instance { get; private set; }

    [Header("Movement Settings")]
    public float moveSpeed = 4f; // 4 units/sec

    [Header("Interaction Ranges")]
    public float buildRange = 2f;      // Max 2 tiles for building
    public float scrapPickupRange = 1f; // 1 tile for auto-collecting scrap
    public float turretInteractRange = 1.5f; // 1.5 tiles for repair [R], upgrade [E], sell [X]

    [Header("Starting Position")]
    public Vector2Int startGridPos = new Vector2Int(7, 9);

    [Header("Repair Progress")]
    public float repairHoldTimeRequired = 1.5f; // Hold R for 1.5s
    private float currentRepairHoldTimer = 0f;
    public TurretController InteractionTarget { get; private set; }
    public float RepairProgress => repairHoldTimeRequired > 0f ? currentRepairHoldTimer / repairHoldTimeRequired : 0f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        var layout = GridManager.Instance.Layout;
        startGridPos = layout.engineerStart.ToVector2Int();
        transform.position = layout.World(layout.engineerStart, 0.5f);
        ModelLibrary.Attach(gameObject, "engineer");
    }

    private void Update()
    {
        if (GameMenu.BlocksGameplay) return;
        HandleMovement();
        HandleTurretInteractions();
    }

    private void HandleMovement()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        Vector3 moveDir = new Vector3(moveX, 0f, moveZ).normalized;

        if (moveDir != Vector3.zero)
        {
            Vector3 step = moveDir * moveSpeed * Time.deltaTime;
            Vector3 pos = transform.position;

            // Eksenleri ayri dene: buz kayasina carpinca duvar boyunca kayabilsin
            Vector3 tryX = new Vector3(pos.x + step.x, pos.y, pos.z);
            if (!IsBlockedByIce(tryX)) pos = tryX;

            Vector3 tryZ = new Vector3(pos.x, pos.y, pos.z + step.z);
            if (!IsBlockedByIce(tryZ)) pos = tryZ;

            transform.position = pos;
            transform.forward = moveDir;
        }

        Vector3 clampedPos = transform.position;
        clampedPos.x = Mathf.Clamp(clampedPos.x, 0.2f, 15.8f);
        clampedPos.z = Mathf.Clamp(clampedPos.z, 0.2f, 9.8f);
        transform.position = clampedPos;
    }

    // Karakterin yaricapi (hucre biriminde). Merkez + 4 kose buz kayasi hucresine giriyorsa engelle.
    private const float bodyRadius = 0.3f;

    private bool IsBlockedByIce(Vector3 p)
    {
        if (GridManager.Instance == null) return false;

        for (int ox = -1; ox <= 1; ox += 2)
        {
            for (int oz = -1; oz <= 1; oz += 2)
            {
                Vector3 corner = new Vector3(p.x + ox * bodyRadius, p.y, p.z + oz * bodyRadius);
                GridCell cell = GridManager.Instance.GetCellFromWorldPos(corner);
                if (cell != null && cell.cellType == CellType.IceRock) return true;
            }
        }
        return false;
    }

    private void HandleTurretInteractions()
    {
        TurretController nearbyTurret = GetNearestInteractableTurret();
        if (nearbyTurret == null || nearbyTurret != InteractionTarget) currentRepairHoldTimer = 0f;
        InteractionTarget = nearbyTurret;
        if (nearbyTurret == null) return;

        // [E] - Upgrade to Level 2
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (nearbyTurret.level < 2)
            {
                nearbyTurret.UpgradeToLevel2();
            }
        }

        // [X] - Sell Turret (60% refund)
        if (Input.GetKeyDown(KeyCode.X))
        {
            GridCell cell = GridManager.Instance != null ? GridManager.Instance.GetCellFromWorldPos(nearbyTurret.transform.position) : null;
            if (cell != null) cell.placedTurret = null;

            int refunded = nearbyTurret.SellTurret();
            Debug.Log($"Turret sold for {refunded} Scrap (60% refund)!");
            InteractionTarget = null;
            currentRepairHoldTimer = 0f;
            return;
        }

        // [R] - Repair (Hold for 1.5s)
        UpdateRepair(nearbyTurret, Input.GetKey(KeyCode.R), Time.deltaTime);
    }

    void UpdateRepair(TurretController turret, bool holding, float deltaTime)
    {
        if (!holding || turret.durability == null || turret.durability.currentDurability >= turret.durability.maxDurability)
        {
            currentRepairHoldTimer = 0f;
            return;
        }

        currentRepairHoldTimer += deltaTime;
        if (currentRepairHoldTimer >= repairHoldTimeRequired)
        {
            turret.RepairTurret();
            currentRepairHoldTimer = 0f;
        }
    }

    public TurretController GetNearestInteractableTurret()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, turretInteractRange);
        TurretController nearest = null;
        float minDist = float.MaxValue;

        foreach (var hit in hits)
        {
            TurretController tc = hit.GetComponent<TurretController>();
            if (tc != null)
            {
                float d = Vector3.Distance(transform.position, tc.transform.position);
                if (IsInRangeForTurretInteract(tc.transform.position) && d < minDist)
                {
                    minDist = d;
                    nearest = tc;
                }
            }
        }

        return nearest;
    }

    public bool IsInRangeForBuilding(Vector3 targetWorldPos)
    {
        Vector2 engPos2D = new Vector2(transform.position.x, transform.position.z);
        Vector2 target2D = new Vector2(targetWorldPos.x, targetWorldPos.z);
        return Vector2.Distance(engPos2D, target2D) <= buildRange;
    }

    public bool IsInRangeForTurretInteract(Vector3 turretPos)
    {
        Vector2 engPos2D = new Vector2(transform.position.x, transform.position.z);
        Vector2 turret2D = new Vector2(turretPos.x, turretPos.z);
        return Vector2.Distance(engPos2D, turret2D) <= turretInteractRange;
    }
}
