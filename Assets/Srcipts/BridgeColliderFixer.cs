using UnityEngine;

/// <summary>
/// Gắn MeshCollider chuẩn xác theo từng mảnh lưới của Bridge 2,
/// dọn dẹp các collider thừa/rỗng để tránh xung đột vật lý gây giật lắc.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class BridgeColliderFixer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoInit()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
        {
            EnsureBridgeColliders();
        };
    }

    void Awake()
    {
        EnsureBridgeColliders();
    }

    public static void EnsureBridgeColliders()
    {
        // 1. Tìm GameObject Bridge 2 trong scene
        GameObject bridge = GameObject.Find("Bridge 2");
        if (bridge == null)
        {
            var allRoots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var r in allRoots)
            {
                if (r.name.IndexOf("Bridge", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bridge = r;
                    break;
                }
            }
        }

        if (bridge == null) return;

        // 2. Xóa các sàn phụ trùng lặp gây rung lắc
        Transform oldSafety = bridge.transform.Find("Bridge_SafetyFloor");
        if (oldSafety != null)
        {
            Destroy(oldSafety.gameObject);
        }

        // 3. Dọn dẹp MeshCollider rỗng ở root (tránh lỗi PhysX)
        MeshCollider rootMc = bridge.GetComponent<MeshCollider>();
        if (rootMc != null && rootMc.sharedMesh == null)
        {
            Destroy(rootMc);
        }

        // 4. Gắn MeshCollider cho mọi MeshFilter con của Bridge
        MeshFilter[] meshFilters = bridge.GetComponentsInChildren<MeshFilter>(true);
        int addedCount = 0;

        foreach (var mf in meshFilters)
        {
            if (mf.sharedMesh == null) continue;

            MeshCollider mc = mf.GetComponent<MeshCollider>();
            if (mc == null)
            {
                mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                addedCount++;
            }
            else if (mc.sharedMesh == null)
            {
                mc.sharedMesh = mf.sharedMesh;
                addedCount++;
            }
        }

        Debug.Log($"<color=cyan>[BridgeColliderFixer] Đã gắn xong {addedCount} MeshCollider chuẩn cho {bridge.name}!</color>");
    }
}
