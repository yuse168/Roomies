using UnityEngine;

public class ObjectPlaceEffect : MonoBehaviour
{
    [SerializeField] private GameObject effectPrefab;
    [SerializeField] private Transform effectPoint;

    [SerializeField] private float minGroundNormal = 0.7f;
    [SerializeField] private float minImpactSpeed = 0.5f;
    [SerializeField] private float cooldown = 0.3f;

    private float lastPlayTime = float.NegativeInfinity;

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastPlayTime < cooldown)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);

            // 上向きの面だけ判定
            if (contact.normal.y < minGroundNormal)
                continue;

            // 衝突速度を判定
            float impactSpeed = Mathf.Abs(
                Vector3.Dot(collision.relativeVelocity, contact.normal)
            );

            if (impactSpeed < minImpactSpeed)
                continue;

            // エフェクトの発生位置
            Vector3 spawnPosition = effectPoint != null
                ? effectPoint.position
                : transform.position;

            // Y座標を地面の高さに合わせる
            spawnPosition.y = contact.point.y;

            SpawnEffect(spawnPosition);

            lastPlayTime = Time.time;
            break;
        }
    }

    [ContextMenu("Test Play Effect")]
    public void PlayEffect()
    {
        Vector3 spawnPosition = effectPoint != null
            ? effectPoint.position
            : transform.position;

        SpawnEffect(spawnPosition);
    }

    private void SpawnEffect(Vector3 spawnPosition)
    {
        if (effectPrefab == null) return;

        ParticleSystem ps =
            effectPrefab.GetComponent<ParticleSystem>();

        if (ps == null) return;

        float destroyTime = ps.main.duration;

        GameObject effect = Instantiate(
            effectPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Destroy(effect, destroyTime);
    }
}