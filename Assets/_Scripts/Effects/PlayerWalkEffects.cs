
using UnityEngine;

[RequireComponent(typeof(PlayerEarning))]
[RequireComponent(typeof(CharacterController))]
public class PlayerWalkEffects : MonoBehaviour
{
    [Header("歩行エフェクト")]
    [SerializeField] private GameObject walkEffect;
    [SerializeField] private Transform effectPoint;

    [Header("移動判定")]
    [SerializeField] private float minMoveSpeed = 0.1f;

    [Header("接地判定")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundCheckDistance = 0.3f;

    private PlayerEarning playerEarning;
    private CharacterController controller;
    private ParticleSystem[] particles;

    private Vector3 previousPosition;
    private bool initialized;
    private bool isPlaying;

    private void Awake()
    {
        playerEarning = GetComponent<PlayerEarning>();
        controller = GetComponent<CharacterController>();

        // Player自身の子階層から取得
        effectPoint = transform.Find("WalkEffectPoint");

        if (effectPoint != null)
        {
            Transform effect =
                effectPoint.Find("pfb_eff_running");

            if (effect != null)
                walkEffect = effect.gameObject;
        }

        if (walkEffect == null || effectPoint == null ||
            !walkEffect.transform.IsChildOf(effectPoint))
        {
            Debug.LogWarning("歩行エフェクトの参照先が正しくありません");
            enabled = false;
            return;
        }

        particles =
            walkEffect.GetComponentsInChildren<ParticleSystem>();

        foreach (ParticleSystem ps in particles)
        {
            ps.Stop(
                false,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    private void LateUpdate()
    {
        // ネットワーク生成前は再生しない
        if (!playerEarning.IsSpawned)
        {
            SetPlaying(false);
            initialized = false;
            return;
        }

        if (!initialized)
        {
            previousPosition = transform.position;
            initialized = true;
            return;
        }

        // プレイヤーの移動量を取得
        Vector3 movement =
            transform.position - previousPosition;

        previousPosition = transform.position;

        // テレポートを除外
        if (movement.magnitude > 2f)
        {
            SetPlaying(false);
            return;
        }

        // 水平方向の移動速度
        movement.y = 0f;

        float speed = movement.magnitude /
            Mathf.Max(Time.deltaTime, 0.0001f);

        bool isMoving = speed > minMoveSpeed;

        // 移動中かつ接地中のみ再生
        SetPlaying(isMoving && IsGrounded());
    }

    private bool IsGrounded()
    {
        // CharacterControllerの足元を取得
        // 接地判定にのみ使用する
        Bounds bounds = controller.bounds;

        Vector3 footPosition = new Vector3(
            bounds.center.x,
            bounds.min.y,
            bounds.center.z
        );

        Vector3 origin =
            footPosition + Vector3.up * 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            groundCheckDistance + 0.1f,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            // プレイヤーとの衝突を除外
            if (hit.collider.GetComponentInParent<PlayerEarning>() != null)
                continue;

            // 壁などを除外
            if (hit.normal.y < 0.5f)
                continue;

            return true;
        }

        return false;
    }

    private void SetPlaying(bool play)
    {
        if (isPlaying == play || particles == null)
            return;

        isPlaying = play;

        foreach (ParticleSystem ps in particles)
        {
            if (play)
            {
                if (ps.gameObject.activeInHierarchy)
                    ps.Play(false);
            }
            else
            {
                ps.Stop(
                    false,
                    ParticleSystemStopBehavior.StopEmitting
                );
            }
        }
    }

    private void OnDisable()
    {
        SetPlaying(false);
        initialized = false;
    }
}
