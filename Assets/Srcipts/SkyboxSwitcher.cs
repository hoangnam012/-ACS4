using UnityEngine;
public class SkyboxSwitcher : MonoBehaviour
{
    public Material daySkybox; // Kéo file CasualDay vào đây
    public void SwitchToDaySkybox()
    {
        RenderSettings.skybox = daySkybox;
        DynamicGI.UpdateEnvironment(); // Cập nhật lại ánh sáng môi trường
    }
}