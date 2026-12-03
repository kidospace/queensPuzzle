using UnityEngine;
using UnityEngine.UI;

namespace qp {

    /// <summary>
    /// On a card in a layout group (the lobby's Container): while none of its children — its
    /// states — is on, the layout skips it, so the cards that show something close up. The card
    /// itself stays active: its script has to keep running to turn a state on again (Debug).
    /// </summary>
    [RequireComponent(typeof(LayoutElement))]
    public class MBLayoutSkipEmpty : MonoBehaviour {

        LayoutElement _element;

        void Awake() {
            _element = GetComponent<LayoutElement>();
        }

        void LateUpdate() {
            bool empty = _isEmpty();
            if (_element.ignoreLayout != empty) _element.ignoreLayout = empty;   // marks the layout dirty
        }

        bool _isEmpty() {
            foreach (Transform state in transform)
                if (state.gameObject.activeSelf) return false;
            return true;
        }
    }
}
