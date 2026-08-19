using System.Collections.Generic;
using UnityEngine;
using FPSRougeLike.Core;
using FPSRougeLike.Character;
using FPSRougeLike.Weapon;
using FPSRougeLike.Framework.UI;
using Image = UnityEngine.UI.Image;
using Text = UnityEngine.UI.Text;
using Button = UnityEngine.UI.Button;

namespace FPSRougeLike.Roguelike
{
    /// <summary>
    /// 三选一技能选择面板 —— 纯代码创建 Canvas。
    /// 收到 SkillChoiceEvent 时弹出，选择后隐藏。
    /// </summary>
    public class SkillSelectorUI : MonoBehaviour
    {
        /// <summary>技能选择层：Fullscreen、吞输入、暂停、非 Persistent。</summary>
        private static readonly UILayerDef Def = new("skillselect", UIType.Fullscreen, blockInput: true, pauseGame: true, persistent: false);

        private UILayerStack _stack;
        private GameObject _panel;
        private Text _titleText;
        private Text[] _optionTexts = new Text[3];
        private Text[] _optionDescTexts = new Text[3];
        private List<SkillDefinition> _currentChoices;
        private RunManager _runManager;
        private IEventBus _eventBus;
        private Transform _player;

        public void Init(RunManager runManager, Transform player)
        {
            _runManager = runManager;
            _player = player;
            ServiceLocator.TryGet<IEventBus>(out _eventBus);
            ServiceLocator.TryGet<UILayerStack>(out _stack);
            _eventBus?.Subscribe<SkillChoiceEvent>(OnSkillChoice);
            BuildPanel();
            // 初始隐藏由 WorldBuilder 创建面板时 SetActive(false) 完成
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<SkillChoiceEvent>(OnSkillChoice);
        }

        private void BuildPanel()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _panel = new GameObject("SkillPanel");
            _panel.transform.SetParent(transform, false);
            var panelRT = _panel.AddComponent<RectTransform>();
            panelRT.anchorMin = Vector2.zero; panelRT.anchorMax = Vector2.one;
            panelRT.sizeDelta = Vector2.zero;
            panelRT.anchoredPosition = Vector2.zero;

            // 半透明背景
            var bg = _panel.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.9f);

            // 标题（距顶部 80px）
            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(_panel.transform, false);
            _titleText = titleGo.AddComponent<Text>();
            _titleText.text = "=== 选择一项强化 ===";
            _titleText.font = font;
            _titleText.fontSize = 40;
            _titleText.color = new Color(1f, 0.85f, 0.2f);
            _titleText.alignment = TextAnchor.UpperCenter;
            var tRT = titleGo.GetComponent<RectTransform>();
            tRT.anchorMin = tRT.anchorMax = new Vector2(0.5f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.sizeDelta = new Vector2(800f, 60f);
            tRT.anchoredPosition = new Vector2(0f, -80f);

            // 三个选项卡片
            string[] keys = { "1", "2", "3" };
            float[] cardYOffsets = { 190f, 340f, 490f }; // 距顶部距离

            for (int i = 0; i < 3; i++)
            {
                int index = i; // 闭包捕获

                var card = new GameObject($"Card_{i}");
                card.transform.SetParent(_panel.transform, false);
                var cardImg = card.AddComponent<Image>();
                cardImg.color = new Color(0.13f, 0.13f, 0.18f, 1f);
                var cRT = card.GetComponent<RectTransform>();
                cRT.anchorMin = new Vector2(0.5f, 1f);
                cRT.anchorMax = new Vector2(0.5f, 1f);
                cRT.pivot = new Vector2(0.5f, 1f);
                cRT.sizeDelta = new Vector2(520f, 120f);
                cRT.anchoredPosition = new Vector2(0f, -cardYOffsets[i]);

                // 点击事件
                var btn = card.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.onClick.AddListener(() => SelectChoice(index));

                // 快捷键提示 [1/2/3]
                var keyGo = new GameObject("Key");
                keyGo.transform.SetParent(card.transform, false);
                var keyTxt = keyGo.AddComponent<Text>();
                keyTxt.text = $"[{keys[i]}]";
                keyTxt.font = font;
                keyTxt.fontSize = 24;
                keyTxt.color = Color.white;
                keyTxt.alignment = TextAnchor.MiddleLeft;
                var kRT = keyGo.GetComponent<RectTransform>();
                kRT.anchorMin = kRT.anchorMax = new Vector2(0f, 1f);
                kRT.pivot = new Vector2(0f, 1f);
                kRT.sizeDelta = new Vector2(60f, 30f);
                kRT.anchoredPosition = new Vector2(15f, -10f);

                // 技能名
                var nameGo = new GameObject("Name");
                nameGo.transform.SetParent(card.transform, false);
                _optionTexts[i] = nameGo.AddComponent<Text>();
                _optionTexts[i].font = font;
                _optionTexts[i].fontSize = 24;
                _optionTexts[i].color = Color.white;
                _optionTexts[i].alignment = TextAnchor.MiddleLeft;
                var nRT = nameGo.GetComponent<RectTransform>();
                nRT.anchorMin = nRT.anchorMax = new Vector2(0f, 1f);
                nRT.pivot = new Vector2(0f, 1f);
                nRT.sizeDelta = new Vector2(420f, 32f);
                nRT.anchoredPosition = new Vector2(80f, -8f);

                // 描述文本
                var descGo = new GameObject("Desc");
                descGo.transform.SetParent(card.transform, false);
                _optionDescTexts[i] = descGo.AddComponent<Text>();
                _optionDescTexts[i].font = font;
                _optionDescTexts[i].fontSize = 17;
                _optionDescTexts[i].color = new Color(0.7f, 0.7f, 0.7f);
                _optionDescTexts[i].alignment = TextAnchor.UpperLeft;
                var dRT = descGo.GetComponent<RectTransform>();
                dRT.anchorMin = dRT.anchorMax = new Vector2(0f, 1f);
                dRT.pivot = new Vector2(0f, 1f);
                dRT.sizeDelta = new Vector2(480f, 55f);
                dRT.anchoredPosition = new Vector2(15f, -50f);
            }
        }

