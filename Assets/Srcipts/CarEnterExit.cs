using Unity.Cinemachine;
using UnityEngine;

public class CarEnterExit : MonoBehaviour
{
    [System.Serializable]
    public class PlayerInfo
    {
        public GameObject playerObj;      // Kéo nhân vật vào (Obama / Trump)
        public GameObject playerCam;      // Kéo Camera của nhân vật đó vào
        public KeyCode enterExitKey = KeyCode.F; // Phím lên/xuống của người đó
        [HideInInspector] public bool isInCar = false;
    }

    [Header("Kéo 2 Nhân Vật vào đây (Element 0 và Element 1)")]
    public PlayerInfo[] players = new PlayerInfo[2];

    [Header("Camera của Xe")]
    public GameObject carCamera;

    [Header("Khoảng cách đứng gần để lên xe")]
    public float interactDistance = 8.0f;

    [Header("--- THÔNG TIN LÁI XE (TỰ ĐỘNG) ---")]
    [Tooltip("-1: Không ai lái, 0: Player 0 (Obama) lái, 1: Player 1 (Trump) lái")]
    public int driverIndex = -1;

    private EasyCar carScript;
    private int offlineCameraSlot;
    public bool GameplayStarted { get; private set; }

    public void BeginGameplay(bool seatAtStart)
    {
        if (GameplayStarted) return;
        GameplayStarted = true;

        var network = CoopNetwork.CoopNetworkManager.Instance;
        bool online = network != null && network.CurrentRole != CoopNetwork.NetworkRole.Offline;
        if (seatAtStart)
        {
            if (online)
            {
                GetIn(0);
                GetIn(1);
            }
            else
            {
                GetIn(0);
            }
        }

        UpdateCarState();
        if (online && TryGetComponent<CoopNetwork.CoopVehicleSync>(out var sync))
            sync.BeginGameplay();
    }

    void Awake()
    {
        carScript = GetComponent<EasyCar>();
    }

    void Start()
    {
        if (carScript == null) carScript = GetComponent<EasyCar>();
        if (carCamera != null && !carCamera.activeInHierarchy)
        {
            if (carScript != null) carScript.enabled = false;
        }
    }

    void Update()
    {
        if (GameUI.MissionVictory.IsShowing) return;
        if (!GameplayStarted) return;

        var network = CoopNetwork.CoopNetworkManager.Instance;
        bool online = network != null && network.CurrentRole != CoopNetwork.NetworkRole.Offline;
        if (online)
        {
            if (TryToggleSeat(network.LocalPlayerSlot)) NotifyNetworkVehicleSync();
            return;
        }

        // Both scene players use F. Give the character being viewed first use of that key.
        if (players.Length == 0 || TryToggleSeat(offlineCameraSlot)) return;
        for (int i = 0; i < players.Length; i++)
        {
            if (i == offlineCameraSlot || players[i].enterExitKey == players[offlineCameraSlot].enterExitKey) continue;
            if (TryToggleSeat(i)) return;
        }
    }

    private bool TryToggleSeat(int index)
    {
        if (index < 0 || index >= players.Length) return false;
        var player = players[index];
        if (player.playerObj == null || !Input.GetKeyDown(player.enterExitKey)) return false;

        if (player.isInCar)
        {
            GetOut(index);
            return true;
        }

        if (!player.playerObj.activeInHierarchy ||
            (player.playerObj.transform.position - transform.position).sqrMagnitude > interactDistance * interactDistance)
            return false;

        GetIn(index);
        return true;
    }

    /// <summary>
    /// Cho 1 nhân vật lên xe
    /// </summary>
    public void GetIn(int index)
    {
        if (index < 0 || index >= players.Length) return;
        if (players[index].playerObj == null || players[index].isInCar) return;

        offlineCameraSlot = index;
        players[index].isInCar = true;

        GameObject passenger = players[index].playerObj;
        if (passenger != null)
        {
            // Timeline có thể cho lên xe trước khi HUD gắn CharacterHealth.
            if (!passenger.TryGetComponent<GameUI.CharacterHealth>(out _))
            {
                var health = passenger.AddComponent<GameUI.CharacterHealth>();
                health.characterId = index == 0 ? "Obama" : "DonalTrump";
                var hud = GameUI.GameHUDManager.Instance;
                if (hud != null)
                {
                    health.maxHealth = hud.playerMaxHealth;
                    health.currentHealth = hud.playerMaxHealth;
                }
            }
            passenger.SetActive(false);
        }

        if (driverIndex == -1)
        {
            driverIndex = index;
        }

        UpdateCarState();
    }

