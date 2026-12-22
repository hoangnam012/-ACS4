using UnityEngine;

namespace CoopNetwork
{
    public class CoopVehicleSync : MonoBehaviour
    {
        [Header("--- THÔNG SỐ NỘI SUY XE ---")]
        public float positionLerpSpeed = 15f;
        public float rotationLerpSpeed = 15f;

        private EasyCar carController;
        private CarEnterExit seats;
        private VehicleSyncData pendingState;
        private Vector3 targetPosition;
        private Quaternion targetRotation;
        private Vector3 targetVelocity;
        private double receivedAt;
        private double nextSendAt;
        private float previousPredictionTime;
        private bool hasRemotePose;
        private double nextReadyAt;
        private double clientReadySentAt = -1d;
        private double clientReadyReceivedAt;
        private double releaseAt = -1d;
        private double introWaitStartedAt = -1d;
        private const double IntroReleaseDelay = 0.5d;
        private const double IntroWaitTimeout = 3.0d;

        public bool CanApplyLocalCarMotion
        {
            get
            {
                var network = CoopNetworkManager.Instance;
                if (network == null || network.CurrentRole == NetworkRole.Offline) return true;
                if (!seats || !seats.GameplayStarted) return false;
                return seats.driverIndex == network.LocalPlayerSlot || (seats.driverIndex == -1 && network.IsHost);
            }
        }

        public bool TryReleaseIntro()
        {
            var network = CoopNetworkManager.Instance;
            if (network == null || (!network.HasConnectedGuest && network.CurrentRole != NetworkRole.Client))
                return true;

            double now = Time.realtimeSinceStartupAsDouble;
            if (introWaitStartedAt < 0d) introWaitStartedAt = now;

            // Tránh treo vô hạn nếu 1 máy bị lag, rớt gói tin hoặc chưa kịp qua cutscene
            if (now - introWaitStartedAt >= IntroWaitTimeout)
                return true;

            if (releaseAt >= 0d) return now >= releaseAt;

            if (network.IsHost && clientReadySentAt >= 0d)
            {
                releaseAt = now + IntroReleaseDelay;
                network.SendVehicleSync(new VehicleSyncData
                {
                    introMessage = VehicleIntroMessage.Release,
                    clientReadySentAt = clientReadySentAt,
                    hostReadyProcessingTime = now - clientReadyReceivedAt
                });
            }
            else if (network.CurrentRole == NetworkRole.Client && now >= nextReadyAt)
            {
                nextReadyAt = now + PassengerSyncInterval;
                network.SendVehicleSync(new VehicleSyncData
                {
                    introMessage = VehicleIntroMessage.ClientReady,
                    clientReadySentAt = now
                });
            }
            return false;
        }

        private void ReceiveIntroMessage(VehicleSyncData data, CoopNetworkManager network)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (data.introMessage == VehicleIntroMessage.ClientReady && network.IsHost && releaseAt < 0d)
            {
                clientReadySentAt = data.clientReadySentAt;
                clientReadyReceivedAt = now;
            }
            else if (data.introMessage == VehicleIntroMessage.Release && network.CurrentRole == NetworkRole.Client && releaseAt < 0d)
            {
                // Estimate transit time from the round trip without comparing the peers' clocks.
                double transit = System.Math.Max(0d, (now - data.clientReadySentAt - data.hostReadyProcessingTime) * 0.5d);
                releaseAt = now + System.Math.Max(0d, IntroReleaseDelay - transit);
            }
        }

        private const float DriverSyncInterval = 0.04f;
        private const float PassengerSyncInterval = 0.25f;
        private const float PredictionLimit = 0.10f;

        void Awake()
        {
            carController = GetComponent<EasyCar>();
            seats = GetComponent<CarEnterExit>();
        }

        public void BeginGameplay()
        {
            if (pendingState != null)
            {
                var initialState = pendingState;
                pendingState = null;
                ReceiveRemoteState(initialState);
            }
            SendImmediateState();
        }

