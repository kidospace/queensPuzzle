using Common;
using UnityEngine;

namespace qp {

    /// <summary>
    /// The list of characters, loaded from Resources/Characters. All[0] is the default: it is
    /// used when nothing (or an unknown id) is selected, and it fills any prefab another
    /// character doesn't have yet. The selection itself is AppData.CharacterId.
    /// </summary>
    [CreateAssetMenu(fileName = "Characters", menuName = "QueensPuzzle/Characters")]
    public class SOCharacters : ScriptableObject {

        public SOCharacter[] All;

        const string ResourcePath = "Characters";
        static SOCharacters _instance;

        public static SOCharacters Instance {
            get {
                if (_instance == null) {
                    _instance = Resources.Load<SOCharacters>(ResourcePath);
                    if (_instance == null)
                        CDebug.LogError($"[SOCharacters] Resources/{ResourcePath}.asset not found.");
                }
                return _instance;
            }
        }

        public static SOCharacter Default => Instance.All[0];

        /// <summary>The selected character, or the default when the saved id is unknown.</summary>
        public static SOCharacter Selected {
            get {
                var id = AppData.CharacterId.Value;
                foreach (var c in Instance.All)
                    if (c != null && c.Id == id) return c;
                return Default;
            }
        }

        public static GameObject BoardPrefab => Selected.Board != null ? Selected.Board : Default.Board;
        public static GameObject WinPrefab => Selected.Win != null ? Selected.Win : Default.Win;
        public static GameObject LosePrefab => Selected.Lose != null ? Selected.Lose : Default.Lose;
    }
}
