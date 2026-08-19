using UnityEngine;
using UnityEngine.UI;
using FPSRougeLike.Core;
using FPSRougeLike.Framework.UI;

namespace FPSRougeLike.Weapon
{
    /// <summary>
    /// 武器替换面板 —— 库存满时弹出，选择替换哪把。
    /// </summary>
    public class WeaponReplaceUI : MonoBehaviour
    {
        /// <summary>武器替换层：Fullscreen、吞输入、暂停、非 Persistent。</summary>
        private static readonly UILayerDef Def = new("weaponreplace", UIType.Fullscreen, blockInput: true, pauseGame: true, persistent: false);

        private UILayerStack _stack;
        private GameObject _panel;
        private WeaponBase _newWeapon;
        private WeaponInventory _inventory;
        private IEventBus _eventBus;
        private Font _font;

        public void Init(WeaponInventory inventory)
        {
            _inventory = inventory;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ServiceLocator.TryGet<IEventBus>(out _eventBus);
            ServiceLocator.TryGet<UILayerStack>(out _stack);
            _eventBus?.Subscribe<WeaponReplaceEvent>(OnReplace);
            BuildPanel();
            // 初始隐藏由 WorldBuilder 创建面板时 SetActive(false) 完成
        }

        private void OnDestroy()
        {
            _eventBus?.Unsubscribe<WeaponReplaceEvent>(OnReplace);
        }

        private void OnReplace(WeaponReplaceEvent evt)
        {
            if (this == null) return; // 对象可能已被销毁，忽略迟到的订阅回调
            _newWeapon = evt.NewWeapon;
            ShowPanel();
        }

        private void BuildPanel()
        {
            _panel = new GameObject("ReplacePanel");
            _panel.transform.SetParent(transform, false);
            var rt = _panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            _panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            var title = new GameObject("Title");
            title.transform.SetParent(_panel.transform, false);
            var ttxt = title.AddComponent<Text>();
            ttxt.text = "库存已满，选择替换的武器";
            ttxt.font = _font; ttxt.fontSize = 30; ttxt.color = Color.white;
            ttxt.alignment = TextAnchor.UpperCenter;
            var trt = title.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f); trt.sizeDelta = new Vector2(600f, 50f);
            trt.anchoredPosition = new Vector2(0f, -40f);
        }

        private void ShowPanel()
        {
            _stack?.Open(Def, gameObject);

            // 清掉旧卡片
            foreach (Transform child in _panel.transform)
            {
                if (child.name.StartsWith("Slot_") || child.name.StartsWith("New_"))
                    Destroy(child.gameObject);
            }

            var weapons = _inventory.GetAllWeapons();
            float startX = 0.12f;
            float spacing = 0.1f;

            for (int i = 0; i < weapons.Count; i++)
            {
                int idx = i;
                var w = weapons[i];
                float xAnchor = startX + i * spacing;

                var card = MakeCard($"Slot_{i}", xAnchor, 0.55f, w.Definition.DisplayName,
                    $"[{idx + 1}] {w.Definition.DisplayName}\n伤害:{w.Definition.BaseDamage:F0} 弹匣:{w.Definition.MagazineSize}",
                    new Color(0.12f, 0.12f, 0.18f), () =>
                    {
                        _inventory.ReplaceWeapon(idx, _newWeapon);
                        ClosePanel();
                    });
            }

            // 新武器卡片
            var newCard = MakeCard("New_Weapon", 0.5f, 0.25f, "新武器",
                $"新武器: {_newWeapon.Definition.DisplayName}\n伤害:{_newWeapon.Definition.BaseDamage:F0}",
                Color.green, () =>
                {
                    // 不替换，放弃新武器
                    Destroy(_newWeapon.gameObject);
                    ClosePanel();
                });

            newCard.transform.Find("Bg")?.GetComponent<Image>()?.gameObject.SetActive(true);
            var bg2 = newCard.AddComponent<Image>();
            bg2.color = new Color(0f, 0.4f, 0f, 0.5f);
        }

        private GameObject MakeCard(string name, float xAnchor, float yAnchor,
            string title, string desc, Color borderColor, System.Action onClick)
        {
            var card = new GameObject(name);
            card.transform.SetParent(_panel.transform, false);
            var crt = card.AddComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(xAnchor, yAnchor);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(150f, 180f);

            var img = card.AddComponent<Image>();
            img.color = new Color(0.1f, 0.1f, 0.15f, 1f);

            var btn = card.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var label = new GameObject("Label");
            label.transform.SetParent(card.transform, false);
            var ltxt = label.AddComponent<Text>();
            ltxt.text = desc;
            ltxt.font = _font; ltxt.fontSize = 14; ltxt.color = Color.white;
            ltxt.alignment = TextAnchor.MiddleCenter;
            var lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.sizeDelta = Vector2.zero;

            return card;
        }

        private void ClosePanel()
        {
            // 关闭面板：栈弹出后 pauseCount 归零自动恢复时间缩放，光标由 UICoordinator 恢复锁定
            _stack?.Close(Def.Id);
        }
    }
}
