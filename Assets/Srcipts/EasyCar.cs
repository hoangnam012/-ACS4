using UnityEngine;

/// <summary>
/// Điều khiển siêu xe Porsche phong cách Arcade:
/// - Đáp ứng chân ga tức thì (bấm W là xe vọt ngay, không bị đơ/lì ban đầu).
/// - Khóa góc nghiêng thăng bằng tuyệt đối, triệt tiêu hoàn toàn rung lắc gây chóng mặt/đau đầu.
/// - BoxCollider đặc cho xe AI và kiểm tra đường quét khi Porsche di chuyển.
/// - Tự động quay 4 bánh xe theo tốc độ thực tế.
/// </summary>
public class EasyCar : MonoBehaviour
{
    [Header("--- THÔNG SỐ TỐC ĐỘ XE ---")]
    [Tooltip("Tốc độ tối đa khi chạy tới (W)")]
    public float moveSpeed = 26f;

    [Tooltip("Tốc độ lùi (S)")]
    public float reverseSpeed = 12f;

    [Tooltip("Tốc độ đánh lái quẹo trái / phải (A / D)")]
    public float turnSpeed = 90f;

    [Tooltip("Độ nhạy chân ga (càng cao xe đề-pa càng dính ghế)")]
    public float throttleResponse = 70f;

    [Header("--- BÁM MẶT ĐƯỜNG & CHỐNG RƠI XUYÊN CẦU ---")]
    [Tooltip("Khoảng cách gầm xe nâng lên so với mặt sàn")]
    public float groundOffset = 0.05f;

    [Tooltip("Layer mặt đất / cầu")]
    public LayerMask groundLayer = ~0;

    [Header("--- BÁNH XE (WHEELS) ---")]
    public Transform[] wheels;
    public float wheelSpinSpeed = 600f;
    public Vector3 wheelSpinAxis = Vector3.right;

    [Header("--- KHÓA CHUỘT KHI LÁI ---")]
    [Tooltip("Tự động khóa con trỏ chuột vào giữa màn hình khi lái xe")]
    public bool lockCursorWhenDriving = true;

    public Vector3 DriveVelocity { get; private set; }

    private float currentSpeed = 0f;
    private float lastSafeY;
    private Transform[] wheelPivots;
    private BoxCollider carBox;
    private Transform mapRoot;
    private Transform bridgeRoot;
    private Collider bridgeRoad;
    private Collider bridgeSidewalk;
    private Collider cityApproach;
    private readonly System.Collections.Generic.List<Collider> cityBridgeDecks = new();
    private const float BridgeProbeStep = 0.75f;
    private const float BridgeHeightTolerance = 0.65f;
    private const float BridgeCurbStep = 1.5f;
    private const float BridgeSeamProbe = 0.6f;
    private readonly RaycastHit[] mapHits = new RaycastHit[16];
    private readonly RaycastHit[] groundHits = new RaycastHit[16];
    private const float MaxGroundStep = 0.55f;
    private const float MaxCityRoadStep = 1.35f;
    private const float CityGroundRecoveryRise = 3f;
    private const float MaxGroundDrop = 2.5f;
    private const float MinGroundNormalY = 0.65f;

