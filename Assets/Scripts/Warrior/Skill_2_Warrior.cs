using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using LastCitadel.VFX;

public class Skill_2_Warrior : MonoBehaviour
{
    [Header("Параметры волны")]
    [SerializeField] private float damage = 80f;
    [SerializeField] private float widthStart = 2.5f;
    [SerializeField] private float widthEnd = 4.6f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float speed = 12f;
    [SerializeField] private float flightTime = 2f;
    [SerializeField] private float chargeTime = 1f;
    [SerializeField] private float cooldown = 8f;

    [Header("Поиск врагов")]
    [SerializeField] private LayerMask enemyMask;

    [Header("Визуал — префаб дизайнера (SwordVfxEffect)")]
    [SerializeField] private GameObject vfxPrefab;
    [SerializeField] private float characterHeight = 1.8f;
    [SerializeField] private float horizontalScale = 1f;

    [Header("Визуал — фолбэк (старый статичный префаб)")]
    [SerializeField] private GameObject waveVisualPrefab;

    [SerializeField] private bool isCharging = false;
    [SerializeField] private bool waveActive = false;
    [SerializeField] private float cooldownTimer = 0f;
    [SerializeField] private GameObject waveVisual;

    public bool IsReady => cooldownTimer <= 0f && !isCharging && !waveActive;

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (Keyboard.current.eKey.wasPressedThisFrame
            && IsReady
            && !PlayerActionState.BlockAttack)
        {
            StartCoroutine(Charge());
        }
    }

    private IEnumerator Charge()
    {
        isCharging = true;
        PlayerActionState.BlockAttack = true;
        PlayerActionState.BlockMovement = true;

        yield return new WaitForSeconds(chargeTime);

        isCharging = false;
        PlayerActionState.BlockAttack = false;
        PlayerActionState.BlockMovement = false;
        cooldownTimer = cooldown;

        Vector3 dir = transform.forward;
        dir.y = 0f;
        dir.Normalize();

        StartCoroutine(WaveFlight(dir));
    }

    private IEnumerator WaveFlight(Vector3 dir)
    {
        waveActive = true;
        HashSet<Health> alreadyHit = new();

        Vector3 origin = transform.position;
        float maxDistance = speed * flightTime;
        float traveled = 0f;

        if (vfxPrefab != null)
        {
            SwordVfxEffect fx = Instantiate(vfxPrefab).GetComponent<SwordVfxEffect>();
            if (fx != null)
            {
                fx.Play(SwordVfxEffect.EffectKind.SwordWave,
                    characterHeight,
                    flightTime,
                    maxDistance / characterHeight,
                    null,
                    origin,
                    dir);
            }
            else
            {
                Debug.LogError("На vfxPrefab нет компонента SwordVfxEffect.", this);
            }
        }
        else if (waveVisualPrefab != null)
        {
            waveVisual = Instantiate(waveVisualPrefab, origin, Quaternion.LookRotation(dir));
        }

        while (traveled < maxDistance)
        {
            float step = speed * Time.deltaTime;
            traveled += step;

            Vector3 wavePos = origin + dir * traveled;
            Vector3 prevWavePos = origin + dir * (traveled - step);

            if (waveVisual != null)
                waveVisual.transform.position = wavePos;

            float t = Mathf.Clamp01(traveled / maxDistance);
            float width = Mathf.Lerp(widthStart, widthEnd, Mathf.SmoothStep(0f, 1f, t));

            float sweepDepth = step * 0.5f + 0.25f;
            Vector3 boxCenter = prevWavePos + dir * (step * 0.5f);
            Vector3 halfExtents = new Vector3(width * 0.5f, height * 0.5f, sweepDepth);
            Quaternion boxRotation = Quaternion.LookRotation(dir);

            Collider[] hits = Physics.OverlapBox(boxCenter, halfExtents, boxRotation, enemyMask);

            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Enemy"))
                {
                    Health health = hit.GetComponentInParent<Health>();
                    if (health == null || alreadyHit.Contains(health)) continue;

                    alreadyHit.Add(health);

                    Debug.Log(gameObject.name + " нанес " + damage + " урона " + health.gameObject.name + " вторым навыком.");

                    health.current_count -= damage;
                }
            }

            yield return null;
        }

        if (waveVisual != null) Destroy(waveVisual);
        waveActive = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 halfExtents = new Vector3(widthStart * 0.5f, height * 0.5f, 0.5f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);

        Gizmos.color = new Color(0f, 1f, 1f, 0.4f);
        halfExtents.x = widthEnd * 0.5f;
        Gizmos.DrawWireCube(new Vector3(0f, 0f, speed * flightTime), halfExtents * 2f);
    }
}
