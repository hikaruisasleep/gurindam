using UnityEngine;

namespace Gurindam.VFX
{
    /// <summary>
    /// Drives a single pooled slash ribbon instance using a cached MaterialPropertyBlock
    /// with zero per-swing heap allocations.
    /// </summary>
    public class SlashRibbonController : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int HdrMultiplierId = Shader.PropertyToID("_HdrMultiplier");

        [Header("References")]
        [SerializeField] private MeshRenderer ribbonRenderer;
        [SerializeField] private ParticleSystem subEmitter;

        [Header("Playback")]
        [SerializeField] private float duration = 0.26f;
        [SerializeField] private AnimationCurve progressCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2.5f),
            new Keyframe(0.55f, 0.65f, 1.0f, 1.0f),
            new Keyframe(1f, 1f, 0.4f, 0f));
        [SerializeField] private bool useUnscaledTime = false;

        private MaterialPropertyBlock propertyBlock;
        private Transform homeParent;
        private float elapsed;
        private float currentProgress;
        private float activeHdrMultiplier = 1f;
        private float activePlaybackSpeed = 1f;
        private bool isPlaying;

        public bool IsPlaying => isPlaying;
        public float CurrentProgress => currentProgress;
        public float Duration => duration;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (ribbonRenderer == null)
            {
                ribbonRenderer = GetComponentInChildren<MeshRenderer>(true);
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
        }

        /// <summary>
        /// Assigns component references and duration (used by Editor setup and unit tests).
        /// </summary>
        public void ConfigureReferences(MeshRenderer renderer, ParticleSystem particles, float playbackDuration)
        {
            ribbonRenderer = renderer;
            subEmitter = particles;
            duration = Mathf.Max(0.01f, playbackDuration);
            EnsureInitialized();
        }

        /// <summary>
        /// Sets the parent transform to return to when stopped/deactivated.
        /// </summary>
        public void SetHomeParent(Transform home)
        {
            homeParent = home;
        }

        /// <summary>
        /// Resets playback state, applies initial MaterialPropertyBlock values, activates the object,
        /// and plays the optional child particle sub-emitter.
        /// </summary>
        public void Trigger(Vector3 pos, Quaternion rot, float scale = 1f, float hdrMultiplier = 1f, Transform followParent = null, float playbackSpeed = 1f)
        {
            EnsureInitialized();

            transform.SetParent(followParent, false);
            transform.SetPositionAndRotation(pos, rot);
            transform.localScale = Vector3.one * scale;

            elapsed = 0f;
            isPlaying = true;
            activeHdrMultiplier = hdrMultiplier;
            activePlaybackSpeed = Mathf.Max(0.05f, playbackSpeed);
            currentProgress = EvaluateCurve(0f);

            ApplyPropertyBlock();

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (subEmitter != null)
            {
                var main = subEmitter.main;
                main.simulationSpeed = activePlaybackSpeed;
                subEmitter.Clear(true);
                subEmitter.Play(true);
            }
        }

        private void Update()
        {
            if (!isPlaying)
            {
                return;
            }

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            TickPlayback(dt);
        }

        /// <summary>
        /// Advances normalized playback time and updates _Progress via MaterialPropertyBlock.
        /// </summary>
        public void TickPlayback(float deltaTime)
        {
            if (!isPlaying)
            {
                return;
            }

            EnsureInitialized();

            elapsed += Mathf.Max(0f, deltaTime) * activePlaybackSpeed;
            float normalized = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            currentProgress = EvaluateCurve(normalized);

            ApplyPropertyBlock();

            if (normalized >= 1f)
            {
                StopImmediate();
            }
        }

        /// <summary>
        /// Immediately stops playback and returns the ribbon to its inactive pooled state.
        /// </summary>
        public void StopImmediate()
        {
            isPlaying = false;

            if (subEmitter != null)
            {
                subEmitter.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            if (homeParent != null && transform.parent != homeParent)
            {
                transform.SetParent(homeParent, false);
            }
        }

        private float EvaluateCurve(float normalizedTime)
        {
            return progressCurve != null && progressCurve.length > 0
                ? progressCurve.Evaluate(normalizedTime)
                : normalizedTime;
        }

        private void ApplyPropertyBlock()
        {
            if (ribbonRenderer == null)
            {
                return;
            }

            ribbonRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(ProgressId, currentProgress);
            propertyBlock.SetFloat(HdrMultiplierId, activeHdrMultiplier);
            ribbonRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
