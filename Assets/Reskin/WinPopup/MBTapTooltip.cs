using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace qp {

    /// <summary>
    /// A tooltip that shows only when its target is tapped. Sits on the target (a raycast-target
    /// Graphic on it or under it catches the tap); <see cref="Tooltip"/> is the bubble.
    /// A tap on the target fades it in; the next tap anywhere — or <see cref="ShowSeconds"/>
    /// later — fades it out. Hidden again every time the screen opens.
    /// </summary>
    public class MBTapTooltip : MonoBehaviour, IPointerClickHandler {

        public CanvasGroup Tooltip;
        [Tooltip("Hides by itself after this long; 0 = stays until the next tap.")]
        public float ShowSeconds = 3f;

        const float FadeSeconds = 0.25f;
        const float ScaleFrom = 0.96f;     // settles into place as it fades in (× its own scale)

        bool _shown;
        bool _closedByPress;   // this press closed it: its click on the target must not reopen it
        int _openedFrame = -1;
        Coroutine _run;
        Vector3 _scale = Vector3.one;      // the bubble's scale as set in the prefab

        void Awake() {
            if (Tooltip != null) _scale = Tooltip.transform.localScale;
        }

        void OnEnable() {
            _shown = false;
            _closedByPress = false;
            _apply(0f);
        }

        void OnDisable() {
            _run = null;   // coroutines stop with the object
        }

        // Any press, anywhere, closes an open tooltip. The click that may follow on the target
        // arrives on release, so it is told not to open it again.
        void Update() {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            if (_shown && Time.frameCount != _openedFrame) {
                _closedByPress = true;
                _set(false);
            } else if (!_shown) {
                _closedByPress = false;
            }
        }

        public void OnPointerClick(PointerEventData e) {
            if (Tooltip == null) return;
            if (_closedByPress) { _closedByPress = false; return; }
            if (_shown) { _set(false); return; }
            _openedFrame = Time.frameCount;
            _set(true);
        }

        void _set(bool show) {
            _shown = show;
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(_fade(show));
        }

        // One run per show: fade in, wait, fade out — so stopping it (a tap) also drops its timer.
        IEnumerator _fade(bool show) {
            yield return _tween(show ? 1f : 0f);
            if (show && ShowSeconds > 0f) {
                yield return new WaitForSecondsRealtime(ShowSeconds);
                _shown = false;
                yield return _tween(0f);
            }
            _run = null;
        }

        IEnumerator _tween(float to) {
            float from = Tooltip.alpha;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime) {
                _apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / FadeSeconds)));
                yield return null;
            }
            _apply(to);
        }

        void _apply(float a) {
            if (Tooltip == null) return;
            Tooltip.alpha = a;
            Tooltip.blocksRaycasts = false;
            Tooltip.interactable = false;
            Tooltip.transform.localScale = _scale * Mathf.Lerp(ScaleFrom, 1f, a);
        }
    }
}
