using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {
    public class MBPawFriendSlot : MonoBehaviour {
        [SerializeField] Button _button;
        [SerializeField] Image _portrait;
        [SerializeField] GameObject _selected;
        [SerializeField] GameObject _locked;
        [SerializeField] Image _silhouette;
        [SerializeField] TMP_Text _level;
        [SerializeField] Image _unknown;

        public SOPawFriend Friend { get; private set; }
        Action<SOPawFriend> _onPick;

        void Awake() => _button.onClick.AddListener(Pick);

        void Pick() {
            if (_button.interactable && Friend != null) _onPick?.Invoke(Friend);
        }

        public void Bind(SOPawFriends.Friend entry, int progress, Action<SOPawFriend> onPick) {
            _onPick = onPick;
            Friend = entry?.Character;
            bool unlocked = Friend != null && progress >= entry.UnlockAt;
            _button.interactable = unlocked;
            _portrait.sprite = unlocked ? Friend.BoostIcon : null;
            _portrait.gameObject.SetActive(unlocked);
            _locked.SetActive(!unlocked);
            _silhouette.sprite = Friend != null && !unlocked ? Friend.Silhouette : null;
            _silhouette.enabled = _silhouette.sprite != null;
            _unknown.gameObject.SetActive(!unlocked && !_silhouette.enabled);
            _level.text = Friend != null && !unlocked ? $"Level {entry.UnlockAt}" : "";
        }

        public void MarkSelected(SOPawFriend friend) =>
            _selected.SetActive(_button.interactable && Friend == friend);
    }
}
