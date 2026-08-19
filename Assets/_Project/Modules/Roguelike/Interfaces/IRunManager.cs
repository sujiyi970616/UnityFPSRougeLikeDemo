namespace FPSRougeLike.Modules.Roguelike
{
    /// <summary>
    /// 单局流程管理器公开接口 —— 其他模块通过此接口查询/控制 roguelike 运行状态。
    /// </summary>
    public interface IRunManager
    {
        bool IsChoosing { get; }
        int TotalKills { get; }
        int ChoicesMade { get; }
        void TriggerSkillChoice();
        void CompleteChoice(int choiceIndex);
        int GetKillsUntilNextChoice();
    }
}
