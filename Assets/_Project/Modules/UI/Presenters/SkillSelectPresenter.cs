using FPSRougeLike.Core;
using FPSRougeLike.Roguelike;
using FPSRougeLike.Modules.UI.Interfaces;

namespace FPSRougeLike.Modules.UI.Presenters
{
    /// <summary>
    /// 技能选择 Presenter —— 处理技能选择的业务逻辑。
    /// </summary>
    public class SkillSelectPresenter
    {
        private readonly ISkillSelectView _view;
        private IEventBus _eventBus;

        public SkillSelectPresenter(ISkillSelectView view)
        {
            _view = view;
            ServiceLocator.TryGet<IEventBus>(out _eventBus);

            _view.OnChoiceSelected += HandleChoiceSelected;

            if (_eventBus != null)
                _eventBus.Subscribe<SkillChoiceEvent>(OnSkillChoice);
        }

        public void Dispose()
        {
            _view.OnChoiceSelected -= HandleChoiceSelected;
            if (_eventBus != null)
                _eventBus.Unsubscribe<SkillChoiceEvent>(OnSkillChoice);
        }

        private void OnSkillChoice(SkillChoiceEvent evt)
        {
            var rm = UnityEngine.Object.FindObjectOfType<RunManager>();
            int round = rm != null ? rm.ChoicesMade + 1 : 1;
            _view.Show(evt.Choices, round);
        }

        private void HandleChoiceSelected(int index)
        {
            // 通知 RunManager 完成选择
            var rm = UnityEngine.Object.FindObjectOfType<RunManager>();
            if (rm != null) rm.CompleteChoice(index);

            _view.Hide();
        }
    }
}
