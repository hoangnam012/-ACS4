using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace GameUI
{
    [DefaultExecutionOrder(-100)]
    public sealed class TrumpTimeStop : MonoBehaviour
    {
        internal const string CastAction = "TrumpTimeStop";
        private static TrumpTimeStop active;
        public static bool IsActive => active != null;

        private DonalTrumpController caster;
        private CharacterHealth health;
        private Animator animator;
        private AnimatorUpdateMode previousUpdateMode;
        private float previousScale;
        private double resumeAt;
        private VolumeProfile profile;
        private Material grayImage;
        private readonly Dictionary<Graphic, (Color color, Material material)> graphics = new();
        private readonly Dictionary<UniversalAdditionalCameraData, (bool post, LayerMask mask)> cameras = new();

        internal static bool TryBegin(DonalTrumpController trump)
        {
            if (IsActive || !trump || !trump.gameObject.activeInHierarchy || Time.timeScale <= 0f) return false;
            var health = trump.GetComponent<CharacterHealth>();
            if (health && health.isDead) return false;
            var effect = new GameObject("Trump Time Stop").AddComponent<TrumpTimeStop>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(effect.gameObject, trump.gameObject.scene);
            active = effect;
            effect.Begin(trump, health);
            return true;
        }

        private void Begin(DonalTrumpController trump, CharacterHealth trumpHealth)
        {
            caster = trump;
            health = trumpHealth;
            previousScale = Time.timeScale;
            resumeAt = Time.unscaledTimeAsDouble + Mathf.Max(0.1f, trump.timeStopDuration);
            animator = trump.GetComponent<Animator>();
            if (animator)
            {
                previousUpdateMode = animator.updateMode;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10000f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<ColorAdjustments>(false).saturation.Override(-100f);
            volume.profile = profile;
            var shader = Resources.Load<Shader>("TrumpTimeStopUI");
            if (shader) grayImage = new Material(shader);
            foreach (var graphic in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (graphic.gameObject.scene != gameObject.scene) continue;
                graphics.Add(graphic, (graphic.color, graphic.material));
                var color = graphic.color;
                float gray = color.grayscale;
                graphic.color = new Color(gray, gray, gray, color.a);
                if (grayImage && (graphic is Image || graphic is RawImage)) graphic.material = grayImage;
            }

            EnableCameraPostProcessing();
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (!caster || !caster.gameObject.activeInHierarchy || (health && health.isDead) ||
                Time.unscaledTimeAsDouble >= resumeAt)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }
            EnableCameraPostProcessing();
        }

        private void EnableCameraPostProcessing()
        {
            foreach (var camera in Camera.allCameras)
            {
                if (camera.gameObject.scene != gameObject.scene ||
                    !camera.TryGetComponent<UniversalAdditionalCameraData>(out var data) || cameras.ContainsKey(data)) continue;
                cameras.Add(data, (data.renderPostProcessing, data.volumeLayerMask));
                data.volumeLayerMask = data.volumeLayerMask.value | (1 << gameObject.layer);
                data.renderPostProcessing = true;
            }
        }

        private void OnDisable()
        {
            if (active != this) return;
            active = null;
            if (Time.timeScale == 0f) Time.timeScale = previousScale;
            if (animator) animator.updateMode = previousUpdateMode;
            foreach (var pair in cameras)
            {
                if (!pair.Key) continue;
                pair.Key.renderPostProcessing = pair.Value.post;
                pair.Key.volumeLayerMask = pair.Value.mask;
            }
            foreach (var pair in graphics)
            {
                if (!pair.Key) continue;
                pair.Key.color = pair.Value.color;
                if (grayImage && pair.Key.material == grayImage)
                    pair.Key.material = pair.Value.material == pair.Key.defaultMaterial ? null : pair.Value.material;
            }
            if (TryGetComponent<Volume>(out var volume)) volume.enabled = false;
            if (profile) Destroy(profile);
            if (grayImage) Destroy(grayImage);
        }
    }
}
