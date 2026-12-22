using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Quản lý chuyển cảnh sau khi FirstTimeline / Cam11 kết thúc (mốc 40.07 giây):
/// - Chuyển tức thì sang CameraCar (không dừng ở camera trung gian hay lag).
/// - KHÔNG DỪNG TIMELINE: Để Timeline chạy tiếp tục nhằm:
///     1. Phát animation của Directional Light.
///     2. Kích hoạt signal đổi trời (ThayHdr.signal / SwitchToDaySkybox).
///     3. Kích hoạt 2 Activation Tracks của BillGatesBig & BillGatesBig1.
/// - Tắt Animator cutscene trên xe Porsche để trả quyền điều khiển hoàn toàn cho EasyCar.
/// - Đảm bảo các gã khổng lồ Bill Gates Big thức tỉnh và đập tay cản trở so le liên tục.
/// </summary>
public class TimelineCarTransition : MonoBehaviour
{
    [Header("--- THIẾT LẬP TIMELINE & CAMERA ---")]
    public PlayableDirector timelineDirector;
    public GameObject cineCamParent;
    public GameObject cameraCar;
    public GameObject porscheCar;

    [Header("--- TỰ ĐỘNG ĐƯA NGƯỜI CHƠI VÀO XE ---")]
    public bool autoPutPlayerInCar = true;

    [Tooltip("Thời điểm chuyển sang CameraCar (giây). Cam11 kết thúc ở 40.067s, đặt 40.08s để đón trọn signal và activation clip")]
    public float switchAtTime = 40.08f;

    private bool hasTransitioned;
    private bool transitionRequested;
    private bool timelinePaused;
    private CoopNetwork.CoopVehicleSync vehicleSync;

    void Awake()
    {
        if (timelineDirector == null) timelineDirector = GetComponent<PlayableDirector>();
        if (porscheCar == null) porscheCar = GameObject.Find("Porsche");
        if (cameraCar == null) cameraCar = GameObject.Find("CameraCar");
        if (cineCamParent == null) cineCamParent = GameObject.Find("CineCam");

        if (switchAtTime < 40.06f) switchAtTime = 40.08f;
    }

