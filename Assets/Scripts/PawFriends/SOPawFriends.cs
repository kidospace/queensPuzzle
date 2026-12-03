using Common;
using UnityEngine;

namespace qp {

    /// <summary>
    /// Paw Friends — the list of characters (dogs) and when each one is won, loaded from
    /// Resources/PawFriends. All[0] is the default: it is used when nothing (or an unknown id) is
    /// selected, and it fills any prefab another character doesn't have yet. The selection itself
    /// is AppData.CharacterId.
    /// </summary>
    [CreateAssetMenu(fileName = "PawFriends", menuName = "QueensPuzzle/Paw Friends")]
    public class SOPawFriends : ScriptableObject {

        [System.Serializable]
        public class Friend {
            public SOPawFriend Character;

            [Tooltip("Won once the player's progress (campaign levels + dailies solved) reaches this. " +
                     "0 = everyone has it.")]
            public int UnlockAt;
        }

        public Friend[] All;

        const string ResourcePath = "PawFriends";
        static SOPawFriends _instance;

        public static SOPawFriends Instance {
            get {
                if (_instance == null) {
                    _instance = Resources.Load<SOPawFriends>(ResourcePath);
                    if (_instance == null)
                        CDebug.LogError($"[SOPawFriends] Resources/{ResourcePath}.asset not found.");
                }
                return _instance;
            }
        }

        public static SOPawFriend Default => Instance.All[0].Character;

        /// <summary>The selected character, or the default when the saved id is unknown.</summary>
        public static SOPawFriend Selected {
            get {
                var id = AppData.CharacterId.Value;
                foreach (var f in Instance.All)
                    if (f.Character != null && f.Character.Id == id) return f.Character;
                return Default;
            }
        }

        public static GameObject BoardPrefab => Selected.Board != null ? Selected.Board : Default.Board;
        public static GameObject WinPrefab => Selected.Win != null ? Selected.Win : Default.Win;
        public static GameObject LosePrefab => Selected.Lose != null ? Selected.Lose : Default.Lose;

        // ---- progress -----------------------------------------------------------------------------

        /// <summary>The player's progress toward friends: campaign levels won + dailies solved.
        /// Nothing is saved for it.</summary>
        public static int Progress => AppData.LevelIdx.Value + DailyChallengeManager.BoardsSolved;

        /// <summary>The friend still ahead at <paramref name="progress"/> — the nearest one whose
        /// UnlockAt is not passed yet — or null when none is left. <paramref name="from"/> is where
        /// its stretch starts: the UnlockAt of the friend before it (0 for the first).</summary>
        public static Friend Next(int progress, out int from) {
            from = 0;
            Friend next = null;
            var all = Instance != null ? Instance.All : null;
            if (all == null) return null;
            foreach (var f in all) {
                if (f == null || f.Character == null || f.UnlockAt <= 0) continue;   // 0 = everyone has it
                if (f.UnlockAt >= progress) { if (next == null || f.UnlockAt < next.UnlockAt) next = f; }
                else if (f.UnlockAt > from) from = f.UnlockAt;
            }
            return next;
        }
    }
}
