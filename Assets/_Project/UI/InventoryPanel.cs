using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FPSRougeLike.Core;
using FPSRougeLike.Weapon;
using FPSRougeLike.Roguelike;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.UI
{
    /// <summary>
    /// 装备/技能/属性面板 —— 暂停菜单 → 详细信息 打开。
    /// </summary>
    public class InventoryPanel : MonoBehaviour
    {
        /// <summary>装备/技能/属性面板层：Fullscreen、吞输入、暂停、非 Persistent。</summary>
        private static readonly UILayerDef Def = new("inventory", UIType.Fullscreen, blockInput: true, pauseGame: true, persistent: false);

        private UILayerStack _stack;
        private GameObject _panel;
        private Font _font;
        private WeaponInventory _inventory;
        private Transform _player;
        private List<SkillDefinition> _acquiredSkills = new();

        // 页签
        private int _tabIndex; // 0=武器 1=技能 2=属性
        private Text[] _tabLabels = new Text[3];
        private GameObject[] _pages = new GameObject[3];

        // 武器选中
        private int _selectedWeaponIdx = -1;

        // 缓存引用
        private Text _weaponDetailTitle, _weaponDetailStats;
        private Text _charStatsText;

        public void Init(WeaponInventory inv, Transform player)
        {
            _inventory = inv;
            _player = player;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            ServiceLocator.TryGet<UILayerStack>(out _stack);

            if (ServiceLocator.TryGet<IEventBus>(out var eb))
                eb.Subscribe<SkillChoiceEvent>(OnSkillAcquired);

            BuildPanel();
            // 初始隐藏由 WorldBuilder 创建面板时 SetActive(false) 完成，之后显隐由 UI 层级栈控制
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet<IEventBus>(out var eb))
                eb.Unsubscribe<SkillChoiceEvent>(OnSkillAcquired);
        }

        public bool IsShowing => gameObject != null && gameObject.activeInHierarchy;

        public void Show()
        {
            _selectedWeaponIdx = _inventory.CurrentIndex;
            _stack?.Open(Def, gameObject);
            SwitchTab(0);
        }

        public void Hide()
        {
            _stack?.Close(Def.Id);
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Hide();
            }
        }

        #region Build

        private void BuildPanel()
        {
            _panel = new GameObject("InventoryPanel");
            _panel.transform.SetParent(transform, false);
            var rt = _panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            _panel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0.95f);

            BuildTabBar();
            for (int i = 0; i < 3; i++)
            {
                _pages[i] = new GameObject($"Page_{i}");
                _pages[i].transform.SetParent(_panel.transform, false);
                var prt = _pages[i].AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.02f, 0.05f); prt.anchorMax = new Vector2(0.98f, 0.88f);
                prt.sizeDelta = Vector2.zero;
            }

            BuildWeaponPage(_pages[0]);
            BuildSkillPage(_pages[1]);
            BuildCharPage(_pages[2]);

            // 关闭按钮
            CreateButton(_panel, "关闭", new Vector2(0.95f, 0.96f), new Vector2(100f, 40f), Hide);
        }

        private void BuildTabBar()
        {
            string[] titles = { "武器", "技能", "属性" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = CreateButton(_panel, $"Tab_{i}", new Vector2(0.3f + i * 0.2f, 0.94f),
                    new Vector2(120f, 36f), () => SwitchTab(idx));
                var txt = btn.GetComponentInChildren<Text>();
                txt.text = titles[i];
                _tabLabels[i] = txt;
            }
        }

        #endregion

        #region Tab Switching

        private void SwitchTab(int index)
        {
            _tabIndex = index;
            for (int i = 0; i < 3; i++)
            {
                _pages[i].SetActive(i == index);
                _tabLabels[i].color = i == index ? new Color(1f, 0.85f, 0.2f) : Color.white;
            }

            if (index == 0) RefreshWeaponPage();
            else if (index == 1) RefreshSkillPage();
            else if (index == 2) RefreshCharPage();
        }

        #endregion

        #region Weapons Page

        private void BuildWeaponPage(GameObject page)
        {
            // 左侧网格容器
            var grid = CreateArea(page, "WeaponGrid", new Vector2(0f, 0f), new Vector2(0.55f, 1f));
            // 右侧详情
            var detail = CreateArea(page, "WeaponDetail", new Vector2(0.58f, 0f), new Vector2(0.42f, 1f));

            // 详情文字（缓存引用）
            _weaponDetailTitle = MakeText(detail, "DetailTitle", "", 22, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.95f));
            _weaponDetailStats = MakeText(detail, "DetailStats", "", 16, new Color(0.7f, 0.7f, 0.7f), TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.84f));

            // 按钮
            var detailName = "Detail"; // used later
            CreateButton(detail, "Btn_Equip", new Vector2(0.25f, 0.15f), new Vector2(130f, 40f),
                () => { if (_selectedWeaponIdx >= 0) EquipWeaponIdx(_selectedWeaponIdx); });
            SetButtonText(detail, "Btn_Equip", "装备");

            CreateButton(detail, "Btn_Up", new Vector2(0.25f, 0.08f), new Vector2(60f, 30f),
                () => MoveWeapon(-1));
            SetButtonText(detail, "Btn_Up", "↑");

            CreateButton(detail, "Btn_Down", new Vector2(0.75f, 0.08f), new Vector2(60f, 30f),
                () => MoveWeapon(1));
            SetButtonText(detail, "Btn_Down", "↓");
        }

        private void RefreshWeaponPage()
        {
            var page = _pages[0];
            var grid = page.transform.Find("WeaponGrid");
            if (grid == null) return;
            foreach (Transform child in grid)
                if (child.name.StartsWith("Card_")) Destroy(child.gameObject);

            var weps = _inventory.GetAllWeapons();
            float cols = 3f;
            float cardW = 0.3f, cardH = 0.42f;
            for (int i = 0; i < weps.Count; i++)
            {
                var w = weps[i];
                int idx = i;
                float x = (i % (int)cols) * cardW + 0.05f;
                float y = 0.88f - (i / (int)cols) * cardH;

                var card = CreateWeaponCard(grid.gameObject, idx, w, x, y, cardW, cardH,
                    () => {
                        _selectedWeaponIdx = idx;
                        RefreshWeaponDetail();
                    });
            }

            _selectedWeaponIdx = _inventory.CurrentIndex;
            RefreshWeaponDetail();
        }

        private GameObject CreateWeaponCard(GameObject parent, int idx, WeaponBase w,
            float x, float y, float wPct, float hPct, System.Action onClick)
        {
            var card = new GameObject($"Card_{idx}");
            card.transform.SetParent(parent.transform, false);
            var img = card.AddComponent<Image>();
            img.color = idx == _inventory.CurrentIndex ? new Color(0.15f, 0.35f, 0.25f)
                       : new Color(0.1f, 0.1f, 0.15f, 1f);
            var rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(x, y - hPct); rt.anchorMax = new Vector2(x + wPct, y);
            rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;

            var btn = card.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var info = $"{w.Definition.DisplayName}\n伤害:{w.Definition.BaseDamage:F0} 射速:{w.Definition.FireRate:F2}\n弹匣:{w.Definition.MagazineSize} 类型:{w.Definition.Type}";
            var label = CreateLabel(card, info, 12, Color.white);
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.05f, 0.05f); lrt.anchorMax = new Vector2(0.95f, 0.95f);

            return card;
        }

        private void RefreshWeaponDetail()
        {
            var weps = _inventory.GetAllWeapons();
            if (_selectedWeaponIdx < 0 || _selectedWeaponIdx >= weps.Count) return;
            var w = weps[_selectedWeaponIdx];

            if (_weaponDetailTitle != null) _weaponDetailTitle.text = w.Definition.DisplayName;
            if (_weaponDetailStats != null)
                _weaponDetailStats.text = $"伤害: {w.Definition.BaseDamage:F0}\n" +
                    $"射速: {w.Definition.FireRate:F2}s\n弹匣: {w.Definition.MagazineSize}\n" +
                    $"备弹: {w.Definition.MaxAmmo}\n暴击率: {w.Definition.CritChance:P0}\n" +
                    $"暴击倍率: {w.Definition.CritMultiplier:F1}x\n类型: {w.Definition.Type}";
        }

        private void EquipWeaponIdx(int idx)
        {
            if (idx < 0 || idx >= _inventory.GetAllWeapons().Count) return;
            if (idx != _inventory.CurrentIndex)
            {
                StartCoroutine(FlyAndSwitchWeapon(idx));
            }
        }

        private System.Collections.IEnumerator FlyAndSwitchWeapon(int idx)
        {
            var card = _pages[0].transform.Find($"Card_{idx}");
            if (card != null)
            {
                // 简单闪一下作为"飞行"效果
                var cardImg = card.GetComponent<Image>();
                var origColor = cardImg.color;
                cardImg.color = Color.yellow;
                yield return new WaitForSecondsRealtime(0.1f);
                cardImg.color = new Color(0f, 0.8f, 0f, 0.5f);
                yield return new WaitForSecondsRealtime(0.15f);
                cardImg.color = origColor;
            }
            _inventory.SwitchTo(idx);
            _selectedWeaponIdx = idx;
            RefreshWeaponPage();
        }

        private void MoveWeapon(int dir)
        {
            var weps = _inventory.GetAllWeapons();
            int i = _selectedWeaponIdx;
            int j = i + dir;
            if (j < 0 || j >= weps.Count) return;
            // 交换列表元素
            (weps[i], weps[j]) = (weps[j], weps[i]);
            _selectedWeaponIdx = j;
            RefreshWeaponPage();
        }

        #endregion

        #region Skills Page

        private void BuildSkillPage(GameObject page)
        {
            CreateArea(page, "SkillGrid", new Vector2(0f, 0f), new Vector2(0.55f, 1f));
            var detail = CreateArea(page, "SkillDetail", new Vector2(0.58f, 0f), new Vector2(0.42f, 1f));

            var info = CreateLabel(detail, "技能详情", 16, Color.gray);
            info.alignment = TextAnchor.UpperLeft;
            var irt = info.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.05f, 0.1f); irt.anchorMax = new Vector2(0.95f, 0.95f);
            irt.sizeDelta = Vector2.zero;
        }

        private void RefreshSkillPage()
        {
            var grid = _pages[1].transform.Find("SkillGrid");
            if (grid == null) return;
            foreach (Transform child in grid)
                if (child.name.StartsWith("Skill_")) Destroy(child.gameObject);

            // 按名称合并相同技能
            var merged = new Dictionary<string, (SkillDefinition skill, int count)>();
            foreach (var s in _acquiredSkills)
            {
                if (merged.ContainsKey(s.Id))
                    merged[s.Id] = (s, merged[s.Id].count + 1);
                else
                    merged[s.Id] = (s, 1);
            }

            int i = 0;
            foreach (var kv in merged)
            {
                var s = kv.Value.skill;
                float y = 0.88f - (i / 3) * 0.2f;
                float x = (i % 3) * 0.32f + 0.03f;

                var card = new GameObject($"Skill_{i}");
                card.transform.SetParent(grid, false);
                var img = card.AddComponent<Image>();
                img.color = s.Rarity switch
                {
                    Rarity.Legendary => new Color(0.3f, 0.2f, 0.05f),
                    Rarity.Epic => new Color(0.15f, 0.05f, 0.3f),
                    Rarity.Rare => new Color(0.05f, 0.1f, 0.35f),
                    _ => new Color(0.1f, 0.1f, 0.1f),
                };
                var rt = card.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(x, y - 0.18f); rt.anchorMax = new Vector2(x + 0.3f, y);
                rt.sizeDelta = Vector2.zero;

                string text = $"{s.Name}";
                if (kv.Value.count > 1) text += $"  x{kv.Value.count}";
                var label = CreateLabel(card, text, 14, Color.white);
                var lrt = label.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.05f, 0.05f); lrt.anchorMax = new Vector2(0.95f, 0.75f);

                var desc = CreateLabel(card, s.GetEffectText(), 10, new Color(0.6f, 0.6f, 0.6f));
                var drt = desc.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.05f, 0f); drt.anchorMax = new Vector2(0.95f, 0.35f);

                i++;
            }
        }

        #endregion

        #region Character Page

        private void BuildCharPage(GameObject page)
        {
            var left = CreateArea(page, "CharModel", new Vector2(0f, 0f), new Vector2(0.4f, 1f));
            var right = CreateArea(page, "CharStats", new Vector2(0.45f, 0f), new Vector2(0.55f, 1f));

            var label = CreateLabel(left, "角色模型（预留）", 24, new Color(0.3f, 0.3f, 0.3f));
            label.alignment = TextAnchor.MiddleCenter;
            label.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            label.GetComponent<RectTransform>().anchorMax = Vector2.one;

            _charStatsText = MakeText(right, "CharStatsLabel", "", 18, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.95f));
        }

        private void RefreshCharPage()
        {
            if (_player == null || _charStatsText == null) return;
            var cb = _player.GetComponent<Character.CharacterBase>();
            var fps = _player.GetComponent<Character.FPSController>();
            var inv = _inventory;
            if (cb == null || fps == null) return;

            _charStatsText.text =
                $"生命: {cb.CurrentHp:F0} / {cb.MaxHp.Value:F0}\n" +
                $"护盾: {cb.CurrentShield:F0} / {cb.MaxShield.Value:F0}\n" +
                $"移速: {fps.WalkSpeed.Value * fps.RawWalkSpeed:F1}\n" +
                $"冲刺: {fps.SprintSpeed.Value * fps.RawWalkSpeed * 1.75f:F1}\n" +
                $"伤害加成: {cb.DamageBonus.Value:F2}x\n" +
                $"暴击率: {cb.CritChance.Value:P0}\n" +
                $"暴击倍率: {cb.CritMultiplier.Value:F1}x\n" +
                $"射速加成: {cb.FireRateBonus.Value:F2}x\n" +
                $"武器: {inv.Count}/{inv.MaxSlots}\n" +
                $"技能: {_acquiredSkills.Count}";
        }

        #endregion

        #region Events

        private void OnSkillAcquired(SkillChoiceEvent evt)
        {
            // 当玩家选了技能后，SkillSelectorUI 调用 SelectChoice 时触发
            // 我们在这里无法直接知道选了哪个，所以通过轮询 RunManager 的 ChoicesMade 来判断
        }

        // 由外部调用：技能被选择后记录
        public void NotifySkillLearned(SkillDefinition skill)
        {
            _acquiredSkills.Add(skill);
        }

        #endregion

        private Text MakeText(GameObject parent, string name, string txt, int size, Color color,
            TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var t = go.AddComponent<Text>();
            t.text = txt; t.font = _font; t.fontSize = size; t.color = color; t.alignment = align;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.sizeDelta = Vector2.zero;
            return t;
        }

        #region Helpers

        private GameObject CreateArea(GameObject parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            return go;
        }

        private Button CreateButton(GameObject parent, string name, Vector2 anchor, Vector2 size, System.Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.35f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;

            var label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            var lt = label.AddComponent<Text>();
            lt.font = _font; lt.fontSize = 16; lt.color = Color.white;
            lt.alignment = TextAnchor.MiddleCenter;
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.sizeDelta = Vector2.zero;

            return btn;
        }

        private Text CreateLabel(GameObject parent, string text, int fontSize, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent.transform, false);
            var txt = go.AddComponent<Text>();
            txt.text = text; txt.font = _font; txt.fontSize = fontSize; txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            return txt;
        }

        private void SetButtonText(GameObject parent, string btnName, string text)
        {
            var btn = parent.transform.Find(btnName);
            if (btn == null) return;
            var label = btn.Find("Label")?.GetComponent<Text>();
            if (label != null) label.text = text;
        }

        #endregion
    }
}
