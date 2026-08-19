namespace FPSRougeLike.Modules.UI.Interfaces
{
    /// <summary>
    /// HUD 显示接口 —— Presenter 通过此接口更新 HUD，不关心具体实现（代码生成/Prefab）。
    /// </summary>
    public interface IHUDView
    {
        void SetHP(string text);
        void SetAmmo(string text);
        void SetWeaponName(string text);
        void SetKillInfo(string text);
        void ShowDamageFlash(float duration);
        void ShowDamageDirection(UnityEngine.Vector3 worldDirection);
        void SetHitMarkerVisible(bool visible);
        void SetCrosshairVisible(bool visible);
    }
}