    void OnEnable()
    {
        lastSafeY = transform.position.y;
        if (lockCursorWhenDriving)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void OnDisable()
    {
        currentSpeed = 0f;
        DriveVelocity = Vector3.zero;
        if (lockCursorWhenDriving)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void Awake()
    {
        // 1. Đảm bảo thông số tốc độ luôn chuẩn, không bị lỗi Inspector lưu số 0
        if (moveSpeed <= 1f) moveSpeed = 26f;
        if (reverseSpeed <= 1f) reverseSpeed = 12f;
        if (turnSpeed <= 1f) turnSpeed = 90f;
        if (throttleResponse <= 1f) throttleResponse = 70f;

        // 2. Dùng collider đặc để xe AI có thể va chạm với Porsche.
        carBox = GetComponent<BoxCollider>();
        if (carBox) carBox.isTrigger = false;

        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name == "Map") mapRoot = root.transform;
            if (root.name == "Bridge 2") bridgeRoot = root.transform;
        }

        if (mapRoot)
        {
            foreach (var surface in mapRoot.GetComponentsInChildren<MeshCollider>())
            {
                if (surface.name == "Boulevard_GroundB") cityApproach = surface;
                else if (surface.name.Contains("_LaneBridge_") ||
                         surface.name.StartsWith("MainBridge_", System.StringComparison.Ordinal))
                    cityBridgeDecks.Add(surface);
            }
        }

        // 3. Dọn dẹp Rigidbody để Cinemachine camera không bị xung đột khung hình gây giật
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        // 4. Ghi nhận cao độ an toàn xuất phát
        lastSafeY = transform.position.y;

        // 5. Đảm bảo mặt cầu có collider chuẩn
        BridgeColliderFixer.EnsureBridgeColliders();
        if (bridgeRoot)
        {
            foreach (Collider surface in bridgeRoot.GetComponentsInChildren<Collider>())
            {
                if (surface.name == "road") bridgeRoad = surface;
                else if (surface.name == "sidewalk") bridgeSidewalk = surface;
            }
        }
    }

    bool TryGetCityApproachHeight(Vector3 position, out float height)
    {
        height = 0f;
        // The Boulevard terrain overlaps the descending end of Bridge 2. Limit recovery
        // to that merge so lower roads and other crossings keep their own ground height.
        if (!cityApproach || !bridgeRoad || position.x < bridgeRoad.bounds.max.x - 250f ||
            position.x > bridgeRoad.bounds.max.x + 240f ||
            position.z < bridgeRoad.bounds.max.z - 265f || position.z > bridgeRoad.bounds.max.z + 45f)
            return false;

        Bounds bounds = cityApproach.bounds;
        Vector3 origin = new Vector3(position.x, bounds.max.y + 1f, position.z);
        if (!cityApproach.Raycast(new Ray(origin, Vector3.down), out var hit, bounds.size.y + 2f) ||
            hit.normal.y < MinGroundNormalY)
            return false;

        height = hit.point.y + groundOffset;
        return true;
    }

    void Start()
    {
        SetupWheels();
    }

