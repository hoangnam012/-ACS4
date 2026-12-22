using CoopNetwork;
using UnityEngine;

namespace GameUI
{
    public sealed class TeammateRevive : MonoBehaviour
    {
        public const string RequestAction = "RequestTeammateRevive";

        [SerializeField] private CarEnterExit seats;
        [SerializeField, Min(0.1f)] private float reviveDistance = 3f;
        [SerializeField, Min(0.1f)] private float holdSeconds = 3f;
        [SerializeField, Range(0.01f, 1f)] private float healthFraction = 0.5f;

        private int holdingSlot = -1;
        private int holdingRevision;
        private double startedAt;
        private bool submitted;
        private bool showPrompt;
        private float progress;

        private void Update()
        {
            var network = CoopNetworkManager.Instance;
            int rescuer = network && network.CurrentRole != NetworkRole.Offline ? network.LocalPlayerSlot : -1;
            if (network && network.CurrentRole == NetworkRole.DedicatedServer)
            {
                ResetHold();
                return;
            }

            // Offline play can use J from whichever teammate is still standing.
            if (rescuer < 0) rescuer = CanRevive(0, out _) ? 0 : 1;
            TickHold(rescuer, Application.isFocused && Input.GetKey(KeyCode.J), Time.unscaledTimeAsDouble, network);
        }

        private void TickHold(int rescuer, bool held, double now, CoopNetworkManager network)
        {
            if (!CanRevive(rescuer, out var target))
            {
                ResetHold();
                return;
            }

            showPrompt = true;
            if (!held || holdingSlot != rescuer || holdingRevision != target.ReviveRevision)
            {
                holdingSlot = held ? rescuer : -1;
                holdingRevision = target.ReviveRevision;
                startedAt = now;
                submitted = false;
                progress = 0f;
            }

            if (!held || submitted) return;
            double elapsed = now - startedAt;
            progress = Mathf.Clamp01((float)(elapsed / holdSeconds));
            if (elapsed < holdSeconds) return;

            submitted = true;
            if (network && network.CurrentRole == NetworkRole.Client)
                network.SendCombatAction(rescuer, RequestAction, 0f, holdingRevision);
            else
                TryRevive(rescuer, holdingRevision);
        }

        public bool TryRevive(int rescuer, int targetRevision)
        {
            if (!CanRevive(rescuer, out var target) || target.ReviveRevision != targetRevision) return false;
            target.ReviveFromTeammate(healthFraction);
            return true;
        }

        private bool CanRevive(int rescuer, out CharacterHealth target)
        {
            target = null;
            if (!seats || !seats.GameplayStarted || seats.players.Length < 2 || rescuer < 0 || rescuer > 1)
                return false;

            var standing = seats.players[rescuer];
            var downed = seats.players[1 - rescuer];
            if (standing == null || downed == null || standing.isInCar || downed.isInCar ||
                !standing.playerObj || !downed.playerObj || !standing.playerObj.activeInHierarchy || !downed.playerObj.activeInHierarchy)
                return false;

            if ((standing.playerObj.transform.position - downed.playerObj.transform.position).sqrMagnitude > reviveDistance * reviveDistance)
                return false;

            if (!standing.playerObj.TryGetComponent(out CharacterHealth rescuerHealth) || rescuerHealth.isDead)
                return false;

            return downed.playerObj.TryGetComponent(out target) && target.isDead && target.maxHealth > 0f;
        }

        private void OnGUI()
        {
            if (!showPrompt) return;
            var box = new Rect((Screen.width - 240f) * 0.5f, Screen.height * 0.72f, 240f, 42f);
            GUI.Box(box, submitted ? "Đang cứu đồng đội..." : $"Giữ J để cứu đồng đội ({progress:P0})");
        }

        private void ResetHold()
        {
            holdingSlot = -1;
            submitted = false;
            showPrompt = false;
            progress = 0f;
        }

        private void OnDisable() => ResetHold();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetHold();
        }
    }
}
