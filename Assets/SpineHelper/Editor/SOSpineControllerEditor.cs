using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace qp {
    /// <summary>
    /// Controller inspector, twin of SOFlipbookControllerEditor: 'default' and every 'next' are
    /// picked from the EXISTING states (dropdown, no free typing). 'Play' picks Once / Loop forever /
    /// Loop, then next and shows only that mode's fields. 'spineAnim' draws with Spine's own
    /// dropdown (fed by skeletonDataAsset).
    /// </summary>
    [CustomEditor(typeof(SOSpineController))]
    public class SOSpineControllerEditor : Editor {

        public override void OnInspectorGUI() {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("skeletonDataAsset"));
            var statesProp = serializedObject.FindProperty("states");

            // the state names that exist right now — the only legal dropdown values
            var names = new List<string>();
            for (int i = 0; i < statesProp.arraySize; i++) {
                string n = statesProp.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                if (!string.IsNullOrEmpty(n)) names.Add(n);
            }

            var defProp = serializedObject.FindProperty("defaultState");
            defProp.stringValue = NamePopup("Default State", defProp.stringValue, names, allowNone: true);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("States", EditorStyles.boldLabel);

            for (int i = 0; i < statesProp.arraySize; i++) {
                var s = statesProp.GetArrayElementAtIndex(i);
                var nameProp = s.FindPropertyRelative("name");

                using (new EditorGUILayout.VerticalScope("box")) {
                    using (new EditorGUILayout.HorizontalScope()) {
                        EditorGUILayout.LabelField(string.IsNullOrEmpty(nameProp.stringValue) ? $"State {i}" : nameProp.stringValue, EditorStyles.boldLabel);
                        if (GUILayout.Button("Remove", GUILayout.Width(70))) {
                            statesProp.DeleteArrayElementAtIndex(i);
                            serializedObject.ApplyModifiedProperties();
                            return;
                        }
                    }
                    EditorGUILayout.PropertyField(nameProp);
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("spineAnim"));
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("speed"));
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("mix"));
                    _drawPlay(s, nameProp.stringValue, names);
                }
            }

            if (GUILayout.Button("+ Add State")) statesProp.arraySize++;
            serializedObject.ApplyModifiedProperties();
        }

        enum PlayMode { Once, Loop, LoopThenNext }
        static readonly string[] PlayModeNames = { "Once", "Loop forever", "Loop, then next" };

        // How the state plays, as one choice instead of loop + next fields that only make sense
        // together. Read from the data (loop, next): a loop with a next is "Loop, then next".
        static void _drawPlay(SerializedProperty s, string self, List<string> names) {
            var loopProp = s.FindPropertyRelative("loop");
            var nextProp = s.FindPropertyRelative("next");
            var nextDelayProp = s.FindPropertyRelative("nextDelay");

            var mode = !loopProp.boolValue ? PlayMode.Once
                     : string.IsNullOrEmpty(nextProp.stringValue) ? PlayMode.Loop : PlayMode.LoopThenNext;
            var picked = (PlayMode)EditorGUILayout.Popup("Play", (int)mode, PlayModeNames);
            if (picked != mode) {
                loopProp.boolValue = picked != PlayMode.Once;
                if (picked == PlayMode.Loop) nextProp.stringValue = "";
                if (picked == PlayMode.LoopThenNext) {
                    if (string.IsNullOrEmpty(nextProp.stringValue))
                        nextProp.stringValue = names.Find(n => n != self) ?? "";
                    if (nextDelayProp.floatValue <= 0f) nextDelayProp.floatValue = 4f;
                }
                mode = picked;
            }

            switch (mode) {
                case PlayMode.Once:
                    nextProp.stringValue = NamePopup("Then", nextProp.stringValue, names, allowNone: true);
                    if (string.IsNullOrEmpty(nextProp.stringValue)) {
                        EditorGUILayout.LabelField(" ", "(none) holds the last pose", EditorStyles.miniLabel);
                    } else {
                        EditorGUILayout.PropertyField(nextDelayProp, new GUIContent("Hold Last Pose (sec)"));
                        EditorGUILayout.PropertyField(s.FindPropertyRelative("nextMix"));
                    }
                    break;

                case PlayMode.Loop:
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("loopDelay"), new GUIContent("Rest Between Loops (sec)"));
                    break;

                case PlayMode.LoopThenNext:
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("loopDelay"), new GUIContent("Rest Between Loops (sec)"));
                    nextDelayProp.floatValue = Mathf.Max(0.1f,
                        EditorGUILayout.FloatField("Loop For (sec)", nextDelayProp.floatValue));
                    nextProp.stringValue = NamePopup("Then", nextProp.stringValue, names, allowNone: false);
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("nextMix"));
                    break;
            }
        }

        // Dropdown over the existing state names; a stale value stays visible as "(missing)".
        static string NamePopup(string label, string current, List<string> names, bool allowNone) {
            var options = new List<string>(names);
            if (allowNone) options.Insert(0, "(none)");
            int idx = options.IndexOf(string.IsNullOrEmpty(current) && allowNone ? "(none)" : current);
            if (idx < 0 && !string.IsNullOrEmpty(current)) { options.Add(current + " (missing)"); idx = options.Count - 1; }
            if (idx < 0) idx = 0;

            int pick = EditorGUILayout.Popup(label, idx, options.ToArray());
            string value = options[pick];
            if (value == "(none)") return "";
            if (value.EndsWith(" (missing)")) return current;   // keep the stale name until a real pick
            return value;
        }
    }
}