    void SetupWheels()
    {
        if (wheels == null || wheels.Length == 0) return;
        wheelPivots = new Transform[wheels.Length];

        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] != null)
            {
                Renderer[] rends = wheels[i].GetComponentsInChildren<Renderer>();
                Vector3 center = wheels[i].position;

                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int j = 1; j < rends.Length; j++) b.Encapsulate(rends[j].bounds);
                    center = b.center;
                }

                GameObject pivotObj = new GameObject(wheels[i].name + "_FixedPivot");
                pivotObj.transform.position = center;
                pivotObj.transform.rotation = transform.rotation;
                pivotObj.transform.SetParent(wheels[i].parent, true);

                wheels[i].SetParent(pivotObj.transform, true);
                wheelPivots[i] = pivotObj.transform;
            }
        }
    }

    public void ApplySmashKnockback(Vector3 displacement)
    {
        if (TryGetComponent<CoopNetwork.CoopVehicleSync>(out var sync) && !sync.CanApplyLocalCarMotion)
            return;

        displacement.y = 0f;
        transform.position = ResolveRoadMovement(displacement, 0f, snapToGround: true);
        currentSpeed = 0f;
        DriveVelocity = Vector3.zero;
    }

    bool TryGetBridgeHeight(Vector3 position, out float height)
    {
        if (TryGetBridgeCenterHeight(position, out height)) return true;
        if (TryGetCityApproachHeight(position, out _)) return false;

        // Both sides of the footprint must land on the deck. This bridges mesh seams,
        // without treating the outside edge of the bridge as a drivable surface.
        Vector3 side = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        return TryGetBridgeSeamHeight(position, side, out height) ||
               TryGetBridgeSeamHeight(position, forward, out height);
    }

    bool TryGetBridgeSeamHeight(Vector3 position, Vector3 axis, out float height)
    {
        height = position.y;
        Vector3 offset = axis * BridgeSeamProbe;
        if (!TryGetBridgeCenterHeight(position - offset, out float before) ||
            !TryGetBridgeCenterHeight(position + offset, out float after) ||
            Mathf.Abs(before - after) > BridgeCurbStep)
            return false;

        height = Mathf.Max(before, after);
        return true;
    }

    bool TryGetBridgeCenterHeight(Vector3 position, out float height)
    {
        height = position.y;
        // Probe from above the deck so a displaced car can recover even below the mesh.
        if (TryGetDeckSurfaceHeight(bridgeRoad, position, out height) ||
            TryGetDeckSurfaceHeight(bridgeSidewalk, position, out height))
        {
            // The Boulevard takes over where it rises above Bridge 2.
            return !TryGetCityApproachHeight(position, out float approachHeight) || approachHeight <= height + 0.02f;
        }

        float closest = float.PositiveInfinity;
        foreach (var deck in cityBridgeDecks)
        {
            if (!TryGetDeckSurfaceHeight(deck, position, out float surfaceHeight)) continue;
            float distance = Mathf.Abs(surfaceHeight - position.y);
            if (distance >= closest) continue;
            closest = distance;
            height = surfaceHeight;
        }
        return closest < float.PositiveInfinity;
    }

    bool TryGetDeckSurfaceHeight(Collider surface, Vector3 position, out float height)
    {
        height = position.y;
        if (!surface || !surface.enabled) return false;

        Bounds bounds = surface.bounds;
        if (position.x < bounds.min.x || position.x > bounds.max.x ||
            position.z < bounds.min.z || position.z > bounds.max.z || position.y > bounds.max.y + 3f)
            return false;

        var ray = new Ray(new Vector3(position.x, bounds.max.y + 1f, position.z), Vector3.down);
        if (!surface.Raycast(ray, out var hit, bounds.size.y + 2f) || hit.normal.y < MinGroundNormalY)
            return false;

        height = hit.point.y + groundOffset;
        return position.y <= height + 3f;
    }

    public bool TryConstrainBridgeMotion(Vector3 origin, Vector3 requested, out Vector3 movement, out float height)
    {
        movement = requested;
        if (!TryGetBridgeHeight(origin, out height)) return false;

        requested.y = 0f;
        movement = Vector3.zero;
        int steps = Mathf.CeilToInt(requested.magnitude / BridgeProbeStep);
        for (int step = 1; step <= steps; step++)
        {
            Vector3 offset = requested * ((float)step / steps);
            Vector3 point = origin + offset;
            // A bridge exit needs a connected surface at deck height. Lower geometry is not a landing.
            if (!TrySampleBridgeSupport(point, height, out float nextHeight))
            {
                // Approach the last supported point and leave room to steer back off the edge.
                Vector3 safe = movement;
                Vector3 unsupported = offset;
                for (int refine = 0; refine < 5; refine++)
                {
                    Vector3 middle = (safe + unsupported) * 0.5f;
                    if (TrySampleBridgeSupport(origin + middle, height, out float edgeHeight))
                    {
                        safe = middle;
                        height = edgeHeight;
                    }
                    else
                    {
                        unsupported = middle;
                    }
                }
                movement = safe;
                break;
            }
            movement = offset;
            height = nextHeight;
        }
        return true;
    }

    bool TrySampleBridgeSupport(Vector3 position, float referenceHeight, out float height)
    {
        // The sidewalk mesh has a raised strip about 0.8 m above the deck.
        // Allow stepping onto that strip without accepting a larger drop off the bridge.
        if (TryGetBridgeHeight(position, out height) &&
            Mathf.Abs(height - referenceHeight) <= BridgeCurbStep)
            return true;

        bool hasSupport = TrySampleGround(position, referenceHeight, BridgeHeightTolerance, BridgeHeightTolerance,
            out height);
        if (TryGetCityApproachHeight(position, out float approachHeight) &&
            Mathf.Abs(approachHeight - referenceHeight) <= BridgeHeightTolerance &&
            (!hasSupport || approachHeight > height))
        {
            height = approachHeight;
            return true;
        }
        return hasSupport;
    }

    Vector3 LimitMapMovement(Vector3 movement)
    {
        float distance = movement.magnitude;
        if (!mapRoot || !carBox || distance < 0.0001f) return movement;

        Vector3 direction = movement / distance;
        Vector3 scale = transform.lossyScale;
        Vector3 halfSize = Vector3.Scale(carBox.size * 0.5f,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 center = transform.TransformPoint(carBox.center);

        // Lift the bottom of the sweep past small road seams and curbs.
        float clearance = Mathf.Min(0.28f, halfSize.y * 0.55f);
        center += Vector3.up * clearance;
        halfSize.y -= clearance;

        float allowedDistance = SweepMap(center, halfSize, direction, distance, true, out float stepLift);
        if (stepLift > 0f)
        {
            // Sweep at the raised ride height too so a curb beside a wall cannot bypass the wall.
            allowedDistance = Mathf.Min(allowedDistance, SweepMap(center + Vector3.up * stepLift,
                halfSize, direction, distance, false, out _));
        }
        if (allowedDistance < distance) currentSpeed = 0f;
        return direction * allowedDistance;
    }

    float SweepMap(Vector3 center, Vector3 halfSize, Vector3 direction, float distance, bool allowStep,
        out float stepLift)
    {
        const float skin = 0.03f;
        stepLift = 0f;
        RaycastHit[] hits = mapHits;
        int count = Physics.BoxCastNonAlloc(center, halfSize, direction, hits,
            transform.rotation, distance + skin, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
        {
            hits = Physics.BoxCastAll(center, halfSize, direction,
                transform.rotation, distance + skin, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }

        float allowedDistance = distance;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (!hit.collider.transform.IsChildOf(mapRoot) || hit.normal.y >= MinGroundNormalY ||
                Vector3.Dot(direction, hit.normal) >= -0.01f) continue;
            if (allowStep && (IsCityTerrain(hit.collider) || cityBridgeDecks.Contains(hit.collider)) &&
                TrySampleCityStep(hit, center, halfSize, direction, out float lift))
            {
                stepLift = Mathf.Max(stepLift, lift);
                continue;
            }
            allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance - skin));
        }
        return allowedDistance;
    }

    bool IsCityTerrain(Collider surface)
    {
        string surfaceName = surface.name;
        return mapRoot && surface.transform.IsChildOf(mapRoot) &&
            surfaceName.IndexOf("_Ground", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
            !surfaceName.StartsWith("Grass", System.StringComparison.OrdinalIgnoreCase);
    }

    bool TrySampleCityStep(RaycastHit obstacle, Vector3 center, Vector3 halfSize, Vector3 direction, out float lift)
    {
        lift = 0f;
        float carY = transform.position.y;
        Vector3 topOrigin = obstacle.point + direction * 0.25f;
        if (obstacle.distance <= 0f)
        {
            // An initial overlap has no contact point. Probe just ahead of the front of the box.
            float reach = Mathf.Abs(Vector3.Dot(transform.right, direction)) * halfSize.x +
                Mathf.Abs(Vector3.Dot(transform.forward, direction)) * halfSize.z;
            topOrigin = center + direction * (reach + 0.25f);
        }
        topOrigin.y = carY - groundOffset + MaxCityRoadStep + 0.03f;
        if (!obstacle.collider.Raycast(new Ray(topOrigin, Vector3.down), out var floor, MaxCityRoadStep) ||
            floor.normal.y < MinGroundNormalY ||
            (obstacle.distance > 0f && floor.point.y < obstacle.point.y - 0.05f))
            return false;

        lift = floor.point.y + groundOffset - carY;
        return lift > 0.05f && lift <= MaxCityRoadStep;
    }

    bool TrySampleCityFloor(Vector3 position, float referenceHeight, out float height)
    {
        height = referenceHeight;
        if (!mapRoot || (bridgeRoad && position.x < bridgeRoad.bounds.max.x - 250f)) return false;

        Vector3 origin = new Vector3(position.x, referenceHeight - groundOffset + CityGroundRecoveryRise, position.z);
        float distance = CityGroundRecoveryRise + MaxGroundDrop;
        RaycastHit[] hits = groundHits;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, distance, groundLayer,
            QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
        {
            hits = Physics.RaycastAll(origin, Vector3.down, distance, groundLayer, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }

        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.normal.y < MinGroundNormalY || !IsCityTerrain(hit.collider)) continue;
            float floor = hit.point.y + groundOffset;
            float difference = Mathf.Abs(floor - referenceHeight);
            if (difference >= nearest) continue;
            height = floor;
            nearest = difference;
        }
        return nearest < float.PositiveInfinity;
    }

    bool TrySampleGround(Vector3 position, out float height)
    {
        return TrySampleGround(position, lastSafeY, MaxGroundStep, MaxGroundDrop, out height);
    }

    bool TrySampleGround(Vector3 position, float referenceHeight, float rise, float drop, out float height)
    {
        Vector3 origin = new Vector3(position.x, referenceHeight - groundOffset + rise, position.z);
        float range = rise + drop;
        RaycastHit[] hits = groundHits;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, range, groundLayer,
            QueryTriggerInteraction.Ignore);
        if (count == hits.Length)
        {
            hits = Physics.RaycastAll(origin, Vector3.down, range, groundLayer, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }

        height = referenceHeight;
        float smallestStep = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            Collider surface = hit.collider;
            if (hit.normal.y < MinGroundNormalY || surface.attachedRigidbody || surface is CharacterController)
                continue;

            float groundY = hit.point.y + groundOffset;
            if (bridgeRoot && surface != bridgeRoad && surface != bridgeSidewalk &&
                surface.transform.IsChildOf(bridgeRoot)) continue;
            float step = Mathf.Abs(groundY - referenceHeight);
            if (step >= smallestStep) continue;
            smallestStep = step;
            height = groundY;
        }

        return smallestStep < float.PositiveInfinity;
    }

    float SampleRoadHeight(Vector3 position)
    {
        // Sample the middle and both wheel tracks so a mesh seam under one ray is not decisive.
        float halfTrack = carBox ? Mathf.Abs(carBox.size.x * transform.lossyScale.x) * 0.35f : 0.5f;
        Vector3 trackOffset = transform.right * halfTrack;
        bool hasCenter = TrySampleGround(position, out float center);
        bool hasLeft = TrySampleGround(position - trackOffset, out float left);
        bool hasRight = TrySampleGround(position + trackOffset, out float right);

        if (hasCenter && hasLeft && hasRight)
            return Mathf.Clamp(center, Mathf.Min(left, right), Mathf.Max(left, right));

        float height = hasCenter ? center : lastSafeY;
        float step = hasCenter ? Mathf.Abs(center - lastSafeY) : float.PositiveInfinity;
        if (hasLeft && Mathf.Abs(left - lastSafeY) < step)
        {
            height = left;
            step = Mathf.Abs(left - lastSafeY);
        }
        if (hasRight && Mathf.Abs(right - lastSafeY) < step)
            height = right;
        return height;
    }

    Vector3 ResolveRoadMovement(Vector3 requested, float deltaTime, bool snapToGround = false)
    {
        Vector3 origin = transform.position;
        if ((TryGetBridgeHeight(origin, out float approachHeight) ||
             TryGetCityApproachHeight(origin, out approachHeight) ||
             TrySampleCityFloor(origin, origin.y, out approachHeight)) && origin.y < approachHeight)
        {
            origin.y = approachHeight;
            transform.position = origin;
            lastSafeY = approachHeight;
        }

        Vector3 movement = LimitMapMovement(requested);
        Vector3 trafficMovement = TrafficCollision.LimitCarMovement(carBox, movement);
        if ((movement - trafficMovement).sqrMagnitude > 0.000001f) currentSpeed = 0f;
        movement = trafficMovement;
        Vector3 groundOrigin = new Vector3(origin.x, lastSafeY, origin.z);
        bool onBridge = TryConstrainBridgeMotion(groundOrigin, movement, out var supportedMovement, out float bridgeHeight);
        if (onBridge)
        {
            if ((movement - supportedMovement).sqrMagnitude > 0.0001f) currentSpeed = 0f;
            movement = supportedMovement;
            lastSafeY = bridgeHeight;
        }
        else
        {
            Vector3 destination = origin + movement;
            lastSafeY = TrySampleCityFloor(destination, lastSafeY, out float cityHeight)
                ? cityHeight : SampleRoadHeight(destination);
        }

        Vector3 targetPos = origin + movement;
        targetPos.y = snapToGround ? lastSafeY : Mathf.Lerp(origin.y, lastSafeY, 1f - Mathf.Exp(-14f * deltaTime));
        if (onBridge)
        {
            targetPos.y = Mathf.Max(targetPos.y, bridgeHeight);
        }
        else if (TryGetBridgeHeight(targetPos, out float entryHeight) &&
                 Mathf.Abs(entryHeight - lastSafeY) <= BridgeCurbStep)
        {
            lastSafeY = entryHeight;
            targetPos.y = Mathf.Max(targetPos.y, entryHeight);
        }
        if ((TryGetCityApproachHeight(targetPos, out approachHeight) ||
             TrySampleCityFloor(targetPos, lastSafeY, out approachHeight)) && approachHeight > targetPos.y)
        {
            targetPos.y = approachHeight;
            lastSafeY = Mathf.Max(lastSafeY, approachHeight);
        }
        return targetPos;
    }

    void Update()
    {
        if (GameUI.MissionVictory.IsShowing) return;
        // Khóa con trỏ chuột khi lái xe: Bấm Escape để nhả chuột, click chuột trái vào game để khóa lại
        if (lockCursorWhenDriving)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        float inputV = Input.GetAxisRaw("Vertical");    // W/S hoặc Mũi tên lên/xuống
        float inputH = Input.GetAxisRaw("Horizontal");  // A/D hoặc Mũi tên trái/phải

        // 1. Phản hồi chân ga tức thì (bấm W là xe lướt đi ngay, nhả phím là hãm tốc êm ái)
        float targetSpeed = 0f;
        if (inputV > 0.05f) targetSpeed = moveSpeed;
        else if (inputV < -0.05f) targetSpeed = -reverseSpeed;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, throttleResponse * Time.deltaTime);

        // 2. Bẻ lái mượt mà (A/D): Chỉ quẹo quanh trục Y thế giới, khóa góc nghiêng chống say xe
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            float steerDir = currentSpeed >= 0 ? 1f : -1f;
            float rotationAmount = inputH * turnSpeed * steerDir * Time.deltaTime;
            Quaternion steering = Quaternion.AngleAxis(rotationAmount, Vector3.up) * transform.rotation;
            if (TrafficCollision.CanRotateCar(carBox, steering)) transform.rotation = steering;
        }

        // 3. Tính toán vị trí xe tiến/lùi theo phương ngang (KHÔNG BAO GIỜ BAY LÊN TRỜI)
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 origin = transform.position;
        Vector3 targetPos = ResolveRoadMovement(forward * currentSpeed * Time.deltaTime, Time.deltaTime);
        // Publish the actual motion, including collision clipping, for the passenger's car replica.
        DriveVelocity = Time.unscaledDeltaTime > 0f
            ? (targetPos - transform.position) / Time.unscaledDeltaTime : Vector3.zero;
        transform.position = targetPos;

        // 5. Khóa góc Pitch và Roll = 0 để camera đuôi xe luôn êm dịu, không chao đảo
        Vector3 euler = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, euler.y, 0f);

        // 6. Quay 4 bánh xe theo tốc độ thực tế
        if (wheelPivots != null && Mathf.Abs(currentSpeed) > 0.05f)
        {
            float spinAngle = (currentSpeed / moveSpeed) * wheelSpinSpeed * Time.deltaTime;
            foreach (var p in wheelPivots)
            {
                if (p != null) p.Rotate(wheelSpinAxis * spinAngle, Space.Self);
            }
        }
    }
}
