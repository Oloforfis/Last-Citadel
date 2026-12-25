using UnityEngine;

namespace LastCitadel.VFX
{
    // Put this on the GameObject containing the Animator; wire three Animation Events.
    [DisallowMultipleComponent]
    public sealed class WarriorSwordVfx : MonoBehaviour
    {
        [Header("Prefabs from Assets/LastCitadel/VFX/Prefabs")]
        [SerializeField] private SwordVfxEffect whirlwindPrefab;
        [SerializeField] private SwordVfxEffect swordWavePrefab;
        [SerializeField] private Material fallbackGlowMaterial;

        [Header("World-space origin and facing")]
        [Tooltip("At ground/feet level; default is this GameObject's position.")]
        [SerializeField] private Transform footOrigin;
        [Tooltip("Gameplay facing (+Z); defaults to this GameObject.")]
        [SerializeField] private Transform forwardReference;
        [Tooltip("Optional body renderer used to measure height in world units.")]
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private bool inferHeightFromBody = true;
        [SerializeField, Min(.01f)] private float characterHeight = 1.8f;

        [Header("Timings and size")]
        [Tooltip("Active phase frames 26–90 of Skill_01, at 30 fps.")]
        [SerializeField, Min(.05f)] private float whirlwindSeconds = 64f/30f;
        [SerializeField, Min(.05f)] private float waveSeconds = .78f;
        [SerializeField, Min(.1f)] private float waveRangeInHeights = 5.2f;
        [SerializeField, Min(0f)] private float waveSpawnOffsetInHeights = .65f;

        private float height;
        private SwordVfxEffect activeWhirl;
        private Transform Feet => footOrigin != null ? footOrigin : transform;
        private Transform Facing => forwardReference != null ? forwardReference : transform;

        private void Awake()
        {
            height = characterHeight;
            if (inferHeightFromBody)
            {
                if (bodyRenderer == null)
                {
                    foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (r.name.ToLowerInvariant().Contains("body"))
                        {
                            bodyRenderer = r;
                            break;
                        }
                    }
                }
                if (bodyRenderer != null && bodyRenderer.bounds.size.y > .01f)
                    height = bodyRenderer.bounds.size.y;
            }
        }

        // Animation Event: Skill_01_Sword_Whirlwind, Blender frame 26 = 0.833 seconds.
        public void WhirlwindStart()
        {
            if (activeWhirl != null) activeWhirl.StopSoft();
            activeWhirl = Spawn(whirlwindPrefab, SwordVfxEffect.EffectKind.Whirlwind,
                Feet.position, Facing.forward, Feet, whirlwindSeconds,0f);
        }

        // Animation Event: Skill_01_Sword_Whirlwind, frame 90 = 2.967 seconds.
        public void WhirlwindStop()
        {
            if (activeWhirl != null) activeWhirl.StopSoft();
            activeWhirl = null;
        }

        // Animation Event: Skill_02_Charged_Sword_Wave, frame 36 = 1.167 seconds.
        public void SwordWaveRelease()
        {
            Vector3 f = Vector3.ProjectOnPlane(Facing.forward, Vector3.up);
            if (f.sqrMagnitude < .0001f) f = Vector3.forward;
            f.Normalize();
            Spawn(swordWavePrefab, SwordVfxEffect.EffectKind.SwordWave,
                Feet.position + f * (height*waveSpawnOffsetInHeights), f, null,
                waveSeconds,waveRangeInHeights);
        }

        public void CancelSkills() { WhirlwindStop(); }

        private SwordVfxEffect Spawn(SwordVfxEffect prefab, SwordVfxEffect.EffectKind kind,
            Vector3 position, Vector3 forward, Transform follow, float seconds, float range)
        {
            SwordVfxEffect instance;
            if (prefab != null) instance = Instantiate(prefab, position, Quaternion.identity);
            else instance = new GameObject("LC_" + kind + "_VFX").AddComponent<SwordVfxEffect>();
            instance.Play(kind,height,seconds,range,follow,position,forward,fallbackGlowMaterial);
            return instance;
        }

        private void OnDisable()
        {
            if (activeWhirl != null) activeWhirl.StopSoft();
            activeWhirl = null;
        }

        [ContextMenu("Test Whirlwind (Play Mode)")]
        private void TestWhirl() { if (Application.isPlaying) WhirlwindStart(); }

        [ContextMenu("Test Sword Wave (Play Mode)")]
        private void TestWave() { if (Application.isPlaying) SwordWaveRelease(); }
    }
}
