using System.Collections;
using System.Collections.Generic;
using Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// Paw Friends card on the win popup ($PawFriends): the way to the next friend (dog).
    /// The $Track cells fill with the share of its stretch already done (from the friend before
    /// it to its UnlockAt), $Title says how many levels are left, and the mystery tooltip's $Icon
    /// is the next dog's <see cref="SOPawFriend.Silhouette"/>. No friend left: the card hides.
    ///
    /// Nothing is saved: progress is <see cref="SOPawFriends.Progress"/>, and the win that reaches
    /// a friend's UnlockAt is the one that gives it. MBWinPopupAnim calls <see cref="Refresh"/> on
    /// every open (the card as it stood before this win) and <see cref="PlayGain"/> once the card
    /// has settled (animation event): this win's cell fills in, softly. On the winning step the
    /// card shows the real box from the start ($Box — a Gifts/Boxes instance, like the streak
    /// popup's, instead of the $Color picture), the title says "You found a new friend!" and the box
    /// flies into the gift popup as soon as the last cell is in, which opens on the new friend
    /// (<see cref="FriendReward"/>). Once it closes the card turns to the next friend, or fades
    /// away when none is left. <see cref="IsBusy"/> holds the win popup's Next until then.
    /// </summary>
    public class MBPawFriendsCard : MonoBehaviour {

        const string Gold = "#FEBD22";
        const float GainSeconds = 0.9f;    // a new cell fading in, slowly
        const float GainScale = 1.03f;     // ...barely settling from this size
        const int CloseLevels = 10;        // up to this many left it is "Only N levels"
        const float LaunchAt = 0.5f;       // share of the cell's fill after which a friend's gift flies
        const float TurnSeconds = 0.5f;    // after the gift: the card fading to the next friend (or away)

        Image[] _fills;          // $Fill of every $Cell, in order
        TMP_Text _title;
        Image _mystery;          // $MysteryTooltip/$Icon
        Image _picture;          // $Color: the gift as the card shows it
        CanvasGroup _boxGroup;   // $Box: the real box, shown only when a friend is given
        RectTransform _box;      // ...its box instance: the gift that flies into the popup
        CanvasGroup _group;      // on this object — the Animator owns $Card's
        bool _cached;

        int _progress, _before, _after;   // cells filled before this win / after it
        SOPawFriend _won;                 // the friend this win reached, or null
        MBGiftPopup _giftPopup;
        Coroutine _gain;
        bool _busy;

        /// <summary>The new-friend gift is on its way or open: the win popup holds Next.</summary>
        public bool IsBusy => _busy && isActiveAndEnabled;

        /// <summary>Paint the card as it stood before this win, or hide it when no friend is left.</summary>
        public void Refresh() {
            _ensureCached();
            if (_gain != null) { StopCoroutine(_gain); _gain = null; }
            _busy = false;
            if (_group != null) _group.alpha = 1f;
            _showPicture();
            if (_title != null) _title.alpha = 1f;

            _progress = SOPawFriends.Progress;
            var next = SOPawFriends.Next(_progress, out int from);
            gameObject.SetActive(next != null);
            if (next == null) return;

            _won = next.UnlockAt == _progress ? next.Character : null;
            if (_won != null) {
                if (_giftPopup == null) _giftPopup = FindAnyObjectByType<MBGiftPopup>(FindObjectsInactive.Include);
                _busy = _giftPopup != null;
                if (_busy) _showBox();   // the gift that will fly is the box from the gift popup
            }
            _paint(next, from, _progress - 1);
            _after = _cellsAt(_progress, from, next.UnlockAt - from);
            // the count is already this win's; only the friend's own step turns its title later
            if (_won == null && _title != null) _title.text = _titleText(next.UnlockAt - _progress);
        }

        /// <summary>Animation event (via MBWinPopupAnim), once the card has settled: this win's
        /// cell fills in, and on a friend's step its gift opens.</summary>
        public void PlayGain() {
            if (!isActiveAndEnabled) return;
            if (_after <= _before && _won == null) return;
            if (_gain != null) StopCoroutine(_gain);
            _gain = StartCoroutine(_playGain());
        }

        void OnDisable() {
            _gain = null;     // coroutines stop with the object
            _busy = false;    // never hold Next for a card that is gone
        }

        IEnumerator _playGain() {
            // this win's cell; on a friend's step the gift takes off once the cell reads as full,
            // while the rest of its fade finishes under the popup
            bool launched = false;
            for (int i = _before; i < _after; i++) _fills[i].gameObject.SetActive(true);
            for (float t = 0f; t < GainSeconds; t += Time.unscaledDeltaTime) {
                if (!launched && t >= GainSeconds * LaunchAt) launched = _launchGift();
                float p = Mathf.SmoothStep(0f, 1f, t / GainSeconds);
                for (int i = _before; i < _after; i++) {
                    _fills[i].transform.localScale = Vector3.one * Mathf.Lerp(GainScale, 1f, p);
                    _setAlpha(_fills[i], p);
                }
                yield return null;
            }
            for (int i = _before; i < _after; i++) {
                _fills[i].transform.localScale = Vector3.one;
                _setAlpha(_fills[i], 1f);
            }

            if (!launched) launched = _launchGift();
            if (launched) {
                yield return new WaitWhile(() => _giftPopup.IsShowing);
                yield return _turnToNext();
            }
            _busy = false;
            _gain = null;
        }

        // The friend's gift flies from the card into the gift popup. False when this win gives none.
        bool _launchGift() {
            if (_won == null || _giftPopup == null) return false;
            if (_title != null) _title.text = _titleText(0);
            GiftsManager.ShowGift(_giftPopup, EGiftBox.PawFriends,
                new IReward[] { new FriendReward { friend = _won } }, _box);
            if (_box != null) _box.gameObject.SetActive(false);   // the popup's box takes over
            return true;
        }

        // After the gift: the card fades out and comes back on the next friend, or stays gone.
        IEnumerator _turnToNext() {
            var next = SOPawFriends.Next(_progress + 1, out int from);   // past the friend just won
            yield return _fadeGroup(0f);
            if (next == null) { gameObject.SetActive(false); yield break; }
            _paint(next, from, _progress);
            _showPicture();
            yield return _fadeGroup(1f);
        }

        // Cells, title and mystery picture for `next`, as they stand at `progress`.
        void _paint(SOPawFriends.Friend next, int from, int progress) {
            _before = _cellsAt(progress, from, next.UnlockAt - from);
            for (int i = 0; i < _fills.Length; i++) {
                _fills[i].gameObject.SetActive(i < _before);
                _fills[i].transform.localScale = Vector3.one;
                _setAlpha(_fills[i], 1f);
            }
            if (_title != null) _title.text = _titleText(next.UnlockAt - progress);
            if (_mystery != null && next.Character.Silhouette != null) _mystery.sprite = next.Character.Silhouette;
        }

        // The card's own picture, the real box off (every open, and after a gift).
        void _showPicture() {
            if (_picture != null) { _picture.gameObject.SetActive(true); _setAlpha(_picture, 1f); }
            if (_boxGroup != null) { _boxGroup.alpha = 0f; _boxGroup.gameObject.SetActive(false); }
            if (_box != null) { _box.gameObject.SetActive(true); _box.localScale = Vector3.one; }
        }

        // The real box in the picture's place — the one that will fly.
        void _showBox() {
            if (_boxGroup == null) return;
            _boxGroup.gameObject.SetActive(true);
            _boxGroup.alpha = 1f;
            if (_picture != null) _picture.gameObject.SetActive(false);
        }

        IEnumerator _fadeGroup(float to) {
            if (_group == null) yield break;
            float from = _group.alpha;
            for (float t = 0f; t < TurnSeconds; t += Time.unscaledDeltaTime) {
                _group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / TurnSeconds));
                yield return null;
            }
            _group.alpha = to;
        }

        // "Only" while the friend is close; far away it would sound wrong ("Only 37 levels").
        static string _titleText(int left) {
            if (left <= 0) return "You found a new friend!";
            string levels = $"<color={Gold}>{left} level{(left == 1 ? "" : "s")}</color>";
            return left <= CloseLevels ? $"Only {levels} to a new friend!" : $"{levels} to a new friend!";
        }

        int _cellsAt(int progress, int from, int span) =>
            Mathf.Clamp(Mathf.FloorToInt(_fills.Length * (progress - from) / (float)Mathf.Max(1, span)), 0, _fills.Length);

        static void _setAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

        void _ensureCached() {
            if (_cached) return;
            _cached = true;
            var fills = new List<Image>();
            var track = transform.RecursiveFindChild("$Track");
            if (track != null)
                foreach (Transform cell in track) {
                    if (cell.name != "$Cell") continue;
                    var f = cell.RecursiveFindChild<Image>("$Fill");
                    if (f != null) fills.Add(f);
                }
            _fills = fills.ToArray();
            _title = transform.RecursiveFindChild<TMP_Text>("$Title");
            var tip = transform.RecursiveFindChild("$MysteryTooltip");
            if (tip != null) _mystery = tip.RecursiveFindChild<Image>("$Icon");
            _picture = transform.RecursiveFindChild<Image>("$Color");
            var box = transform.RecursiveFindChild("$Box");
            if (box != null) {
                _boxGroup = box.GetComponent<CanvasGroup>();
                if (_boxGroup == null) _boxGroup = box.gameObject.AddComponent<CanvasGroup>();
                if (box.childCount > 0) _box = box.GetChild(0) as RectTransform;
            }
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
        }
    }
}
