using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {
    public class MBPawFriendsGallery : MonoBehaviour {
        [SerializeField] MBPawFriendSlot[] _initialSlots;
        [SerializeField, Min(0)] int _minimumVisibleSlots = 4;
        [SerializeField] TMP_Text _friendCount;
        [SerializeField] GridLayoutGroup _grid;
        [SerializeField] ScrollRect _scroll;
        [SerializeField] MBPawFriendShowcase _showcase;

        readonly List<MBPawFriendSlot> _slots = new List<MBPawFriendSlot>();
        int _progress;
        string _selectedId;
        SOPawFriend _pendingPick;
        float _commitAt;

        void OnEnable() {
            Refresh();
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }

        void Update() {
            if (_pendingPick != null && Time.unscaledTime >= _commitAt) CommitPick();
            if (_progress != SOPawFriends.Progress) Refresh();
            else if (_selectedId != AppData.CharacterId.Value) UpdateSelection();
        }

        void OnDisable() => CommitPick();

        void CommitPick() {
            if (_pendingPick == null) return;
            AppData.CharacterId.Value = _pendingPick.Id;
            _selectedId = _pendingPick.Id;
            _pendingPick = null;
        }

        void Refresh() {
            if (_slots.Count == 0) _slots.AddRange(_initialSlots);
            _progress = SOPawFriends.Progress;
            int count = 0, unlocked = 0;
            foreach (var entry in SOPawFriends.Instance.All) {
                if (entry?.Character == null) continue;
                SlotAt(count++).Bind(entry, _progress, Pick);
                if (_progress >= entry.UnlockAt) unlocked++;
            }
            int visible = Mathf.Max(count, _minimumVisibleSlots);
            for (int i = count; i < visible; i++) SlotAt(i).Bind(null, _progress, Pick);
            for (int i = visible; i < _slots.Count; i++) _slots[i].gameObject.SetActive(false);
            _friendCount.text = $"{unlocked} friend{(unlocked == 1 ? "" : "s")} unlocked";
            int rows = Mathf.CeilToInt((float)visible / _grid.constraintCount);
            float height = rows * _grid.cellSize.y + Mathf.Max(0, rows - 1) * _grid.spacing.y + _grid.padding.vertical;
            _scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            UpdateSelection();
        }

        MBPawFriendSlot SlotAt(int index) {
            if (index == _slots.Count) _slots.Add(Instantiate(_initialSlots[0], _grid.transform));
            var slot = _slots[index];
            slot.gameObject.SetActive(true);
            return slot;
        }

        void Pick(SOPawFriend friend) {
            if (_pendingPick == friend || (_pendingPick == null && _selectedId == friend.Id)) return;
            _pendingPick = friend;
            _commitAt = Time.unscaledTime + MBPawFriendShowcase.SelectionDelay;
            UpdateSelection();
        }

        void UpdateSelection() {
            _selectedId = AppData.CharacterId.Value;
            var selected = _pendingPick != null ? _pendingPick : SOPawFriends.Selected;
            foreach (var slot in _slots) slot.MarkSelected(selected);
            _showcase.Select(selected);
        }
    }
}
