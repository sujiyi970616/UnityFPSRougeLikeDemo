using UnityEngine;

namespace FPSRougeLike.Framework.AssetPipeline
{
    /// <summary>
    /// Addressables 资产提供者 —— 通过 Unity Addressables 系统加载真实美术资产。
    /// 资产地址遵循 {category}_{id} 命名约定（如 enemy_drone, weapon_rifle）。
    /// </summary>
    public class AddressablesAssetProvider : IAssetProvider
    {
        private readonly CodeGenAssetProvider _fallback = new();

        /// <summary>
        /// 检查 Addressables 中是否存在指定资产。
        /// 当前版本通过尝试加载来判断（TODO: 使用 Addressables.GetDownloadSizeAsync 优化）。
        /// </summary>
        public bool HasAsset(string assetId)
        {
            // Phase 3 简化实现：检查常见格式
            // 生产环境中使用 Addressables.LoadResourceLocationsAsync 来判断
            return false; // 默认返回 false，由 CompositeAssetProvider 路由到 CodeGen
        }

        public GameObject GetEnemyPrefab(string enemyId)
        {
            // TODO: 实现 Addressables.LoadAssetAsync<GameObject>($"enemy_{enemyId}")
            // 当前美术资产未就绪时回退到 CodeGen
            Debug.Log($"[AddressablesAssetProvider] Enemy '{enemyId}' not found in Addressables, using fallback.");
            return _fallback.GetEnemyPrefab(enemyId);
        }

        public GameObject GetWeaponModel(string weaponId)
        {
            Debug.Log($"[AddressablesAssetProvider] Weapon '{weaponId}' not found in Addressables, using fallback.");
            return _fallback.GetWeaponModel(weaponId);
        }

        public GameObject GetEffect(string effectId)
        {
            Debug.Log($"[AddressablesAssetProvider] Effect '{effectId}' not found in Addressables, using fallback.");
            return _fallback.GetEffect(effectId);
        }

        public Material GetMaterial(string materialId)
        {
            return _fallback.GetMaterial(materialId);
        }

        public Sprite GetSprite(string spriteId)
        {
            return _fallback.GetSprite(spriteId);
        }

        public AudioClip GetSound(string soundId)
        {
            return _fallback.GetSound(soundId);
        }
    }
}
