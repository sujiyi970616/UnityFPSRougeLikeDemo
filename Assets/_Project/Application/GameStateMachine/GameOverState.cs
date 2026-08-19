namespace FPSRougeLike.Application
{
    /// <summary>
    /// 游戏结束状态 —— 仅代表游戏流程阶段。
    /// 结算面板、时间缩放与光标状态由 UICoordinator 统一构建与管理。
    /// </summary>
    public class GameOverState : IGameState
    {
        public void Enter(GameStateContext ctx) { }

        public void Exit() { }

        public void Update() { }
    }
}
