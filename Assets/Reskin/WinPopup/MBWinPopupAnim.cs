using Coffee.UIExtensions;
using Common;
using UnityEngine;

namespace qp {
    /// <summary>
    /// Reskin-side show visuals for the win popup: rewinds the Animator on every open and
    /// receives the animation events fired by WinPopupShow.anim. Lives in the reskin folder
    /// so MBWinPopup itself carries no skin-specific references.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class MBWinPopupAnim : MonoBehaviour, IPopupAnim {

        static readonly int ShowState = Animator.StringToHash("Show");

        Animator _animator;
        MBSpinePlayer _char;
        MBPawFriendsCard _friends;   // bottom card: the way to the next friend

        void Awake() {
            _animator = GetComponent<Animator>();
            _friends = GetComponentInChildren<MBPawFriendsCard>(true);
            // $WinQueen is the popup's own slot (CanvasGroup, kept at identity); the selected
            // character is loaded into it and carries its own placement.
            var slot = transform.RecursiveFindChild("$WinQueen");
            CharacterSlot.Fill(slot, SOPawFriends.WinPrefab);
            _char = slot != null ? slot.GetComponentInChildren<MBSpinePlayer>(true) : null;
        }

        /// <summary>Rewinds and plays the show cascade. Driven by MBWinPopup.Show.</summary>
        public void PlayIn() {
            // Clear the previous run's last frame so the dog opens on the neutral "WinIn" first
            // frame instead of flashing the stale pose until PlayCharIn fires later in the cascade.
            if (_char != null) _char.StartFrame("WinIn");
            _SetBones();
            if (_friends != null) _friends.Refresh();

            _animator.Play(ShowState, 0, 0f);

            // Evaluate frame 0 now, or the popup renders one frame at rest values before the
            // Animator's own update lands. Guarded because Update asserts on m_DidAwake if the
            // Animator has not awoken yet.
            if (_animator.isInitialized) _animator.Update(0f);
        }

        /// <summary>True once the Show cascade has played through (or moved on to Idle).</summary>
        public bool IsFinished() {
            if (_animator == null || !_animator.isInitialized) return true;
            var st = _animator.GetCurrentAnimatorStateInfo(0);
            return !st.IsName("Show") || st.normalizedTime >= 1f;
        }

        // The dog holds the bones the player finished with: slots bone_1..3 carry attachments
        // "1Bone"/"2Bones"/"3Bones" and the win animations never key them, so a direct set sticks.
        // 3 is the game's bone count (top-bar row) and all the skeleton has.
        void _SetBones() {
            var skeleton = _char != null ? _char.GetComponent<Spine.Unity.ISkeletonComponent>()?.Skeleton : null;
            if (skeleton == null) return;
            int left = Mathf.Clamp(3 - AppData.LastPlayData.bonesLost, 1, 3);
            for (int i = 1; i <= 3; i++)
                skeleton.SetAttachment($"bone_{i}", i != left ? null : i == 1 ? "1Bone" : $"{i}Bones");
        }

        /// <summary>Animation event. Starts the character; its controller chains WinIn -> WinIdle.</summary>
        public void PlayCharIn() {
            if (_char != null) _char.Play("WinIn");
        }

        /// <summary>Animation event, once the Paw Friends card has settled: this win's cell fills.</summary>
        public void PlayPawFriends() {
            if (_friends != null) _friends.PlayGain();
        }

        /// <summary>Animation event. Barks the win puppy. Silent while the clip is still a placeholder.</summary>
        public void PlayPuppySFX() {
            var clip = GPSFX.Instance.PuppyWin;
            if (clip != null) CommonSFX.Play(clip);
        }

        /// <summary>Animation event. Fires the particle system named by the event's string argument.</summary>
        public void PlayPS(string psName) {
            var t = transform.RecursiveFindChild(psName);
            if (t == null) return;

            // UIParticle wraps the emitter to render it inside the canvas and owns its play
            // state — going straight to ParticleSystem.Play would bypass that bookkeeping.
            var uip = t.GetComponent<UIParticle>();
            if (uip != null) { uip.Play(); return; }

            var ps = t.GetComponent<ParticleSystem>();
            if (ps != null) ps.Play();
        }
    }
}
