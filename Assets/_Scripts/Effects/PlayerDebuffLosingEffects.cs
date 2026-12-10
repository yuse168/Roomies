using UnityEngine;

[RequireComponent(typeof(PlayerEarning))]
public class PlayerDebuffLosingEffects : MonoBehaviour
{
    [Header("デバフエフェクト")]
    [SerializeField] private GameObject losingEffect;

    private PlayerEarning playerEarning;
    private bool layerConfigured = false;

    private void Awake()
    {
        playerEarning = GetComponent<PlayerEarning>();

        if (losingEffect != null)
        {
            losingEffect.SetActive(false);
        }
    }

    private void Update()
    {
        if (playerEarning == null || losingEffect == null)
            return;

        // ネットワーク生成前は非表示
        if (!playerEarning.IsSpawned)
        {
            losingEffect.SetActive(false);
            layerConfigured = false;
            return;
        }

        // 自分の一人称視点には映さない設定
        if (!layerConfigured)
        {
            if (playerEarning.IsOwner)
            {
                int layer = LayerMask.NameToLayer("LocalPlayerEffect");

                if (layer >= 0)
                {
                    SetLayerRecursively(losingEffect, layer);
                }
                else
                {
                    Debug.LogWarning("LocalPlayerEffect Layerがありません");
                }
            }

            layerConfigured = true;
        }

        // 個人の収支がマイナスのときだけ表示
        bool isLosing = playerEarning.GetEarning() < 0;

        if (losingEffect.activeSelf != isLosing)
        {
            losingEffect.SetActive(isLosing);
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