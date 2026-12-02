using System;
using Common;
using UnityEngine;

namespace qp {
    public class MBQueenMark : MBABSMarkAnim {

        // the character sits in the "$Character" CHILD slot: MBMarkPopIn pops the root scale to
        // 1, so the character's own placement lives one level down where the pop can't stomp it
        private MBSpinePlayer _player;

        /// <summary>Builds the character now (MBCell.Init, solution cells only) so the first tap
        /// doesn't pay for instantiating it or for Spine's skeleton setup.</summary>
        internal void Preload() {
            var player = _Player();
            if (player != null) player.Prepare();   // Unity null, not ?.
        }

        // Fills $Character with the selected character on first use, then caches its Spine
        // player. Only solution cells get one (Preload); this lazy path is the fallback.
        private MBSpinePlayer _Player() {
            if (_player == null) {
                CharacterSlot.Fill(transform.RecursiveFindChild("$Character"), SOPawFriends.BoardPrefab);
                _player = GetComponentInChildren<MBSpinePlayer>(true);
            }
            return _player;
        }

        internal void Play(string v) {
            _Player().Play(v);
        }

        internal float StateLength(string v) {
            return _Player().StateLength(v);
        }

        public override void InitIn() {
            base.InitIn();
            _Player().StartFrame("Idle");   // restored queens hold the Idle first frame, not the bind pose
        }

        public override void ActIn() {
            gameObject.SetActive(true);
            _Player().StartFrame("Idle");   // begin on the Idle first frame
            GetComponent<MBMarkPopIn>().PopIn();
            MBGameplay.instance.QueenMarkPS.Play(transform.position);
        }

        public override void ActOut() {
            throw new NotImplementedException();
        }
    }
}
