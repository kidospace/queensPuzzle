using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace qp {
    public class MBPawFriendShowcase : MonoBehaviour {
        [SerializeField] Image _portrait;
        [SerializeField] Material _spineMaterial;
        internal const float SelectionDelay = .15f;

        SOPawFriend _requested, _shown;
        float _showAt;
        SkeletonGraphic _graphic;
        SkeletonAnimation _animation;
        Bounds _idleBounds;

        public void Select(SOPawFriend friend) {
            if (_requested == friend) return;
            _requested = friend;
            if (_shown == null) Show();
            else _showAt = Time.unscaledTime + SelectionDelay;
        }

        void Update() {
            if (_requested != _shown && Time.unscaledTime >= _showAt) Show();
        }

        void Show() {
            _shown = _requested;
            _portrait.sprite = _shown.BoostIcon;
            _portrait.enabled = true;
            if (_graphic != null) _graphic.gameObject.SetActive(false);
            var prefab = _shown.Win != null ? _shown.Win : _shown.Board;
            var controller = prefab == null ? null : prefab.GetComponentInChildren<MBSpinePlayer>(true)?.Controller;
            var idle = controller?.Find(_shown.Win != null ? "WinIdle" : "Idle");
            var data = controller?.skeletonDataAsset;
            if (idle == null || data == null || data.GetSkeletonData(false)?.FindAnimation(idle.spineAnim) == null) return;

            if (_graphic == null) {
                var components = SkeletonGraphic.NewSkeletonGraphicGameObject(data, transform, _spineMaterial);
                _graphic = components.skeletonRenderer;
                _animation = components.skeletonAnimation;
                _graphic.name = "FriendPreview";
                _graphic.raycastTarget = false;
            } else {
                _graphic.skeletonDataAsset = data;
                _graphic.Initialize(true);
                _animation.Initialize(true);
                _graphic.gameObject.SetActive(true);
            }

            var state = _animation.AnimationState;
            state.SetAnimation(0, idle.spineAnim, true).TimeScale = idle.speed;
            _animation.Update(0f);
            _graphic.LateUpdate();
            _idleBounds = default;
            if (!_graphic.GetMeshBoundsMultipleRenderers(ref _idleBounds) &&
                !_graphic.GetMeshBoundsSingleRenderer(ref _idleBounds)) {
                _graphic.gameObject.SetActive(false);
                return;
            }
            Fit();
            _portrait.enabled = false;
            var entrance = _shown.Win != null ? controller.Find("WinIn") : null;
            if (entrance != null && data.GetSkeletonData(false).FindAnimation(entrance.spineAnim) != null) {
                state.SetAnimation(0, entrance.spineAnim, false).TimeScale = entrance.speed;
                state.AddAnimation(0, idle.spineAnim, true, 0f).TimeScale = idle.speed;
            }
        }

        void OnRectTransformDimensionsChange() => Fit();

        void Fit() {
            if (_graphic == null || _idleBounds.size.x <= 0 || _idleBounds.size.y <= 0) return;
            var size = ((RectTransform)transform).rect.size;
            float scale = Mathf.Min(size.x / _idleBounds.size.x, size.y / _idleBounds.size.y);
            _graphic.rectTransform.localScale = Vector3.one * scale;
            _graphic.rectTransform.anchoredPosition = -(Vector2)_idleBounds.center * scale;
        }
    }
}
