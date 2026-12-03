using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// The Paw Friends $Track (win card, lobby card): its cells share the stretch to the next friend,
    /// so on a long stretch a win only fills part of a cell — 10→50 has 4 levels a cell, a quarter
    /// a win. A cell's $Fill shows its share by its width (right anchor), which keeps the sliced
    /// sprite's rounded ends.
    /// </summary>
    public static class PawFriendsTrack {

        /// <summary>How many cells' worth is done at `progress` on the stretch from `from` to
        /// `unlockAt` (0..cells, fractional).</summary>
        public static float Amount(int progress, int from, int unlockAt, int cells) =>
            Mathf.Clamp(cells * (progress - from) / (float)Mathf.Max(1, unlockAt - from), 0f, cells);

        /// <summary>Cells below `amount` full, the one it falls in partly, the rest empty.</summary>
        public static void Paint(Image[] fills, float amount) {
            if (fills == null) return;
            for (int i = 0; i < fills.Length; i++) {
                float share = Mathf.Clamp01(amount - i);
                fills[i].gameObject.SetActive(share > 0f);
                var rt = fills[i].rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(share, 1f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
        }
    }
}
