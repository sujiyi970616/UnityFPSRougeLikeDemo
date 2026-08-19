using System.Collections.Generic;
using FPSRougeLike.Roguelike;

namespace FPSRougeLike.Modules.UI.Interfaces
{
    /// <summary>
    /// 技能选择面板接口 —— Presenter 通过此接口控制面板显示。
    /// </summary>
    public interface ISkillSelectView
    {
        void Show(List<SkillDefinition> choices, int choiceRound);
        void Hide();
        bool IsVisible { get; }
        event System.Action<int> OnChoiceSelected;
    }
}
