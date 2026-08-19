using System.Collections.Generic;
using FPSRougeLike.Character;
using FPSRougeLike.Core;

namespace FPSRougeLike.Modules.Roguelike.Skills
{
    /// <summary>
    /// 技能效果接口 —— 每个技能实现此接口。
    /// 所有效果通过 ModifiableStat.AddModifier() 实现，可追踪、可移除。
    /// </summary>
    public interface ISkillEffect
    {
        /// <summary>应用技能效果到目标角色。返回可追踪的 ModifierHandle 集合。</summary>
        List<ModifierHandle> Apply(CharacterBase target);

        /// <summary>移除技能效果，撤销所有 ModifierHandle。</summary>
        void Remove(CharacterBase target);

        /// <summary>技能效果的文字描述。</summary>
        string Description { get; }
    }
}
