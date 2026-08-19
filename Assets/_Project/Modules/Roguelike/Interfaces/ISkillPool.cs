using System.Collections.Generic;
using FPSRougeLike.Roguelike;

namespace FPSRougeLike.Modules.Roguelike
{
    /// <summary>
    /// 技能池公开接口 —— 其他模块通过此接口获取可选技能。
    /// </summary>
    public interface ISkillPool
    {
        void Init();
        List<SkillDefinition> RollChoices(int count = 3, Rarity minRarity = Rarity.Common);
    }
}
