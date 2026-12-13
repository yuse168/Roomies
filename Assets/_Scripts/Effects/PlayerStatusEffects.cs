
using UnityEngine;

[RequireComponent(typeof(PlayerEarning))]
public class PlayerStatusEffects : MonoBehaviour
{
    [Header("状態エフェクト")]
    [SerializeField] private GameObject winningEffect;
    [SerializeField] private GameObject losingEffect;

    private PlayerEarning playerEarning;
    private bool layerConfigured = false;

    private void Awake()
    {
        playerEarning = GetComponent<PlayerEarning>();

        // 初期状態では両方非表示
        SetEffectActive(winningEffect, false);
        SetEffectActive(losingEffect, false);
    }

    private void Update()
    {
        if (playerEarning == null)
            return;

        // ネットワーク生成前は非表示
        if (!playerEarning.IsSpawned)
        {
            SetEffectActive(winningEffect, false);
            SetEffectActive(losingEffect, false);

            layerConfigured = false;
            return;
        }

        // 自分の一人称視点には映さない
        if (!layerConfigured)
        {
            if (playerEarning.IsOwner)
            {
                int layer = LayerMask.NameToLayer(
                    "LocalPlayerEffect"
                );

                if (layer >= 0)
                {
                    SetLayerRecursively(winningEffect, layer);
                    SetLayerRecursively(losingEffect, layer);
                }
                else
                {
                    Debug.LogWarning(
                        "LocalPlayerEffect Layerがありません"
                    );
                }
            }

            layerConfigured = true;
        }

        // 個人の収支を取得
        int earning = playerEarning.GetEarning();

        // 収支に応じて表示を切り替える
        if (earning > 0)
        {
            SetEffectActive(losingEffect, false);
            SetEffectActive(winningEffect, true);
        }
        else if (earning < 0)
        {
            SetEffectActive(winningEffect, false);
            SetEffectActive(losingEffect, true);
        }
        else
        {
            SetEffectActive(winningEffect, false);
            SetEffectActive(losingEffect, false);
        }
    }

    // エフェクトの表示・非表示を切り替える
    private void SetEffectActive(GameObject obj, bool active)
    {
        if (obj == null)
            return;

        if (obj.activeSelf != active)
        {
            obj.SetActive(active);
        }
    }

    // 子階層を含めてLayerを変更する
    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null)
            return;

        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}
