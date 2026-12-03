using UnityEngine;
using UnityEngine.UI;

namespace qp {
    [RequireComponent(typeof(Image))]
    public class MBSelectedFriendPortrait : MonoBehaviour {
        Image _portrait;
        string _characterId;

        void Awake() {
            _portrait = GetComponent<Image>();
        }

        void OnEnable() {
            Refresh();
        }

        void Update() {
            if (_characterId != AppData.CharacterId.Value) Refresh();
        }

        void Refresh() {
            _characterId = AppData.CharacterId.Value;
            var friend = SOPawFriends.Selected;
            _portrait.sprite = friend.BoostIcon != null ? friend.BoostIcon : SOPawFriends.Default.BoostIcon;
        }
    }
}
