using UnityEngine;

namespace qp {

    /// <summary>
    /// One playable character (dog): the prefabs shown on the board, in the win popup and in the
    /// lose popup. Each prefab carries its own placement (position/scale on its root) — the slots
    /// it is loaded into stay at identity. A missing prefab falls back to the default character's
    /// (see SOCharacters), so a character can ship before all its animations are done.
    /// </summary>
    [CreateAssetMenu(fileName = "Character", menuName = "QueensPuzzle/Character")]
    public class SOCharacter : ScriptableObject {

        // Persisted in AppData.CharacterId — never rename once shipped.
        public string Id;

        public Sprite Icon;

        public GameObject Board;   // queen on a board cell
        public GameObject Win;     // win popup
        public GameObject Lose;    // lose popup
    }
}
