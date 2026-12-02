using Common;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace qp {
    public class MBBoostButton : MonoBehaviour {

        // Freezes every boost counter's display while set — the value still changes underneath.
        // Raised on a win that granted a streak reward so the count doesn't jump silently; the
        // reward popup lowers it on reveal, and Awake clears it so it never sticks between games.
        public static bool SuppressUpdate;

        public EBoostType BoostType;

        // Set by MBGameplay: runs this boost's effect, returns true if it actually consumed one.
        public System.Func<bool> UseAction;

        private TMP_Text _amountText;
        private int _lastAmount = int.MinValue;
        private bool _lastVideoReady;
        private bool _lastOffline;

        Button _btn = null;
        private Transform _amount;
        private Transform _videoLoading;
        private Transform _showVideo;
        private Transform _offline;

        public Button GetButton() {

            if (_btn == null) {
                _btn = GetComponent<Button>();
            }

            return _btn;
        }

        internal void SetInteractable(bool on) {
            GetButton().interactable = on;
        }

        private void Awake() {

            SuppressUpdate = false;   // fresh game — never inherit a freeze from a previous session

            _amount = transform.RecursiveFindChild("$Amount");
            _videoLoading = transform.RecursiveFindChild("$VideoLoading");
            _showVideo = transform.RecursiveFindChild("$ShowVideo");
            _offline = transform.RecursiveFindChild("$Offline");

            _amountText = _amount.RecursiveFindChild<TMPro.TMP_Text>("$AmountText");

            // the Queen boost is the selected dog (SOPawFriend.BoostIcon); a new selection takes
            // effect on the next scene load
            if (BoostType == EBoostType.QUEEN) {
                var icon = transform.RecursiveFindChild<Image>("$Icon");
                var dog = SOPawFriends.Selected;
                if (icon != null && dog != null && dog.BoostIcon != null) icon.sprite = dog.BoostIcon;
            }

            // interactable=false only blocks clicks — no gray-out (disabled looks like normal)
            var colors = GetButton().colors;
            colors.disabledColor = colors.normalColor;
            GetButton().colors = colors;

            GetButton().onClick.AddListener(OnClick);
        }

        // Have a boost → spend it (decrement only if the effect actually ran). No boost → watch a
        // rewarded ad, then grant BoosterAddedAfterRewarded. Reuses Ads.WatchToEarn.
        void OnClick() {
            var boost = AppData.Boosts[BoostType];
            if (boost.Value > 0) {
                if (UseAction != null && UseAction()) boost.Value--;
            } else {
                if (_offline.gameObject.activeSelf) return;   // offline — not clickable
                // Invariant: a culture-aware ToLower turns "HINT" into "hınt" on Turkish devices.
                string name = BoostType.ToString().ToLowerInvariant();
                Ads.WatchToEarn("boost_" + name, () => {
                    boost.Value += GameConfig.BoosterAddedAfterRewarded;
                    Analytics.BoostEarned(name);
                });
            }
        }

        private void Update() {
            if (SuppressUpdate) return;   // hold the display; a granted streak reward reveals via its popup
            int amount = AppData.Boosts[BoostType].Value;
            bool videoReady = Ads.IsRewardedReady;
            bool offline = InternetConnection.Instance != null && !InternetConnection.Instance.HasInternet;
            if (amount == _lastAmount && videoReady == _lastVideoReady && offline == _lastOffline) return;
            _lastAmount = amount;
            _lastVideoReady = videoReady;
            _lastOffline = offline;

            if (amount > 0) _amountText.text = amount.ToString();

            // has boost → $Amount; no boost → $ShowVideo (ad ready), else $Offline, else $VideoLoading
            bool has = amount > 0;
            _amount.gameObject.SetActive(has);
            _showVideo.gameObject.SetActive(!has && videoReady);
            _offline.gameObject.SetActive(!has && !videoReady && offline);
            _videoLoading.gameObject.SetActive(!has && !videoReady && !offline);
        }
    }
}

