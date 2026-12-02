using UnityEngine;

namespace qp {

    /// <summary>
    /// One playable character (dog): the prefabs shown on the board, in the win popup and in the
    /// lose popup. Each prefab carries its own placement (position/scale on its root) — the slots
    /// it is loaded into stay at identity. A missing prefab falls back to the default character's
    /// (see SOPawFriends), so a character can ship before all its animations are done.
    /// </summary>
    [CreateAssetMenu(fileName = "PawFriend", menuName = "QueensPuzzle/Paw Friend")]
    public class SOPawFriend : ScriptableObject {

        // Persisted in AppData.CharacterId — never rename once shipped.
        public string Id;

        [Tooltip("The dog's head: the Queen boost button and its reward card while this dog is " +
                 "selected, and the dog's own card in the gift that gives it.")]
        [UnityEngine.Serialization.FormerlySerializedAs("Icon")]
        public Sprite BoostIcon;

        [Tooltip("Hidden portrait shown on the gift preview before this friend is unlocked.")]
        public Sprite Silhouette;

        public GameObject Board;   // queen on a board cell
        public GameObject Win;     // win popup
        public GameObject Lose;    // lose popup
    }
}
