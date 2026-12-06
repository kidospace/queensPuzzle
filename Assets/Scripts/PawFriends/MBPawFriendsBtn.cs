using System.Collections.Generic;
using Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// The lobby's Paw Friends card — pure display over <see cref="SOPawFriends"/>.
    /// Exactly one child root is active:
    ///   $Progress   a friend is still ahead: $Line says how many levels are left and the $Track
    ///               cells fill with the share of its stretch already done (as on the win card)
    ///   $Choose     no friend left to win
    /// The selected friend's head in $Icon is MBSelectedFriendPortrait's.
    ///
    /// Nothing is saved: the friend a win reaches is already the player's, so the card looks past
    /// the current progress. Progress only changes by playing (another scene), so the card paints
    /// once on enable; in the Editor it keeps checking, for Debug changes while the lobby is open.
    /// </summary>
    public class MBPawFriendsBtn : MonoBehaviour {

        GameObject _progressRoot, _chooseRoot;
        TMP_Text _line;
        Image[] _fills;
        int _shownProgress = -1;

        void Awake() {
            var progressT = transform.RecursiveFindChild("$Progress");
            var chooseT = transform.RecursiveFindChild("$Choose");
            _progressRoot = progressT != null ? progressT.gameObject : null;
            _chooseRoot = chooseT != null ? chooseT.gameObject : null;
            if (progressT != null) {
                _line = progressT.RecursiveFindChild<TMP_Text>("$Line");
                var fills = new List<Image>();
                var track = progressT.RecursiveFindChild("$Track");
                if (track != null)
                    foreach (Transform cell in track) {
                        if (cell.name != "$Cell") continue;
                        var f = cell.RecursiveFindChild<Image>("$Fill");
                        if (f != null) fills.Add(f);
                    }
                _fills = fills.ToArray();
            }

            // Either face of the card opens the popup.
            var popup = FindAnyObjectByType<MBPawFriendsPopup>(FindObjectsInactive.Include);
            if (popup == null) CDebug.LogError("[MBPawFriendsBtn] MBPawFriendsPopup missing in the scene");
            foreach (var root in new[] { _progressRoot, _chooseRoot }) {
                var button = root != null ? root.GetComponent<Button>() : null;
                if (button != null && popup != null) button.onClick.AddListener(popup.Show);
            }
        }

        void OnEnable() => _apply();

#if UNITY_EDITOR
        void Update() {
            if (SOPawFriends.Progress != _shownProgress) _apply();
        }
#endif

        void _apply() {
            int progress = SOPawFriends.Progress;
            _shownProgress = progress;

            var next = SOPawFriends.Next(progress + 1, out int from);   // the friend at `progress` is already won
            if (_progressRoot != null) _progressRoot.SetActive(next != null);
            if (_chooseRoot != null) _chooseRoot.SetActive(next == null);
            if (next == null) return;

            int left = next.UnlockAt - progress;
            if (_line != null) _line.text = $"{left} level{(left == 1 ? "" : "s")} to a new friend!";
            if (_fills != null) PawFriendsTrack.Paint(_fills, PawFriendsTrack.Amount(progress, from, next.UnlockAt, _fills.Length));
        }
    }
}
