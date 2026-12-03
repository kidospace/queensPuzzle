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
    /// Display only — nothing saved, nothing won here. MBWinPopupAnim calls <see cref="Refresh"/>
    /// on every open (the cells as they stood before this win) and <see cref="PlayGain"/> once the
    /// card has settled (animation event): the cells this win added fill in, softly.
    /// </summary>
    public class MBPawFriendsCard : MonoBehaviour {

        const string Gold = "#FEBD22";
        const float GainSeconds = 0.9f;    // a new cell fading in, slowly
        const float GainScale = 1.03f;     // ...barely settling from this size
        const int CloseLevels = 10;        // up to this many left it is "Only N levels"

        Image[] _fills;          // $Fill of every $Cell, in order
        TMP_Text _title;
        Image _mystery;          // $MysteryTooltip/$Icon
        bool _cached;
        int _before, _after;     // cells filled before this win / after it
        Coroutine _gain;

        /// <summary>Show the way to the next friend, or hide the card when none is left.</summary>
        public void Refresh() {
            _ensureCached();
            if (_gain != null) { StopCoroutine(_gain); _gain = null; }
            int progress = SOPawFriends.Progress;
            var next = SOPawFriends.Next(progress, out int from);
            gameObject.SetActive(next != null);
            if (next == null) return;

            int span = Mathf.Max(1, next.UnlockAt - from);
            _after = _cellsAt(progress, from, span);
            _before = _cellsAt(progress - 1, from, span);   // every win is one step
            for (int i = 0; i < _fills.Length; i++) {
                _fills[i].gameObject.SetActive(i < _before);
                _fills[i].transform.localScale = Vector3.one;
                _setAlpha(_fills[i], 1f);
            }

            if (_title != null) _title.text = _titleText(next.UnlockAt - progress);

            if (_mystery != null && next.Character.Silhouette != null) _mystery.sprite = next.Character.Silhouette;
        }

        /// <summary>Animation event (via MBWinPopupAnim), once the card has settled: the cells this
        /// win added fill in. Usually one; none when a long stretch did not reach the next cell.</summary>
        public void PlayGain() {
            if (!isActiveAndEnabled || _after <= _before) return;
            if (_gain != null) StopCoroutine(_gain);
            _gain = StartCoroutine(_playGain());
        }

        IEnumerator _playGain() {
            for (int i = _before; i < _after; i++) _fills[i].gameObject.SetActive(true);
            for (float t = 0f; t < GainSeconds; t += Time.unscaledDeltaTime) {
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
            _gain = null;
        }

        // "Only" while the friend is close; far away it would sound wrong ("Only 37 levels").
        static string _titleText(int left) {
            if (left <= 0) return "You found a new friend!";
            string levels = $"<color={Gold}>{left} level{(left == 1 ? "" : "s")}</color>";
            return left <= CloseLevels ? $"Only {levels} to a new friend!" : $"{levels} to a new friend!";
        }

        int _cellsAt(int progress, int from, int span) =>
            Mathf.Clamp(Mathf.FloorToInt(_fills.Length * (progress - from) / (float)span), 0, _fills.Length);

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
            _mystery = transform.RecursiveFindChild("$MysteryTooltip")?.RecursiveFindChild<Image>("$Icon");
        }
    }
}
