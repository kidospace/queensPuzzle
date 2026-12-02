using UnityEngine;

namespace qp {

    /// <summary>
    /// Puts the selected character's prefab into a slot (board cell, win/lose popup). Slots are
    /// empty in their prefabs — no character is nested there — so this always instantiates;
    /// callers call it once and cache what they need. The instance keeps the placement on its
    /// own root; the slot stays at identity. A character change applies from the next scene load.
    /// </summary>
    public static class CharacterSlot {

        public static GameObject Fill(Transform slot, GameObject prefab) {
            if (slot == null || prefab == null) return null;
            var go = Object.Instantiate(prefab, slot, false);
            go.name = prefab.name;
            return go;
        }
    }
}
