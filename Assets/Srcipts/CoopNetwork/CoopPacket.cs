using System;
using UnityEngine;

namespace CoopNetwork
{
    public enum PacketType
    {
        ConnectRequest,
        ConnectAccepted,
        PlayerSync,
        CombatAction,
        VehicleSync,
        BossSync,
        Ping,
        Disconnect,
        StartGame
    }

    [Serializable]
    public class NetworkEnvelope
    {
        public string type;
        public string payload;

        public NetworkEnvelope() { }

        public NetworkEnvelope(PacketType packetType, object payloadObj)
        {
            type = packetType.ToString();
            payload = JsonUtility.ToJson(payloadObj);
        }

        public T GetPayload<T>()
        {
            return JsonUtility.FromJson<T>(payload);
        }
    }

    [Serializable]
    public class ConnectRequestData
    {
        public string playerName;
        public int preferredSlot; // 0 = Obama, 1 = Donald Trump
    }

    [Serializable]
    public class ConnectAcceptedData
    {
        public int assignedPlayerId;
        public int assignedSlot;   // 0 = Obama, 1 = Donald Trump
        public int hostSlot;       // 0 = Obama, 1 = Donald Trump (Slot của chủ phòng)
        public bool isHost;
        public float spawnX, spawnY, spawnZ;
    }

    [Serializable]
    public class StartGameData
    {
        public string sceneName = "SampleScene";
        public int hostSlot;
        public int clientSlot;
    }

    [Serializable]
    public class PlayerSyncData
    {
        public int playerId;
        public int characterSlot; // 0 = Obama, 1 = Trump
        public float posX, posY, posZ;
        public float rotY;
        public bool isWalk;
        public bool isRun;
        public bool isArmed;
        public bool isInCar;
        public bool isDead;
        public float currentHP;
        public float maxHP;
        public int reviveRevision;
    }

    [Serializable]
    public class CombatActionData
    {
        public int playerId;
        public int characterSlot;
        public string actionName; // "Attack1", "Attack2", "Attack3", "AttackWifi", "TakeDamage"
        public float value;
        public int reviveRevision;
    }

    public enum VehicleIntroMessage { None, ClientReady, Release }

    [Serializable]
    public class VehicleSyncData
    {
        public int driverPlayerId; // -1 nếu không ai lái, 0 hoặc 1 nếu có người lái
        public float posX, posY, posZ;
        public float rotX, rotY, rotZ;
        public float velocityX, velocityY, velocityZ;
        public VehicleIntroMessage introMessage;
        public double clientReadySentAt;
        public double hostReadyProcessingTime;
        public bool player0InCar;
        public bool player1InCar;
    }

    [Serializable]
    public class BossSyncData
    {
        public float posX, posY, posZ;
        public float rotY;
        public string actionName;
        public float currentHP;
        public float maxHP;

        public bool isWalk;
        public bool isAttacking;
    }

    [Serializable]
    public class PingData
    {
        public long timestamp;
    }
}