        void LateUpdate()
        {
            var network = CoopNetworkManager.Instance;
            if (!seats || !seats.GameplayStarted || network == null || network.CurrentRole == NetworkRole.Offline)
                return;

            bool drivesLocally = seats.driverIndex == network.LocalPlayerSlot;
            double now = Time.unscaledTimeAsDouble;
            if (drivesLocally)
            {
                hasRemotePose = false;
            }
            else if (hasRemotePose)
            {
                // Keep the replica moving between packets, then ease away the remaining error.
                float predictionTime = Mathf.Min((float)(now - receivedAt), PredictionLimit);
                Vector3 predictedPosition = targetPosition + targetVelocity * predictionTime;
                Vector3 advancedPosition = transform.position + targetVelocity * (predictionTime - previousPredictionTime);
                float dt = Time.unscaledDeltaTime;
                Vector3 position = Vector3.Lerp(advancedPosition, predictedPosition, 1f - Mathf.Exp(-positionLerpSpeed * dt));
                if (carController && carController.TryConstrainBridgeMotion(transform.position, position - transform.position,
                    out Vector3 movement, out float roadHeight))
                {
                    if ((movement - Vector3.ProjectOnPlane(position - transform.position, Vector3.up)).sqrMagnitude > 0.0001f)
                        position.y = roadHeight;
                    position.x = transform.position.x + movement.x;
                    position.z = transform.position.z + movement.z;
                }
                transform.position = position;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-rotationLerpSpeed * dt));
                previousPredictionTime = predictionTime;
            }

            if (now >= nextSendAt)
                SendImmediateState();
        }

        public void SendImmediateState()
        {
            var network = CoopNetworkManager.Instance;
            if (!seats || !seats.GameplayStarted || network == null || network.CurrentRole == NetworkRole.Offline)
                return;

            bool drivesLocally = seats.driverIndex == network.LocalPlayerSlot;
            Vector3 velocity = drivesLocally && carController ? carController.DriveVelocity : Vector3.zero;
            Vector3 position = transform.position;
            Vector3 rotation = transform.eulerAngles;
            nextSendAt = Time.unscaledTimeAsDouble + (drivesLocally ? DriverSyncInterval : PassengerSyncInterval);
            network.SendVehicleSync(new VehicleSyncData
            {
                driverPlayerId = seats.driverIndex,
                posX = position.x, posY = position.y, posZ = position.z,
                rotX = rotation.x, rotY = rotation.y, rotZ = rotation.z,
                velocityX = velocity.x, velocityY = velocity.y, velocityZ = velocity.z,
                player0InCar = seats.players.Length > 0 && seats.players[0].isInCar,
                player1InCar = seats.players.Length > 1 && seats.players[1].isInCar
            });
        }

        public void ReceiveRemoteState(VehicleSyncData data)
        {
            var network = CoopNetworkManager.Instance;
            if (!seats || data == null || network == null || network.CurrentRole == NetworkRole.Offline)
                return;
            if (data.introMessage != VehicleIntroMessage.None)
            {
                if (!seats.GameplayStarted) ReceiveIntroMessage(data, network);
                return;
            }
            if (!seats.GameplayStarted)
            {
                pendingState = data;
                return;
            }

            int remoteSlot = 1 - network.LocalPlayerSlot;
            int previousDriver = seats.driverIndex;
            bool remoteSeated = remoteSlot == 0 ? data.player0InCar : data.player1InCar;
            bool handsOff = previousDriver == remoteSlot && !remoteSeated;
            Vector3 position = new Vector3(data.posX, data.posY, data.posZ);
            Quaternion rotation = Quaternion.Euler(data.rotX, data.rotY, data.rotZ);

            if (handsOff)
            {
                // The departing driver owns this final pose, including the exit point.
                transform.SetPositionAndRotation(position, rotation);
                hasRemotePose = false;
            }

            // A peer owns its own seat only. Its snapshot of our seat can be stale.
            seats.SetPlayerInCarNetwork(remoteSlot, remoteSeated);
            if (seats.driverIndex != remoteSlot || data.driverPlayerId != remoteSlot)
            {
                hasRemotePose = false;
                return;
            }

            targetPosition = position;
            targetRotation = rotation;
            targetVelocity = new Vector3(data.velocityX, data.velocityY, data.velocityZ);
            receivedAt = Time.unscaledTimeAsDouble;
            previousPredictionTime = 0f;
            if (!hasRemotePose)
                transform.SetPositionAndRotation(targetPosition, targetRotation);
            hasRemotePose = true;
        }
    }
}
