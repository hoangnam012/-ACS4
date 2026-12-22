using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameUI
{
    [DefaultExecutionOrder(100)]
    public sealed class BillGatesWaypoint : MonoBehaviour
    {
        [SerializeField] private CarEnterExit seats;
        [SerializeField] private TeamWastedController wasted;
        [SerializeField] private BillGatesAI boss;
        [SerializeField] private TMP_FontAsset labelFont;

        private GameObject overlay;
        private RectTransform arrow;
        private TextMeshProUGUI rangeLabel;
        private CharacterHealth bossHealth;
        private int lastDistance = -1;

        private void LateUpdate()
        {
            if (!bossHealth && boss) bossHealth = boss.GetComponent<CharacterHealth>();
            bool show = seats && seats.GameplayStarted && (!wasted || !wasted.IsWasted) &&
                        boss && boss.gameObject.activeInHierarchy && (!bossHealth || !bossHealth.isDead);
            if (!show)
            {
                if (overlay) overlay.SetActive(false);
                return;
            }

            var network = CoopNetwork.CoopNetworkManager.Instance;
            int slot = network && network.CurrentRole != CoopNetwork.NetworkRole.Offline ? network.LocalPlayerSlot : 0;
            if (slot < 0 || slot >= seats.players.Length) return;
            var player = seats.players[slot];
            Transform origin = player.isInCar ? seats.transform : player.playerObj ? player.playerObj.transform : null;
            if (!origin)
            {
                if (overlay) overlay.SetActive(false);
                return;
            }

            if (!overlay) BuildOverlay();
            overlay.SetActive(true);
            Vector3 toBoss = Vector3.ProjectOnPlane(boss.transform.position - origin.position, Vector3.up);
            Vector3 cameraForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (cameraForward.sqrMagnitude < 0.001f)
                cameraForward = Vector3.Cross(transform.right, Vector3.up);
            int distance = Mathf.RoundToInt(toBoss.magnitude);
            float bearing = distance > 0 ? Vector3.SignedAngle(cameraForward, toBoss, Vector3.up) : 0f;
            arrow.localRotation = Quaternion.Euler(0f, 0f, -bearing);
            if (distance == lastDistance) return;
            lastDistance = distance;
            rangeLabel.SetText("{0:0} m", distance);
        }

        private void BuildOverlay()
        {
            overlay = new GameObject("BillGatesWaypointHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            RectTransform plate = Rect("Waypoint", overlay.transform, new Vector2(205f, 60f),
                new Vector2(0f, -58f), new Vector2(0.5f, 1f));
            Paint(plate, new Color32(13, 17, 22, 224));
            arrow = Rect("Bearing", plate, new Vector2(40f, 40f), new Vector2(-70f, 0f), Vector2.one * 0.5f);
            Color accent = new Color32(255, 204, 112, 255);
            Paint(Rect("Shaft", arrow, new Vector2(5f, 24f), new Vector2(0f, -3f), Vector2.one * 0.5f), accent);
            var left = Rect("Left", arrow, new Vector2(5f, 15f), new Vector2(-4f, 7f), Vector2.one * 0.5f);
            left.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Paint(left, accent);
            var right = Rect("Right", arrow, new Vector2(5f, 15f), new Vector2(4f, 7f), Vector2.one * 0.5f);
            right.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Paint(right, accent);
            Text("Boss", "BILL GATES", plate, 22f, 12f, Color.white).fontStyle = FontStyles.Bold;
            rangeLabel = Text("Distance", string.Empty, plate, 18f, -13f, accent);
        }

        private TextMeshProUGUI Text(string objectName, string value, Transform parent, float size, float y, Color color)
        {
            var rect = Rect(objectName, parent, new Vector2(138f, 25f), new Vector2(19f, y), Vector2.one * 0.5f);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (labelFont) label.font = labelFont;
            label.text = value;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string objectName, Transform parent, Vector2 size, Vector2 position, Vector2 anchor)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static void Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private void OnDisable()
        {
            if (overlay) overlay.SetActive(false);
        }

        private void OnDestroy()
        {
            if (overlay) Destroy(overlay);
        }
    }
}
