using System.Collections.Generic;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Script gắn vào Hàng rào Thuế quan của Donald Trump (HangRao.prefab).
    /// Chức năng:
    /// - Đứng vững vàng, cắm chắc chắn xuống đất (khóa xoay chống đổ nghiêng).
    /// - CHẶN ĐỨNG mọi đòn tấn công bay tới (Microsoft, đạn, mưa tiền Dolla).
    /// - HẤT VĂNG NGƯỢC RA: Phản đòn bay thẳng ngược lại vào mặt Boss Bill Gates!
    /// </summary>
    public class TrumpBarrier : MonoBehaviour
    {
        [Header("--- THÔNG SỐ PHẢN ĐÒN (REFLECT) ---")]
        [Tooltip("Lực hất văng đạn ngược lại (m/s)")]
        public float reflectSpeed = 35f;

        [Tooltip("Sát thương phản đòn nếu là đạn thông thường đập ngược lại Boss")]
        public float reflectedDamage = 24f;

        // Lưu danh sách các vật thể vừa bị phản đòn để tránh phản nhiều lần trong 1 frame
        private HashSet<int> reflectedObjects = new HashSet<int>();
        private Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Khóa xoay để hàng rào luôn đứng thẳng sừng sững, không bị xô lệch ngã lăn ra đất
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            // Đảm bảo hàng rào mang Tag 'PlayerWeapon' để bản thân hàng rào khi rớt trúng Boss cũng đè mất máu
            if (!CompareTag("PlayerWeapon"))
            {
                try { gameObject.tag = "PlayerWeapon"; } catch { }
            }
        }

        // Bắt va chạm xuyên qua (Trigger)
        void OnTriggerEnter(Collider other)
        {
            ProcessHit(other.gameObject);
        }

        // Bắt va chạm vật lý (Solid)
        void OnCollisionEnter(Collision collision)
        {
            ProcessHit(collision.gameObject);
        }

        private void ProcessHit(GameObject incomingObj)
        {
            if (incomingObj == null) return;

            int objId = incomingObj.GetInstanceID();
            if (reflectedObjects.Contains(objId)) return;

            string objName = incomingObj.name.ToLower();
            bool isEnemyAttack = incomingObj.CompareTag("Projectile") || 
                                incomingObj.CompareTag("Enemy") || 
                                incomingObj.CompareTag("BossAttack") ||
                                objName.Contains("microsoft") || 
                                objName.Contains("dolla") || 
                                objName.Contains("dollar");

            // Chỉ chặn và phản đòn các chiêu thức của Boss / địch (không phản gậy hoặc báo của đồng đội)
            if (!isEnemyAttack) return;

            reflectedObjects.Add(objId);

            // 1. Tính toán hướng phản đòn: Ưu tiên hất thẳng về hướng Boss Bill Gates
            Vector3 reflectDirection = Vector3.forward;
            GameObject boss = GameObject.Find("BillGates");
            if (boss != null)
            {
                reflectDirection = (boss.transform.position - incomingObj.transform.position);
                reflectDirection.y = 0.5f; // Hơi bay chếch lên một chút cho đẹp mắt
                reflectDirection.Normalize();
            }
            else
            {
                // Nếu không tìm thấy Boss, hất ngược ra xa bức tường
                reflectDirection = (incomingObj.transform.position - transform.position);
                reflectDirection.y = 0.5f;
                if (reflectDirection.sqrMagnitude < 0.01f) reflectDirection = transform.forward;
                reflectDirection.Normalize();
            }

            // 2. XỬ LÝ NẾU LÀ ĐÒN BẮN MICROSOFT CỦA BILL GATES
            MicrosoftProjectile ms = incomingObj.GetComponent<MicrosoftProjectile>();
            if (ms != null)
            {
                ms.Reflect(reflectDirection, reflectSpeed);
                Debug.Log("<color=cyan><b>[HÀNG RÀO TRUMP] Đã chặn đứng logo Microsoft và hất văng ngược lại!</b></color>");
                return;
            }

            // 3. XỬ LÝ NẾU LÀ CỌC TIỀN DOLLA HOẶC ĐẠN BAY KHÁC CỦA ĐỊCH
            Rigidbody projRb = incomingObj.GetComponent<Rigidbody>();
            if (projRb != null)
            {
                projRb.isKinematic = false;
                projRb.useGravity = true;
                projRb.linearVelocity = reflectDirection * reflectSpeed;
                projRb.angularVelocity = new Vector3(Random.Range(-25f, 25f), Random.Range(-25f, 25f), Random.Range(-25f, 25f));
            }
            else
            {
                incomingObj.transform.position += reflectDirection * 2f;
            }

            // Đổi phe sang người chơi
            try { incomingObj.tag = "PlayerWeapon"; } catch { }

            // Gắn WeaponDamage để đòn này bay trúng ai thì kẻ đó bị trừ máu
            var wd = incomingObj.GetComponent<WeaponDamage>() ?? incomingObj.AddComponent<WeaponDamage>();
            wd.SetReflectedDamage(reflectedDamage);
            wd.weaponName = $"{incomingObj.name} Bị Phản Đòn";

            Debug.Log($"<color=cyan><b>[HÀNG RÀO TRUMP] Đã hất văng vật thể '{incomingObj.name}' ngược trở lại!</b></color>");
        }
    }
}
