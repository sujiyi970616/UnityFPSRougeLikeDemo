using System.Collections.Generic;
using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Roguelike
{
    /// <summary>
    /// 单局流程管理器 —— 追踪杀敌数、触发技能选择、管理关卡推进。
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        [SerializeField] private int _killsPerChoice = 5; // 每杀 N 个敌人触发一次技能选择

        private SkillPool _skillPool;
        private int _totalKills;
        private int _killsSinceLastChoice;
        private int _choicesMade;
        private bool _isChoosing; // 正在选技能（暂停游戏）
        private IEventBus _eventBus;
        private IInputService _input;

        public bool IsChoosing => _isChoosing;
        public int TotalKills => _totalKills;
        public int ChoicesMade => _choicesMade;

        public void Init()
        {
            _skillPool = new SkillPool();
            _skillPool.Init();
            _totalKills = 0;
            _killsSinceLastChoice = 0;
            _choicesMade = 0;
            _isChoosing = false;

            ServiceLocator.TryGet<IEventBus>(out _eventBus);
            ServiceLocator.TryGet<IInputService>(out _input);

            // 监听击杀事件
            if (_eventBus != null)
                _eventBus.Subscribe<ScoreEvent>(OnScoreEvent);
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<ScoreEvent>(OnScoreEvent);
        }

        private void OnScoreEvent(ScoreEvent evt)
        {
            if (evt.Reason.Contains("击杀"))
            {
                _totalKills++;
                _killsSinceLastChoice++;
                Debug.Log($"[RunManager] Kill {_totalKills} (need {_killsPerChoice - _killsSinceLastChoice} more for choice)");

                if (_killsSinceLastChoice >= _killsPerChoice)
                {
                    _killsSinceLastChoice = 0;
                    TriggerSkillChoice();
                }
            }
        }

        private void Update()
        {
            if (_isChoosing)
            {
                // 锁定光标，暂停游戏逻辑（由 skill select UI 处理）
                _input?.SetCursorLocked(false);
            }
        }

        public void TriggerSkillChoice()
        {
            if (_isChoosing) return;
            _isChoosing = true;
            Debug.Log("[RunManager] Triggering skill choice!");

            // 根据选择次数提升最低稀有度
            Rarity minRarity = _choicesMade switch
            {
                < 3 => Rarity.Common,
                < 6 => Rarity.Rare,
                _ => Rarity.Epic,
            };

            var choices = _skillPool.RollChoices(3, minRarity);
            _eventBus?.Publish(new SkillChoiceEvent { Choices = choices });
        }

        /// <summary>玩家完成选择后调用。</summary>
        public void CompleteChoice(int choiceIndex)
        {
            _choicesMade++;
            _isChoosing = false;
            _input?.SetCursorLocked(true);
            Debug.Log($"[RunManager] Choice #{_choicesMade} completed.");
        }

        /// <summary>获取下次选择所需的击杀数。</summary>
        public int GetKillsUntilNextChoice()
        {
            return Mathf.Max(0, _killsPerChoice - _killsSinceLastChoice);
        }
    }

    /// <summary>技能选择事件。</summary>
    public struct SkillChoiceEvent
    {
        public List<SkillDefinition> Choices;
    }
}
