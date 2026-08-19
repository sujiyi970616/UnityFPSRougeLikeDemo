using UnityEngine;

namespace FPSRougeLike.Framework.AssetPipeline
{
    /// <summary>
    /// 合成资产提供者 —— 优先使用 Addressables 真实资产，不可用时回退到 CodeGen。
    /// 这是生产环境使用的 IAssetProvider 实现。
    ///
    /// 流程：HasAsset(id) → Addressables.Get*(id) → 成功返回真实资产
    ///                                         → 失败/不存在 → CodeGen.Get*(id) 返回默认
    /// </summary>
    public class CompositeAssetProvider : IAssetProvider
    {
        private readonly AddressablesAssetProvider _addressables;
        private readonly CodeGenAssetProvider _codeGen;

        public CompositeAssetProvider()
        {
            _addressables = new AddressablesAssetProvider();
            _codeGen = new CodeGenAssetProvider();
        }

        public bool HasAsset(string assetId)
        {
            return _addressables.HasAsset(assetId);
        }

        public GameObject GetEnemyPrefab(string enemyId)
        {
            if (_addressables.HasAsset($"enemy_{enemyId}"))
            {
                var result = _addressables.GetEnemyPrefab(enemyId);
                if (result != null) return result;
            }
            Debug.Log($"[CompositeAssetProvider] Using code-generated model for enemy '{enemyId}'");
            return _codeGen.GetEnemyPrefab(enemyId);
        }

        public GameObject GetWeaponModel(string weaponId)
        {
            if (_addressables.HasAsset($"weapon_{weaponId}"))
            {
                var result = _addressables.GetWeaponModel(weaponId);
                if (result != null) return result;
            }
            return _codeGen.GetWeaponModel(weaponId);
        }

        public GameObject GetEffect(string effectId)
        {
            if (_addressables.HasAsset($"effect_{effectId}"))
            {
                var result = _addressables.GetEffect(effectId);
                if (result != null) return result;
            }
            return _codeGen.GetEffect(effectId);
        }

        public Material GetMaterial(string materialId)
        {
            if (_addressables.HasAsset($"mat_{materialId}"))
            {
                var result = _addressables.GetMaterial(materialId);
                if (result != null) return result;
            }
            return _codeGen.GetMaterial(materialId);
        }

        public Sprite GetSprite(string spriteId)
        {
            if (_addressables.HasAsset($"sprite_{spriteId}"))
                return _addressables.GetSprite(spriteId);
            return _codeGen.GetSprite(spriteId);
        }

        public AudioClip GetSound(string soundId)
        {
            if (_addressables.HasAsset($"sound_{soundId}"))
                return _addressables.GetSound(soundId);
            return _codeGen.GetSound(soundId);
        }
    }
}