    /// <summary>
    /// Cho 1 nhân vật xuống xe
    /// </summary>
    public void GetOut(int index)
    {
        if (index < 0 || index >= players.Length) return;
        if (!players[index].isInCar) return;

        Vector3 exitPos = FindExitPosition(index);
        offlineCameraSlot = index;
        players[index].isInCar = false;

        var network = CoopNetwork.CoopNetworkManager.Instance;
        bool controlsPlayer = network == null || network.CurrentRole == CoopNetwork.NetworkRole.Offline ||
            index == network.LocalPlayerSlot;
        GameObject pObj = players[index].playerObj;
        if (pObj != null)
        {
            CharacterController cc = pObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            pObj.transform.position = exitPos;
            pObj.transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            if (pObj.TryGetComponent<CoopNetwork.CoopPlayerSync>(out var sync))
                sync.ResetRemotePose();

            pObj.SetActive(true);
            if (cc != null) cc.enabled = controlsPlayer;
        }

        if (driverIndex == index)
        {
            driverIndex = -1;
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i].isInCar)
                {
                    driverIndex = i;
                    break;
                }
            }
        }

        UpdateCarState();
        if (controlsPlayer) RestoreOnFootHud(index);
    }

    private Vector3 FindExitPosition(int index)
    {
        Transform player = players[index].playerObj ? players[index].playerObj.transform : null;
        Vector3 side = transform.right * (index == 0 ? -2.5f : 2.5f);
        Vector3 origin = transform.position;
        if (PedestrianGround.TryFind(player, origin + side, 1.2f, 1.5f, out var exit)) return exit;
        if (PedestrianGround.TryFind(player, origin - transform.forward * 3f, 1.2f, 1.5f, out exit)) return exit;
        if (PedestrianGround.TryFind(player, origin - side, 1.2f, 1.5f, out exit)) return exit;
        return PedestrianGround.TryFind(player, origin, 1.2f, 1.5f, out exit) ? exit : origin + side;
    }

    private void RestoreOnFootHud(int index)
    {
        var hud = GameUI.GameHUDManager.Instance;
        if (!hud) hud = FindFirstObjectByType<GameUI.GameHUDManager>(FindObjectsInactive.Include);
        if (hud) hud.ShowForOnFootPlayer(index);
    }

    public void SetPlayerInCarNetwork(int index, bool inCar)
    {
        if (index < 0 || index >= players.Length) return;
        if (players[index].isInCar == inCar) return;

        if (inCar) GetIn(index);
        else GetOut(index);
    }

    public void UpdateCarState()
    {
        bool anyoneInCar = false;
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].isInCar)
            {
                anyoneInCar = true;
                break;
            }
        }

        bool isNetwork = (CoopNetwork.CoopNetworkManager.Instance != null && 
                          CoopNetwork.CoopNetworkManager.Instance.CurrentRole != CoopNetwork.NetworkRole.Offline);

        int localSlot = isNetwork ? CoopNetwork.CoopNetworkManager.Instance.LocalPlayerSlot : offlineCameraSlot;
        if (isNetwork)
        {
            // Both peers choose the same driver even when the two seat changes arrive out of order.
            int hostSlot = CoopNetwork.CoopNetworkManager.Instance.IsHost ? localSlot : 1 - localSlot;
            int guestSlot = 1 - hostSlot;
            driverIndex = -1;
            if (hostSlot >= 0 && hostSlot < players.Length && players[hostSlot].isInCar)
                driverIndex = hostSlot;
            else if (guestSlot >= 0 && guestSlot < players.Length && players[guestSlot].isInCar)
                driverIndex = guestSlot;
        }
        bool localPlayerInCar = localSlot >= 0 && localSlot < players.Length && players[localSlot].isInCar;
        bool cameraChanged = carCamera != null && carCamera.activeSelf != localPlayerInCar;
        if (carCamera != null) carCamera.SetActive(localPlayerInCar);

        for (int i = 0; i < players.Length; i++)
        {
            GameObject playerCamera = players[i].playerCam;
            if (playerCamera == null) continue;
            bool shouldShow = i == localSlot && !localPlayerInCar;
            cameraChanged |= playerCamera.activeSelf != shouldShow;
            playerCamera.SetActive(shouldShow);
        }

        if (carScript == null) carScript = GetComponent<EasyCar>();
        if (carScript != null)
        {
            if (isNetwork)
            {
                carScript.enabled = (driverIndex == localSlot);
            }
            else
            {
                carScript.enabled = anyoneInCar;
            }
        }

        if (cameraChanged)
        {
            // Drop the outgoing camera's blend so on-foot look input works immediately.
            var mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.TryGetComponent<CinemachineBrain>(out var brain))
                brain.ResetState();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void NotifyNetworkVehicleSync()
    {
        CoopNetwork.CoopVehicleSync vSync = GetComponent<CoopNetwork.CoopVehicleSync>();
        if (vSync != null)
        {
            vSync.SendImmediateState();
        }
    }
}
