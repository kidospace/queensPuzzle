using Common;
using System;
using UnityEngine;
using UnityEngine.Diagnostics;
using UnityEngine.EventSystems;

namespace qp {
    /// <summary>
    /// Runtime debug panel — IMGUI, so it needs no prefab or scene presence and works in any
    /// scene, on device too. Opened from the settings popup by the switch code once
    /// AppData.DebugMode is on (see MBSettingsPopup). Add a button = add one line in OnGUI.
    /// </summary>
    public class MBDebugWin : MonoBehaviour {

        static MBDebugWin _instance;

        Vector2 _scroll;
        string _levelInput = "";
        string _streakInput = "";
        EventSystem _blockedEventSystem;   // the EventSystem we disabled while we're up

        public static void Open() {
            if (_instance == null) _instance = new GameObject("$DebugWin").AddComponent<MBDebugWin>();
        }

        /// <summary>The short side this panel's sizes were picked against. A screen twice as wide
        /// gets widgets twice as big, so it fills the same share of it everywhere.</summary>
        const float ReferenceShortSide = 480f;

        /// <summary>
        /// Scale from the RESOLUTION, not from Screen.dpi.
        ///
        /// dpi lies: the editor reports the monitor's (around 96, so the panel came out unusably
        /// small against a phone-shaped Game view), and plenty of Android devices report 0 or a
        /// made-up number. The short side is always true, and it is what decides how much room
        /// there is anyway.
        ///
        /// Read every frame because the Game view resizes and a device rotates.
        /// </summary>
        static float Scale =>
            Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / ReferenceShortSide);

        string _scoreInput = "", _placeInput = "", _minutesInput = "";

        /// <summary>
        /// Everything here writes the SERVER's state and then syncs, because the client's copy is
        /// replaced by whatever the server says — setting a score on this side would be undone a
        /// moment later, which is exactly what a score should do.
        ///
        /// The whole panel disappears against a backend that offers no debug hooks, instead of
        /// showing buttons that quietly do nothing.
        /// </summary>
        void TournamentPanel() {
            // Outside the backend check: pulling the network is the device's business, not the
            // tournament's, and it is worth having whatever is behind this window. Not on a release
            // build: ForceOffline does nothing there, and a device tests with a real network drop.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GUILayout.BeginHorizontal();
            GUILayout.Label(InternetConnection.ForceOffline ? "OFFLINE (forced)" : "online",
                            GUILayout.Width(160));
            if (Button(InternetConnection.ForceOffline ? "Go online" : "Go OFFLINE"))
                InternetConnection.ForceOffline = !InternetConnection.ForceOffline;
            GUILayout.EndHorizontal();
#endif

            var dbg = TournamentManager.Debug;
            if (dbg == null) { GUILayout.Label("Tournament — this backend has no debug hooks"); return; }

            GUILayout.Label($"Tournament ({TournamentManager.Status}, {TournamentManager.TimeLeftText} left, " +
                            $"score {TournamentManager.MyScoreWithPending}, place {TournamentManager.MyIndexWithPending + 1})");

            // Which name pools the rivals are drawn from, and how much of the table should look
            // like players who renamed themselves. Both are decided when a group is built, so a
            // change here shows up on Restart and not before.
            var tcfg = TournamentConfig.Instance;
            string country = Country.Code;
            GUILayout.Label($"Names: country {(string.IsNullOrEmpty(country) ? "UNKNOWN (global pool)" : country)}, " +
                            $"real {(tcfg != null ? tcfg.RealNameShare(AppData.LevelIdx.Value + 1) : 0f):P0} " +
                            $"— Restart to rebuild the group");

            GUILayout.BeginHorizontal();
            if (Button("+1h")) Do(() => dbg.SkipTime(TimeSpan.FromHours(1)));
            if (Button("+6h")) Do(() => dbg.SkipTime(TimeSpan.FromHours(6)));
            if (Button("+24h")) Do(() => dbg.SkipTime(TimeSpan.FromHours(24)));
            GUILayout.EndHorizontal();

            // Minutes as well as hours, because the states near the end of the window are minutes
            // wide: "ending soon" is the last TournamentConfig.endingSoonMinutes, which the hour
            // buttons step straight over.
            GUILayout.BeginHorizontal();
            _minutesInput = GUILayout.TextField(_minutesInput, GUILayout.Height(44), GUILayout.Width(120));
            if (Button("Skip minutes") && int.TryParse(_minutesInput, out int minutes))
                Do(() => dbg.SkipTime(TimeSpan.FromMinutes(minutes)));
            if (Button($"To last {TournamentConfig.Instance?.endingSoonMinutes ?? 60}m"))
                Do(() => dbg.SkipTime(TournamentManager.TimeLeft - TournamentConfig.Instance.EndingSoonTime
                                      + TimeSpan.FromMinutes(1)));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _scoreInput = GUILayout.TextField(_scoreInput, GUILayout.Height(44), GUILayout.Width(120));
            if (Button("Set score") && int.TryParse(_scoreInput, out int score)) Do(() => dbg.SetScore(score));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _placeInput = GUILayout.TextField(_placeInput, GUILayout.Height(44), GUILayout.Width(120));
            if (Button("Finish in place") && int.TryParse(_placeInput, out int place)) Do(() => dbg.SetFinalPlace(place));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (Button("End now")) Do(dbg.EndNow);
            if (Button("Restart")) Do(dbg.Restart);
            if (Button("CLEAR all")) Do(dbg.Clear);
            GUILayout.EndHorizontal();
        }

