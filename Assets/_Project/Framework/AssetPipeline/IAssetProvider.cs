using UnityEngine;

namespace FPSRougeLike.Framework.AssetPipeline
{
    /// <summary>
    /// 资产提供者接口 —— 所有视觉/音频资源的统一获取入口。
    /// 游戏逻辑层通过此接口获取资源，不直接调用 CreatePrimitive 或 Resources.Load。
    ///
    /// 实现：
    ///   - CodeGenAssetProvider：代码生成默认视觉（始终可用）
    ///   - AddressablesAssetProvider：加载真实美术资产
    ///   - CompositeAssetProvider：优先真实资产，回退代码生成
    /// </summary>
    public interface IAssetProvider
    {
        /// <summary>加载敌人模型/预制体。</summary>
        GameObject GetEnemyPrefab(string enemyId);

        /// <summary>加载武器模型。</summary>
        GameObject GetWeaponModel(string weaponId);

        /// <summary>加载特效预制体（命中/枪口/爆炸等）。</summary>
        GameObject GetEffect(string effectId);

        /// <summary>加载材质。</summary>
        Material GetMaterial(string materialId);

        /// <summary>加载 UI 精灵。</summary>
        Sprite GetSprite(string spriteId);

        /// <summary>加载音效。</summary>
        AudioClip GetSound(string soundId);

        /// <summary>检查是否存在真实资产（用于判断使用真实资产还是代码生成回退）。</summary>
        bool HasAsset(string assetId);
    }
}