    void Start()
    {
        // Đảm bảo trong lúc FirstTimeline đang chạy, camera nhân vật không cướp hình của cutscene
        if (timelineDirector != null && timelineDirector.state == PlayState.Playing)
        {
            GameObject camObama = FindGameObjectEvenIfInactive("CameraObama");
            if (camObama != null) camObama.SetActive(false);
            GameObject camTrump = FindGameObjectEvenIfInactive("CameraDonalTrump");
            if (camTrump != null) camTrump.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (timelineDirector != null)
        {
            timelineDirector.stopped += OnTimelineStopped;
        }
    }

    void OnDisable()
    {
        if (timelineDirector != null)
        {
            timelineDirector.stopped -= OnTimelineStopped;
        }
    }

    void Update()
    {
        if (hasTransitioned) return;
        if (!transitionRequested && timelineDirector &&
            (timelineDirector.time >= switchAtTime || (timelineDirector.state == PlayState.Playing &&
            timelineDirector.time >= timelineDirector.duration - 0.05f)))
            TriggerTransitionToCar();

        if (!transitionRequested) return;
        if (porscheCar && !vehicleSync) vehicleSync = porscheCar.GetComponent<CoopNetwork.CoopVehicleSync>();
        if (vehicleSync && !vehicleSync.TryReleaseIntro())
        {
            if (!timelinePaused && timelineDirector && timelineDirector.state == PlayState.Playing)
            {
                timelinePaused = true;
                timelineDirector.Pause();
            }
            return;
        }

        CompleteTransitionToCar();
    }

    private void OnTimelineStopped(PlayableDirector director)
    {
        if (director == timelineDirector) TriggerTransitionToCar();
    }

    /// <summary>
    /// Hàm chuyển giao quyền lái xe tức thì sang CameraCar & kích hoạt các cơ chế cản trở
    /// </summary>
    public void TriggerTransitionToCar()
    {
        transitionRequested = true;
    }

    private void CompleteTransitionToCar()
    {
        hasTransitioned = true;

        Debug.Log("<color=green><b>[TIMELINE -> XE] Chuyển ngay CameraCar, Bật Skybox HDR, Tiếp tục Directional Light và kích hoạt các boss Bill Gates Big!</b></color>");

        // LƯU Ý QUAN TRỌNG: KHÔNG GỌI timelineDirector.Stop() tại đây!
        // Để Timeline tiếp tục chạy nhằm phát Directional Light animation và kích hoạt các Activation/Signal track.

        // 1. Tắt toàn bộ dàn Cam Cutscene (CineCam) ngay lập tức
        if (cineCamParent == null) cineCamParent = GameObject.Find("CineCam");
        if (cineCamParent != null)
        {
            cineCamParent.SetActive(false);
        }

        // Tắt cả camera nhân vật nếu đang bật để tránh tranh chấp
        GameObject camObama = GameObject.Find("CameraObama");
        if (camObama != null) camObama.SetActive(false);
        GameObject camTrump = GameObject.Find("CameraDonalTrump");
        if (camTrump != null) camTrump.SetActive(false);

        // 2. Kích hoạt CameraCar với Priority tuyệt đối để cắt hình ngay lập tức
        if (cameraCar == null) cameraCar = GameObject.Find("CameraCar");
        if (cameraCar != null)
        {
            cameraCar.SetActive(true);

            var cmCam = cameraCar.GetComponent<Unity.Cinemachine.CinemachineCamera>();
            if (cmCam != null)
            {
                cmCam.Priority = 99999;
            }

            var oldVcam = cameraCar.GetComponent("CinemachineVirtualCamera");
            if (oldVcam != null)
            {
                var priProp = oldVcam.GetType().GetProperty("Priority");
                if (priProp != null) priProp.SetValue(oldVcam, 99999);
            }
        }

        // 3. Đảm bảo Skybox chuyển sang Ngày/HDR (đồng bộ hoặc dự phòng cho Signal)
        SkyboxSwitcher skySwitcher = Object.FindFirstObjectByType<SkyboxSwitcher>(FindObjectsInactive.Include);
        if (skySwitcher != null)
        {
            skySwitcher.SwitchToDaySkybox();
        }

        // 4. Bật lái xe Porsche & Tắt Animator cutscene trên xe
        if (porscheCar == null) porscheCar = GameObject.Find("Porsche");
        if (porscheCar != null)
        {
            // Tắt Animator của Porsche để xe di chuyển bằng vật lý EasyCar
            Animator carAnim = porscheCar.GetComponent<Animator>();
            if (carAnim != null)
            {
                Vector3 position = porscheCar.transform.position;
                Quaternion rotation = porscheCar.transform.rotation;
                if (timelineDirector && timelineDirector.playableAsset != null)
                {
                    // Detach the infinite animation track so it cannot overwrite local or network driving.
                    foreach (PlayableBinding output in timelineDirector.playableAsset.outputs)
                    {
                        if (timelineDirector.GetGenericBinding(output.sourceObject) == carAnim)
                            timelineDirector.ClearGenericBinding(output.sourceObject);
                    }
                    timelineDirector.RebindPlayableGraphOutputs();
                }
                carAnim.enabled = false;
                porscheCar.transform.SetPositionAndRotation(position, rotation);
            }

            CarEnterExit carEnterExit = porscheCar.GetComponent<CarEnterExit>();
            if (carEnterExit != null)
            {
                carEnterExit.BeginGameplay(autoPutPlayerInCar);
            }
            else if (porscheCar.TryGetComponent<EasyCar>(out var easyCar))
            {
                easyCar.enabled = true;
            }
        }

        if (timelinePaused && timelineDirector) timelineDirector.Resume();

        // Khóa con trỏ chuột khi bước vào chế độ lái xe
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 5. Kích hoạt cả ba boss sau khi bàn giao quyền điều khiển.
        ActivateBigBosses();
    }

    private static readonly (string Name, float AttackDelay)[] BigBosses =
    {
        ("BillGatesBig", 0.5f),
        ("BillGatesBig1", 2.2f),
        ("BillGatesBig (1)", 3.3f),
    };

    public static void ActivateBigBosses()
    {
        ConfigureBigBosses(activate: true);
    }

    private static void ConfigureBigBosses(bool activate)
    {
        foreach (var (name, attackDelay) in BigBosses)
        {
            GameObject boss = FindGameObjectEvenIfInactive(name);
            if (boss == null) continue;
            if (!boss.TryGetComponent<BillGatesBigObstacle>(out var obstacle))
                obstacle = boss.AddComponent<BillGatesBigObstacle>();

            obstacle.initialAttackDelay = attackDelay;
            obstacle.attackInterval = 3.5f;
            if (!activate) continue;
            boss.SetActive(true);
            obstacle.ActivateObstacle();
        }
    }

    /// <summary>
    /// Tìm GameObject theo tên trong toàn bộ scene kể cả khi đang bị SetActive(false)
    /// </summary>
    public static GameObject FindGameObjectEvenIfInactive(string name)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.name == name) return root;
                var allTrans = root.GetComponentsInChildren<Transform>(true);
                foreach (var t in allTrans)
                {
                    if (t.name == name) return t.gameObject;
                }
            }
        }
        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrapScene()
    {
        GameObject timelineObj = GameObject.Find("FirstTimeline");
        if (timelineObj != null)
        {
            var trans = timelineObj.GetComponent<TimelineCarTransition>();
            if (trans == null) trans = timelineObj.AddComponent<TimelineCarTransition>();
            trans.switchAtTime = 40.08f;
        }

        ConfigureBigBosses(activate: false);
    }
}
