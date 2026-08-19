using System.Collections.Generic;
using UnityEngine;
using FPSRougeLike.Core;

namespace FPSRougeLike.Weapon
{
    /// <summary>
    /// 武器库存 —— 管理多武器持有、滚轮切换。
    /// </summary>
    public class WeaponInventory : MonoBehaviour
    {
        private List<WeaponBase> _weapons = new();
        private int _currentIndex = -1;
        private Transform _weaponSocket;
        private IInputService _input;
        private IEventBus _eventBus;

        public int Count => _weapons.Count;
        public int MaxSlots => 10;
        public WeaponBase CurrentWeapon =>
            _currentIndex >= 0 && _currentIndex < _weapons.Count ? _weapons[_currentIndex] : null;
        public bool HasWeapon => CurrentWeapon != null;
        public int CurrentIndex => _currentIndex;

        private void Awake()
        {
            ServiceLocator.TryGet<IInputService>(out _input);
            ServiceLocator.TryGet<IEventBus>(out _eventBus);
            EnsureSocket();
        }

        private void EnsureSocket()
        {
            if (_weaponSocket != null) return;
            var cam = Camera.main;
            if (cam == null) return;
            var socket = new GameObject("WeaponSocket");
            socket.transform.SetParent(cam.transform);
            socket.transform.localPosition = new Vector3(0.18f, -0.18f, 0.5f);
            socket.transform.localRotation = Quaternion.identity;
            _weaponSocket = socket.transform;
        }

        private void Update()
        {
            if (Core.InputManager.IsGameInputBlocked) return;
            if (_input == null || _weapons.Count == 0) return;

            // 数字键切换
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && _weapons.Count > 0)
            {
                int? pressed = null;
                if (kb.digit1Key.wasPressedThisFrame) pressed = 0;
                else if (kb.digit2Key.wasPressedThisFrame) pressed = 1;
                else if (kb.digit3Key.wasPressedThisFrame) pressed = 2;
                else if (kb.digit4Key.wasPressedThisFrame) pressed = 3;
                else if (kb.digit5Key.wasPressedThisFrame) pressed = 4;
                else if (kb.digit6Key.wasPressedThisFrame) pressed = 5;
                else if (kb.digit7Key.wasPressedThisFrame) pressed = 6;
                else if (kb.digit8Key.wasPressedThisFrame) pressed = 7;
                else if (kb.digit9Key.wasPressedThisFrame) pressed = 8;
                else if (kb.digit0Key.wasPressedThisFrame) pressed = 9;

                if (pressed.HasValue && pressed.Value < _weapons.Count)
                {
                    SwitchTo(pressed.Value);
                    return;
                }
            }

            // 滚轮切换（一个刻度 ≈ 0.008，阈值设低些）
            float scroll = _input.Current.ScrollWheel;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                int dir = scroll > 0 ? -1 : 1;
                int next = (_currentIndex + dir + _weapons.Count) % _weapons.Count;
                SwitchTo(next);
                return;
            }

            // 射击
            var cw = CurrentWeapon;
            if (cw == null || cw.Definition == null || !cw.gameObject.activeSelf) return;

            bool wantFire = cw.Definition.Mode == FireMode.FullAuto
                ? _input.Current.Fire : _input.Current.FirePressed;
            if (wantFire) cw.TryFire();

            // 换弹
            if (_input.Current.ReloadPressed && !cw.IsReloading
                && cw.CurrentAmmo < cw.Definition.MagazineSize)
            {
                StartCoroutine(cw.ReloadRoutine());
            }
        }

        public void SwitchTo(int index)
        {
            if (index < 0 || index >= _weapons.Count || index == _currentIndex) return;

            // 隐藏当前
            if (_currentIndex >= 0 && _currentIndex < _weapons.Count)
                _weapons[_currentIndex].gameObject.SetActive(false);

            _currentIndex = index;
            _weapons[_currentIndex].gameObject.SetActive(true);
            _weapons[_currentIndex].transform.SetParent(_weaponSocket);
            _weapons[_currentIndex].transform.localPosition = Vector3.zero;
            _weapons[_currentIndex].transform.localRotation = Quaternion.identity;
        }

        /// <summary>添加武器到库存。</summary>
        public void AddWeapon(WeaponBase weapon)
        {
            if (_weapons.Count < MaxSlots)
            {
                AddToSlot(weapon);
            }
            else
            {
                // 库存满 → 弹出替换 UI
                _eventBus?.Publish(new WeaponReplaceEvent { NewWeapon = weapon });
            }
        }

        /// <summary>替换指定位置的武器。</summary>
        public void ReplaceWeapon(int slotIndex, WeaponBase newWeapon)
        {
            if (slotIndex == _currentIndex)
            {
                Destroy(_weapons[slotIndex].gameObject);
                _weapons[slotIndex] = newWeapon;
                SwitchTo(slotIndex); // 刷新装备
            }
            else
            {
                Destroy(_weapons[slotIndex].gameObject);
                _weapons[slotIndex] = newWeapon;
                newWeapon.gameObject.SetActive(false);
            }
        }

        private void AddToSlot(WeaponBase weapon)
        {
            EnsureSocket();
            weapon.transform.SetParent(_weaponSocket);
            weapon.transform.localPosition = Vector3.zero;
            weapon.transform.localRotation = Quaternion.identity;

            _weapons.Add(weapon);
            if (_currentIndex < 0) _currentIndex = 0;
            SwitchTo(_weapons.Count - 1);
        }

        /// <summary>获取武器列表（供替换 UI 使用）。</summary>
        public List<WeaponBase> GetAllWeapons() => _weapons;
    }

    /// <summary>武器替换事件。</summary>
    public struct WeaponReplaceEvent { public WeaponBase NewWeapon; }
}
