using System.Collections;
using System.Collections.Generic;
using Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// The Paw Friends popup, opened from the lobby card: the picked friend's happy win dog on
    /// top ($Dog, Spine), the way to the next friend, and eight fixed seats $Friend0..7 (two rows
    /// of four), one per <see cref="SOPawFriends"/> entry in order.
    ///
    /// A seat shows its friend's head ($Icon) once it is won, its $Silhouette and "Level N" under
    /// $Locked before that, and $Mystery when the asset has no friend for it yet. Tapping a won
    /// friend picks it at once (AppData.CharacterId); $Selected marks the one in use.
    /// $Next — $Line and the $Track cells, as on the lobby card — is there only while a friend is
    /// still ahead.
    ///
    /// Nothing is saved here but the pick: won = Progress >= UnlockAt. Painted on every Show;
    /// progress cannot move while it is open.
    ///
    /// Woken by the lobby and hidden after the first layout pass, like the other popups.
    /// </summary>
    public sealed class MBPawFriendsPopup : MonoBehaviour {

        const int Seats = 8;
        const float FadeSeconds = 0.15f;

        class Seat {
            public Button Button;
            public Image Icon, Silhouette;
            public TMP_Text Level;
            public GameObject Locked, Mystery, Selected;
            public SOPawFriend Friend;     // null: no friend for this seat yet
            public bool Won;
        }

        readonly Seat[] _seats = new Seat[Seats];
        Transform _dogSlot;                                   // $Dog: the picked friend, happy, on top
        readonly Dictionary<SOPawFriend, MBSpinePlayer> _dogs = new Dictionary<SOPawFriend, MBSpinePlayer>();
        GameObject _next;
        TMP_Text _nextLine;
        Image[] _fills;

        CanvasGroup _group;
        bool _showing;
        Coroutine _fading;

        public bool IsShowing => _showing;

        void Awake() {
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;      // invisible, but alive for the layout pass

            for (int i = 0; i < Seats; i++) {
                var t = transform.RecursiveFindChild("$Friend" + i);
                if (t == null) { CDebug.LogError($"[PawFriendsPopup] $Friend{i} is missing from the prefab"); continue; }
                var seat = new Seat {
                    Button = t.GetComponent<Button>(),
                    Icon = t.RecursiveFindChild<Image>("$Icon"),
                    Silhouette = t.RecursiveFindChild<Image>("$Silhouette"),
                    Level = t.RecursiveFindChild<TMP_Text>("$Level"),
                    Locked = _child(t, "$Locked"),
                    Mystery = _child(t, "$Mystery"),
                    Selected = _child(t, "$Selected"),
                };
                if (seat.Button != null) seat.Button.onClick.AddListener(() => _pick(seat));
                _seats[i] = seat;
            }

            _dogSlot = transform.RecursiveFindChild("$Dog");
            if (_dogSlot == null) CDebug.LogError("[PawFriendsPopup] $Dog is missing from the prefab");

            var next = transform.RecursiveFindChild("$Next");
            if (next != null) {
                _next = next.gameObject;
                _nextLine = next.RecursiveFindChild<TMP_Text>("$Line");
                var fills = new List<Image>();
                var track = next.RecursiveFindChild("$Track");
                if (track != null)
                    foreach (Transform cell in track) {
                        if (cell.name != "$Cell") continue;
                        var f = cell.RecursiveFindChild<Image>("$Fill");
                        if (f != null) fills.Add(f);
                    }
                _fills = fills.ToArray();
            }

            var close = transform.RecursiveFindChild<Button>("$%ContinueButton");
            if (close != null) close.onClick.AddListener(Close);
            else CDebug.LogError("[PawFriendsPopup] $%ContinueButton is missing from the prefab");
        }

        // Stay ACTIVE but invisible for the first frames so the UI lays out at real size, then
        // hide until Show().
        IEnumerator Start() {
            // the picked dog is built now, with the lobby, not on the first tap: a Spine dog's
            // first build is the one heavy step here
            _showDog(SOPawFriends.Selected);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            if (_showing) yield break;          // opened meanwhile: its own fade owns the alpha
            _group.alpha = 1f;
            gameObject.SetActive(false);
        }

        public void Show() {
            if (_fading != null) { StopCoroutine(_fading); _fading = null; }
            _showing = true;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            gameObject.SetActive(true);
            _paint();
            var anim = GetComponent<IPopupAnim>();
            if (anim != null) { _group.alpha = 1f; anim.PlayIn(); }
            else _fading = StartCoroutine(_fade(1f));
        }

        public void Close() {
            if (!_showing || !_group.blocksRaycasts) return;   // closed, or already on the way out
            if (!gameObject.activeInHierarchy) { _showing = false; return; }
            if (_fading != null) StopCoroutine(_fading);       // still fading in: turn around
            _group.blocksRaycasts = false;      // nothing can be tapped on the way out
            _fading = StartCoroutine(_fade(0f));
        }

        IEnumerator _fade(float to) {
            float from = _group.alpha;
            for (float e = 0f; e < FadeSeconds; e += Time.unscaledDeltaTime) {
                _group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / FadeSeconds));
                yield return null;
            }
            _group.alpha = to;
            _fading = null;
            if (to > 0f) yield break;
            _group.alpha = 1f;                  // back to the prefab's value for the next open
            _group.blocksRaycasts = true;
            _showing = false;
            gameObject.SetActive(false);
        }

        void _paint() {
            int progress = SOPawFriends.Progress;
            var all = SOPawFriends.Instance.All;
            for (int i = 0; i < Seats; i++) {
                var seat = _seats[i];
                if (seat == null) continue;
                var entry = i < all.Length ? all[i] : null;
                seat.Friend = entry?.Character;
                seat.Won = seat.Friend != null && progress >= entry.UnlockAt;
                bool locked = seat.Friend != null && !seat.Won;

                _show(seat.Icon != null ? seat.Icon.gameObject : null, seat.Won);
                if (seat.Won && seat.Icon != null) seat.Icon.sprite = seat.Friend.BoostIcon;
                _show(seat.Locked, locked);
                if (locked) {
                    if (seat.Silhouette != null) seat.Silhouette.sprite = seat.Friend.Silhouette;
                    if (seat.Level != null) seat.Level.text = $"Level {entry.UnlockAt}";
                }
                _show(seat.Mystery, seat.Friend == null);
                if (seat.Button != null) seat.Button.interactable = seat.Won;
            }
            _markSelected();

            var next = SOPawFriends.Next(progress + 1, out int from);   // the friend at `progress` is already won
            _show(_next, next != null);
            if (next == null) return;
            int left = next.UnlockAt - progress;
            if (_nextLine != null) _nextLine.text = $"{left} level{(left == 1 ? "" : "s")} to a new friend!";
            if (_fills != null) PawFriendsTrack.Paint(_fills, PawFriendsTrack.Amount(progress, from, next.UnlockAt, _fills.Length));
        }

        void _pick(Seat seat) {
            if (!seat.Won || seat.Friend.Id == AppData.CharacterId.Value) return;
            AppData.CharacterId.Value = seat.Friend.Id;
            _markSelected();
        }

        // $Selected on the friend in use, and that friend on top.
        void _markSelected() {
            var selected = SOPawFriends.Selected;   // falls back to the default friend
            foreach (var seat in _seats)
                if (seat != null) _show(seat.Selected, seat.Won && seat.Friend == selected);
            _showDog(selected);
        }

        // The friend's win dog (its Win prefab, as on the win popup) in $Dog, playing its happy
        // entrance into the idle. Built the first time a friend is shown, then kept.
        void _showDog(SOPawFriend friend) {
            if (_dogSlot == null || friend == null) return;
            if (!_dogs.TryGetValue(friend, out var dog)) {
                var prefab = friend.Win != null ? friend.Win : SOPawFriends.Default.Win;
                var go = CharacterSlot.Fill(_dogSlot, prefab);
                dog = go != null ? go.GetComponentInChildren<MBSpinePlayer>(true) : null;
                if (dog == null) { if (go != null) Destroy(go); return; }
                _dogs[friend] = dog;
                _setBones(dog);
            }
            // the instance's root, not the player's object: the prefab may hold it on a child
            foreach (var other in _dogs.Values) if (other != dog) _show(_root(other), false);
            _show(_root(dog), true);
            if (dog.Controller != null && dog.Controller.Find(WinIn) != null) dog.Play(WinIn);
        }

        const string WinIn = "WinIn";   // the win dog's happy entrance; its controller chains to the idle

        // The win dog holds the bones of the last level; here it shows the full three.
        static void _setBones(MBSpinePlayer dog) {
            var skeleton = dog.GetComponent<Spine.Unity.ISkeletonComponent>()?.Skeleton;
            if (skeleton == null) return;
            skeleton.SetAttachment("bone_1", null);
            skeleton.SetAttachment("bone_2", null);
            skeleton.SetAttachment("bone_3", "3Bones");
        }

        // The dog's instance in $Dog (the slot's direct child).
        GameObject _root(MBSpinePlayer dog) {
            var t = dog.transform;
            while (t.parent != null && t.parent != _dogSlot) t = t.parent;
            return t.gameObject;
        }

        static GameObject _child(Transform parent, string name) {
            var found = parent.RecursiveFindChild(name);
            return found != null ? found.gameObject : null;
        }

        static void _show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }
    }
}