        private void OnSkillChoice(SkillChoiceEvent evt)
        {
            if (this == null) return; // 对象可能已被销毁（延迟销毁窗口），忽略迟到的订阅回调
            _currentChoices = evt.Choices;
            ShowPanel();
        }

        private void ShowPanel()
        {
            if (gameObject.activeInHierarchy) return; // 已显示，忽略重复调用
            _stack?.Open(Def, gameObject);

            for (int i = 0; i < 3 && i < _currentChoices.Count; i++)
            {
                var skill = _currentChoices[i];
                string rarityTag = skill.Rarity switch
                {
                    Rarity.Rare => "[稀有] ",
                    Rarity.Epic => "[史诗] ",
                    Rarity.Legendary => "[传说] ",
                    _ => "",
                };

                Color nameColor = skill.Rarity switch
                {
                    Rarity.Rare => new Color(0.3f, 0.6f, 1f),
                    Rarity.Epic => new Color(0.7f, 0.3f, 1f),
                    Rarity.Legendary => new Color(1f, 0.65f, 0.1f),
                    _ => Color.white,
                };

                _optionTexts[i].text = $"{rarityTag}{skill.Name}";
                _optionTexts[i].color = nameColor;
                _optionDescTexts[i].text = $"{skill.Description}\n{skill.GetEffectText()}";
            }

            for (int i = _currentChoices.Count; i < 3; i++)
            {
                _optionTexts[i].text = "";
                _optionDescTexts[i].text = "";
            }

            _titleText.text = $"=== 选择一项强化 (第{_runManager.ChoicesMade + 1}次) ===";
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            // 使用 Input System（非 Legacy Input）
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SelectChoice(0);
            if (kb.digit2Key.wasPressedThisFrame) SelectChoice(1);
            if (kb.digit3Key.wasPressedThisFrame) SelectChoice(2);
        }

        private void SelectChoice(int index)
        {
            if (_currentChoices == null || index >= _currentChoices.Count) return;
            var skill = _currentChoices[index];
            Debug.Log($"[SkillSelector] Chose: {skill.Name}");

            // 应用属性修正
            ApplySkillEffects(skill);

            // 升级时恢复 50% HP
            if (_player != null)
            {
                var ch = _player.GetComponent<Character.CharacterBase>();
                if (ch != null) ch.Heal(ch.MaxHp.Value * 0.5f);
            }

            _runManager.CompleteChoice(index);
            var ip = FindObjectOfType<UI.InventoryPanel>(true);
            if (ip != null) ip.NotifySkillLearned(skill);

            // 关闭面板：栈弹出后 pauseCount 归零自动恢复时间缩放，光标由 UICoordinator 恢复锁定
            _stack?.Close(Def.Id);
        }

        /// <summary>把技能的效果应用到玩家属性上。</summary>
        private void ApplySkillEffects(SkillDefinition skill)
        {
            if (_player == null) return;

            var charBase = _player.GetComponent<CharacterBase>();
            var weaponInv = _player.GetComponent<WeaponInventory>();

            foreach (var effect in skill.Effects)
            {
                ModifiableStat target = null;
                float scale = 1f; // 用于百分比转实际值

                switch (effect.Stat)
                {
                    case StatType.MaxHp:
                        target = charBase?.MaxHp;
                        if (effect.Type == ModType.Flat) { charBase?.Heal(effect.Value); }
                        break;
                    case StatType.MoveSpeed:
                        var fps = _player.GetComponent<FPSController>();
                        target = fps?.WalkSpeed;
                        fps?.SprintSpeed.AddModifier(effect.Type, effect.Value);
                        break;
                    case StatType.Damage:
                        target = charBase?.DamageBonus;
                        break;
                    case StatType.FireRate:
                        target = charBase?.FireRateBonus;
                        break;
                    case StatType.CritChance:
                        target = charBase?.CritChance;
                        break;
                    case StatType.CritMultiplier:
                        target = charBase?.CritMultiplier;
                        break;
                    case StatType.ReloadSpeed:
                        if (weaponInv?.HasWeapon == true)
                        {
                            var w = weaponInv.CurrentWeapon;
                            if (w != null && w.Definition != null)
                                w.Definition.ReloadTime *= (1f - effect.Value);
                        }
                        break;
                    case StatType.MagazineSize:
                        if (weaponInv?.HasWeapon == true)
                        {
                            var w = weaponInv.CurrentWeapon;
                            if (w != null && w.Definition != null)
                            {
                                int bonus = Mathf.RoundToInt(w.Definition.MagazineSize * effect.Value);
                                w.Definition.MagazineSize += bonus;
                            }
                        }
                        break;
                }

                if (target != null)
                    target.AddModifier(effect.Type, effect.Value);
            }
        }
    }
}