        // What the next debug gift holds: its box, how many of each boost, and which skins.
        EGiftBox _giftBox = EGiftBox.Tournament1;
        readonly int[] _giftBoosts = new int[Enum.GetValues(typeof(EBoostType)).Length];
        readonly System.Collections.Generic.HashSet<string> _giftSkins = new System.Collections.Generic.HashSet<string>();
        readonly System.Collections.Generic.HashSet<string> _giftFriends = new System.Collections.Generic.HashSet<string>();   // dog ids
        string _giftSlotOpen = "";

        /// <summary>
        /// Build a gift by hand out of everything a gift can hold, and open it. Places and streak
        /// weeks have their own debug where they belong; this is the list itself: every boost with
        /// an amount, and every skin that has to be earned, one by one.
        ///
        /// What is picked is GIVEN for real (boosts added, skins put in the collection and marked
        /// new) and shown in the gift popup. The window closes first - it blocks every tap under
        /// it, and a gift needs one.
        /// </summary>
        void _giftsPanel() {
            GUILayout.Label("Gift - pick what is in it");

            if (Button($"Box: {_giftBox}  (tap to change)")) {
                var all = (EGiftBox[])Enum.GetValues(typeof(EGiftBox));
                _giftBox = all[(Array.IndexOf(all, _giftBox) + 1) % all.Length];
            }

            foreach (EBoostType type in Enum.GetValues(typeof(EBoostType))) {
                int i = (int)type;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{type}: {_giftBoosts[i]}", GUILayout.Width(160), GUILayout.Height(44));
                if (Button("-") && _giftBoosts[i] > 0) _giftBoosts[i]--;
                if (Button("+")) _giftBoosts[i]++;
                GUILayout.EndHorizontal();
            }

            // Skins: the slots that have something to earn, each opening to its items.
            var catalog = SkinCatalog.Instance;
            if (catalog != null) foreach (var slot in catalog.slots) {
                int earnable = 0, picked = 0;
                foreach (var item in slot.items) if (!item.free) { earnable++; if (_giftSkins.Contains(slot.id + "/" + item.id)) picked++; }
                if (earnable == 0) continue;

                bool open = _giftSlotOpen == slot.id;
                if (Button($"{(open ? "v" : ">")} {slot.id}: {picked} of {earnable} picked")) _giftSlotOpen = open ? "" : slot.id;
                if (!open) continue;
                foreach (var item in slot.items) {
                    if (item.free) continue;
                    string key = slot.id + "/" + item.id;
                    bool on = _giftSkins.Contains(key);
                    string has = ProfileManager.Owns(slot.id, item.id) ? "  (has it)" : "";
                    if (Button($"   {(on ? "[x]" : "[  ]")} {item.id}{has}")) { if (on) _giftSkins.Remove(key); else _giftSkins.Add(key); }
                }
            }

            // Paw Friends: any dog, owned or not — a gift can always hand one over.
            var friends = SOPawFriends.Instance != null ? SOPawFriends.Instance.All : null;
            if (friends != null && friends.Length > 0) {
                bool open = _giftSlotOpen == "$friends";
                if (Button($"{(open ? "v" : ">")} new friend: {_giftFriends.Count} of {friends.Length} picked")) _giftSlotOpen = open ? "" : "$friends";
                if (open) foreach (var f in friends) {
                    if (f.Character == null) continue;
                    string id = f.Character.Id;
                    bool on = _giftFriends.Contains(id);
                    if (Button($"   {(on ? "[x]" : "[  ]")} {id}  (at {f.UnlockAt})")) { if (on) _giftFriends.Remove(id); else _giftFriends.Add(id); }
                }
            }

            int count = _giftSkins.Count + _giftFriends.Count;
            foreach (int n in _giftBoosts) if (n > 0) count++;
            GUILayout.BeginHorizontal();
            if (Button($"OPEN GIFT ({count})") && count > 0) _openGift(_giftBox, _giveDebugGift());
            if (Button("Clear")) { Array.Clear(_giftBoosts, 0, _giftBoosts.Length); _giftSkins.Clear(); _giftFriends.Clear(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (Button("Skins: give ALL")) _ownAllSkins(true);
            if (Button("Skins: take all back")) _ownAllSkins(false);
            GUILayout.EndHorizontal();
        }

        // Give what was picked and return it as the gift popup wants it.
        System.Collections.Generic.List<IReward> _giveDebugGift() {
            var given = new System.Collections.Generic.List<IReward>();
            for (int i = 0; i < _giftBoosts.Length; i++)
                if (_giftBoosts[i] > 0) given.Add(GiftsManager.Grant(new BoostReward { type = (EBoostType)i, amount = _giftBoosts[i] }));
            foreach (string key in _giftSkins) {
                int cut = key.IndexOf('/');
                var skin = ProfileManager.Give(key.Substring(0, cut), key.Substring(cut + 1));
                if (skin != null) given.Add(new SkinReward { slot = skin.slot, item = skin.item });
            }
            if (SOPawFriends.Instance != null)
                foreach (var f in SOPawFriends.Instance.All)
                    if (f.Character != null && _giftFriends.Contains(f.Character.Id))
                        given.Add(GiftsManager.Grant(new FriendReward { friend = f.Character }));
            return given;
        }

        void _openGift(EGiftBox box, System.Collections.Generic.List<IReward> given) {
            var popup = FindAnyObjectByType<MBGiftPopup>(FindObjectsInactive.Include);
            if (popup == null) { Debug.LogError("[Debug] no MBGiftPopup in this scene"); return; }
            Debug.Log($"[Debug] gift {box}: {given.Count} reward(s) given");
            Close();
            // The popup is shown on the next frame: this window is still holding the EventSystem
            // off until it is gone, and the gift would open deaf.
            popup.gameObject.SetActive(true);
            popup.StartCoroutine(_showNextFrame(popup, box, given));
        }

        static System.Collections.IEnumerator _showNextFrame(MBGiftPopup popup, EGiftBox box, System.Collections.Generic.List<IReward> given) {
            yield return null;
            GiftsManager.ShowGift(popup, box, given);
        }

        // Every item that has to be earned: all given, or all taken back (free ones are everyone's).
        static void _ownAllSkins(bool own) {
            var catalog = SkinCatalog.Instance;
            if (catalog == null) return;
            foreach (var slot in catalog.slots)
                foreach (var item in slot.items)
                    if (!item.free) ProfileManager.SetOwned(slot.id, item.id, own);
        }

        string _skipHours = "", _skipMinutes = "", _skipSeconds = "";

        /// <summary>A saved offset comes back on every run, until debug mode is exited.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void _applySavedTimeOffset() {
            if (AppData.DebugMode.Value)
                MBServerTimeManagerV2.DebugOffset = TimeSpan.FromSeconds(AppData.DebugTimeOffsetSec.Value);
        }

        /// <summary>
        /// Moves server time forward for everything that reads it — streak, daily challenge and
        /// tournament together, the way a real day passing would. Anything saved during the jump
        /// stays in the "future" after Reset: Set streak, DC reset today and Restart clear it.
        /// </summary>
        void _timePanel() {
            var offset = MBServerTimeManagerV2.DebugOffset;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Time offset: +{offset.Days}d {offset:hh\\:mm\\:ss}", GUILayout.Width(220));
            if (Button("Reset")) _setTimeOffset(TimeSpan.Zero);
            GUILayout.EndHorizontal();

            _dayRow("Streak day", DailyStreakManager.TimeLeftToday);
            _dayRow("DC day", DailyChallengeManager.TimeLeft);

            GUILayout.BeginHorizontal();
            _skipHours = GUILayout.TextField(_skipHours, GUILayout.Height(44), GUILayout.Width(60));
            GUILayout.Label("h", GUILayout.Width(16));
            _skipMinutes = GUILayout.TextField(_skipMinutes, GUILayout.Height(44), GUILayout.Width(60));
            GUILayout.Label("m", GUILayout.Width(16));
            _skipSeconds = GUILayout.TextField(_skipSeconds, GUILayout.Height(44), GUILayout.Width(60));
            GUILayout.Label("s", GUILayout.Width(16));
            if (Button("Skip"))
                _setTimeOffset(offset + new TimeSpan(_skipPart(_skipHours), _skipPart(_skipMinutes), _skipPart(_skipSeconds)));
            GUILayout.EndHorizontal();
        }

        // One day's countdown, and a jump to 30 seconds before it turns. Inside the last 30 seconds
        // the jump goes to the same moment of the next day, because time never moves back here.
        static void _dayRow(string name, TimeSpan left) {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{name} in {left:hh\\:mm\\:ss}", GUILayout.Width(220));
            if (Button("in 30s")) {
                var skip = left - TimeSpan.FromSeconds(30);
                if (skip < TimeSpan.Zero) skip += TimeSpan.FromDays(1);
                _setTimeOffset(MBServerTimeManagerV2.DebugOffset + skip);
            }
            GUILayout.EndHorizontal();
        }

        static void _setTimeOffset(TimeSpan offset) {
            AppData.DebugTimeOffsetSec.Value = (int)offset.TotalSeconds;
            MBServerTimeManagerV2.DebugOffset = TimeSpan.FromSeconds(AppData.DebugTimeOffsetSec.Value);
        }

        static int _skipPart(string text) => int.TryParse(text, out int n) ? Mathf.Max(0, n) : 0;

        /// <summary>Change the server, then sync — nothing shows up until the client asks.</summary>
        static void Do(Action change) {
            change();
            _ = TournamentManager.Sync();
        }

        void Close() => Destroy(gameObject);

        /// <summary>Escape closes it — and on Android that is the back button, which is the one
        /// thing a player reaches for when a panel is in the way. Handled here rather than with
        /// the other shortcuts because this object only exists while the panel is up, so there
        /// is nothing to ask and nothing to guard.</summary>
        void Update() {
            // the Input System maps Android's back button to Escape
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }
        void OnDestroy() { if (_instance == this) _instance = null; }

        // Everything under the panel is blocked while it's up: uGUI via the EventSystem
        // (IMGUI doesn't go through it, so we stay clickable), the GP board via InputLocks.
        // What build this is — read once from build-info.json (Build Center writes it into every build).
        static string _buildText = "build: …";

        void OnEnable() {
            BuildInfo.Load(info => _buildText = info == null
                ? $"build: {Application.version} (no build info — Editor)"
                : $"build: {info.versionName} ({info.versionCode}) {info.mode} | commit {info.CommitShort} | {info.branch} | {info.builtAt}");
            if (MBGameplay.instance != null) MBGameplay.instance.InputLocks++;
            _blockedEventSystem = EventSystem.current;
            if (_blockedEventSystem != null) _blockedEventSystem.enabled = false;
        }

        void OnDisable() {
            if (MBGameplay.instance != null) MBGameplay.instance.InputLocks--;
            if (_blockedEventSystem != null) { _blockedEventSystem.enabled = true; _blockedEventSystem = null; }
        }

        void OnGUI() {
            float scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;

            // a dark sheet over the whole game, so the window reads clearly
            var tint = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.92f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = tint;

            GUILayout.BeginArea(new Rect(10, 10, w - 20, h - 20), GUI.skin.box);
            // Close up here as well, outside the scroll: the one at the bottom is a long way down.
            GUILayout.BeginHorizontal();
            GUILayout.Label($"DEBUG | level {AppData.LevelIdx + 1}/{LevelLoader.LevelCount} {LevelLoader.CampaignLevelSetId} | attempts {AppData.LevelAttempts.Value} | bones lost {AppData.LastPlayData.bonesLost} | firebase {FirebaseState()}");
            if (GUILayout.Button("Close", GUILayout.Height(44), GUILayout.Width(100))) Close();
            GUILayout.EndHorizontal();
            GUILayout.Label(_buildText);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label($"Firebase events: {(Analytics.EventsOn ? "ON" : "OFF — debug mode")}");
            if (Button(Analytics.EventsOn ? "Stop sending events" : "SEND EVENTS anyway"))
                Analytics.ForceEvents = !Analytics.ForceEvents;

            GUILayout.Space(16);
            GUILayout.Label("Crashlytics");
            if (Button("Send non-fatal exception")) CDebug.LogError(new Exception("MBDebugWin: non-fatal test"));
            if (Button("CRASH NOW (native)")) Utils.ForceCrash(ForcedCrashCategory.AccessViolation);

            GUILayout.Space(16);
            GUILayout.Label("Boosters");
            foreach (var boost in AppData.Boosts)
                if (Button($"+5 {boost.Key} (now {boost.Value.Value})")) boost.Value.Value += 5;

            GUILayout.Space(16);
            GUILayout.Label("Level");
            if (Button("Level +1")) JumpLevel(+1);
            if (Button("Level -1")) JumpLevel(-1);
            GUILayout.BeginHorizontal();
            _levelInput = GUILayout.TextField(_levelInput, GUILayout.Height(44), GUILayout.Width(120));
            if (Button($"Set level (1-{LevelLoader.LevelCount})") && int.TryParse(_levelInput, out int lvl))
                AppData.LevelIdx.Value = Mathf.Clamp(lvl - 1, 0, Mathf.Max(0, LevelLoader.LevelCount - 1));
            GUILayout.EndHorizontal();
            if (Button("Clear saved board")) AppData.LastPlayData.Invalidate();
            if (Button("Restore bones")) { AppData.LastPlayData.bonesLost = 0; AppData.LastPlayData.Save(); }

            // the board rebuilds its dogs on every new board; the win/lose popups pick theirs once
            // per scene load
            GUILayout.Space(16);
            GUILayout.Label("Character (board: next board · win/lose: next scene load)");
            var selected = SOPawFriends.Selected;
            foreach (var f in SOPawFriends.Instance.All)
                if (f.Character is var ch && ch != null && Button($"{(ch == selected ? "[x]" : "[  ]")} {ch.Id}")) AppData.CharacterId.Value = ch.Id;

            GUILayout.Space(16);
            string abGroup = ABTest.Group(LevelLoader.LevelsTest);
            GUILayout.Label($"A/B {LevelLoader.LevelsTest}: {abGroup ?? "not in the test"} · playing {LevelLoader.CampaignLevelSetId}");
            if (Button($"FORCE {(abGroup == "levels_ab" ? "levels" : "levels_ab")}")) {
                ABTest.Force(LevelLoader.LevelsTest, abGroup == "levels_ab" ? "levels" : "levels_ab");
                LevelLoader.ReloadPack();
            }

            GUILayout.Space(16);
            _timePanel();

            GUILayout.Space(16);
            GUILayout.Label($"Daily Streak (now {DailyStreakManager.Streak}, {DailyStreakManager.Status})");
            GUILayout.BeginHorizontal();
            if (Button("Streak -1")) DailyStreakManager.DebugSetStreak(DailyStreakManager.Streak - 1);
            if (Button("Streak +1")) DailyStreakManager.DebugSetStreak(DailyStreakManager.Streak + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            _streakInput = GUILayout.TextField(_streakInput, GUILayout.Height(44), GUILayout.Width(120));
            if (Button("Set streak") && int.TryParse(_streakInput, out int streak)) DailyStreakManager.DebugSetStreak(streak);
            GUILayout.EndHorizontal();
            if (Button("Last win = yesterday (win to ++)")) DailyStreakManager.DebugSetLastWinYesterday();
            // Back after missing one day: the lobby card turns Broken, the next win offers the video.
            if (Button($"Missed 1 day (repairable{(DailyStreakManager.CanRepair ? $": {DailyStreakManager.LostStreak}" : "")})"))
                DailyStreakManager.DebugMakeRepairable();
            if (Button("Simulate win (streak++ & grant reward)")) {
                DailyStreakManager.DebugSetLastWinYesterday();
                var r = DailyStreakManager.RegisterWin();
                Debug.Log($"[Debug] streak now {r.streak}, reward: {(r.reward != null ? $"{r.reward.type} {r.reward.Label}" : "none")}");
            }

            GUILayout.Space(16);
            var dc = DailyChallengeManager.State;
            GUILayout.Label($"Daily Challenge ({DailyChallengeManager.Status}, day {dc.dayIndex}, tier {dc.tier}, solved {dc.solved}, boards {DailyChallengeManager.BoardsSolved})");
            if (Button("DC: reset today (playable)")) DailyChallengeManager.DebugResetToday();
            if (Button("DC: mark solved today")) DailyChallengeManager.DebugMarkSolvedToday();

            GUILayout.Space(16);
            _giftsPanel();

            GUILayout.Space(16);
            TournamentPanel();

            GUILayout.Space(16);
            GUILayout.Label("Ads (AppLovin MAX)");
            if (Button("Mediation Debugger")) MaxSdk.ShowMediationDebugger();
            if (Button($"Show Rewarded  (ready: {Ads.IsRewardedReady})"))
                Ads.ShowRewarded("debug", earned =>Debug.Log($"[Debug] rewarded closed — earned: {earned}"));
            if (Button($"Show Interstitial  (ready: {Ads.IsInterstitialReady})"))
                Ads.ShowInterstitial("debug", () =>Debug.Log("[Debug] interstitial closed"));
            if (Button($"Banner: {(Ads.BannerVisible ? "HIDE" : "SHOW")}")) {
                if (Ads.BannerVisible) Ads.HideBanner(); else Ads.ShowBanner();
            }

            GUILayout.Space(16);
            GUILayout.Label("Overlays");
            if (Button($"FPS overlay: {(AppData.ShowFps.Value ? "ON" : "OFF")}")) MBFpsOverlay.Toggle();
            if (Button($"Reaction FX loop (TEMP): {(MBReactionFpsTest.Running ? "ON" : "OFF")}")) MBReactionFpsTest.Toggle();

#if NOTIFICATION_INSTALLER
            GUILayout.Space(16);
            GUILayout.Label("Notifications");
            if (Button("Fire test notification")) NotificationManager.FireTestNotification();
            if (Button($"Fast mode (every X s): {(NotificationManager.DebugFastMode ? "ON" : "OFF")}"))
                NotificationManager.DebugFastMode = !NotificationManager.DebugFastMode;
            GUILayout.Label("Fast mode ON, then press HOME → the whole schedule fires every few seconds.");
#endif

            GUILayout.Space(16);
            if (Button("EXIT DEBUG MODE")) { _setTimeOffset(TimeSpan.Zero); AppData.DebugMode.Value = false; Close(); }
            if (Button("Close")) Close();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // A jump only moves the pointer — the stale saved attempt is ignored anyway because
        // LastPlayData.forLevelIdx no longer matches.
        static void JumpLevel(int delta) =>
            AppData.LevelIdx.Value = Mathf.Clamp(AppData.LevelIdx.Value + delta, 0, Mathf.Max(0, LevelLoader.LevelCount - 1));

        static bool Button(string label) => GUILayout.Button(label, GUILayout.Height(44));

        static string FirebaseState() {
#if !IGNORE_FIREBASE
            return FirebaseBootstrap.FBAvailable ? "ready" : "NOT READY";
#else
            return "ignored (define)";
#endif
        }
    }
}
