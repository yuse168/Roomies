
using UnityEngine;

[RequireComponent(typeof(PlayerEarning))]
public class PlayerBuffEffect : MonoBehaviour
{
    [Header("バフエフェクト")]
    [SerializeField] private GameObject winningEffect;

    private PlayerEarning playerEarning;
    private bool layerConfigured = false;

    private void Awake()
    {
        playerEarning = GetComponent<PlayerEarning>();

        if (winningEffect != null)
        {
            winningEffect.SetActive(false);
        }
    }

    private void Update()
    {
        if (playerEarning == null || winningEffect == null)
            return;

        if (!playerEarning.IsSpawned)
        {
            winningEffect.SetActive(false);
            layerConfigured = false;
            return;
        }

        // 自分のエフェクトだけ専用Layerに変更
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

        // 個人の収支がプラスの時だけ表示
        bool isWinning = playerEarning.GetEarning() > 0;

        if (winningEffect.activeSelf != isWinning)
        {
            winningEffect.SetActive(isWinning);
        }
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}
