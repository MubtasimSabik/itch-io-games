using System.Collections.Generic;
using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Every enemy's tuning in one table (developer request 2026-12-02: tuning the grunts meant clicking between a
    /// dozen assets). Rows are grouped by mech (Stan, Mike, George, Leela), stage 1 → 3 grunts then the boss, so the
    /// lesser versions sit right above the tougher ones. The key numbers are edited in place (with undo), each attack's
    /// weight, damage and range included (damage lives on the attack's AttackData). A value that is LOWER than the
    /// same mech's previous stage is tinted orange, so a broken difficulty curve stands out. Click a name to select
    /// the asset for everything else.
    /// </summary>
    public class EnemyTuningOverview : EditorWindow
    {
        private enum Filter { All, Grunts, Bosses }

        private static readonly string[] Mechs = { "Stan", "Mike", "George", "Leela" };
        private static readonly (string field, string label, float width, bool higherIsTougher)[] Columns =
        {
            ("maxHealth", "HP", 46, true),
            ("moveSpeed", "Speed", 44, true),
            ("chaseSpeedMultiplier", "Chase×", 48, true),
            ("attackCooldown", "Cooldown", 58, false),
            ("minWindup", "Windup", 50, false),
            ("reactiveGuardChance", "Guard", 46, true),
            ("reactiveParryShare", "Parry", 44, true),
            ("poise", "Poise", 40, true),
            ("armorTime", "Armor", 44, true),
            ("staggerTime", "Stagger", 50, false),
            ("sightRange", "Sight", 42, true),
            ("healthPackDropChance", "Pack%", 44, false),
        };

        private Filter filter;
        private Vector2 scroll;
        private readonly List<Row> rows = new List<Row>();

        private class Row
        {
            public EnemyTuning tuning;
            public SerializedObject so;
            public string mech;
            public int stage; // 1..3 grunt, 9 boss, 10 other
            public string label;
        }

        [MenuItem("NRB/Tuning/Enemy Overview")]
        public static void Open()
        {
            var window = GetWindow<EnemyTuningOverview>("Enemy Overview");
            window.minSize = new Vector2(900, 300);
            window.Reload();
        }

        private void OnEnable() => Reload();
        private void OnProjectChange() => Reload();

        private void Reload()
        {
            rows.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyTuning"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>(path);
                if (tuning == null) continue;
                string name = tuning.name;
                string mech = "Other";
                foreach (var m in Mechs)
                    if (name.Contains(m)) { mech = m; break; }
                int stage = 10;
                if (name.StartsWith("Boss_")) stage = 9;
                else
                    for (int s = 1; s <= 3; s++)
                        if (name.Contains("Stage " + s)) stage = s;
                string label = stage == 9 ? "Boss" : stage <= 3 ? "Grunt " + stage : name;
                rows.Add(new Row { tuning = tuning, so = new SerializedObject(tuning), mech = mech, stage = stage, label = label });
            }
            rows.Sort((a, b) =>
            {
                int ma = System.Array.IndexOf(Mechs, a.mech), mb = System.Array.IndexOf(Mechs, b.mech);
                if (ma < 0) ma = 99;
                if (mb < 0) mb = 99;
                return ma != mb ? ma.CompareTo(mb) : a.stage.CompareTo(b.stage);
            });
            Repaint();
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                filter = (Filter)GUILayout.Toolbar((int)filter, new[] { "All", "Grunts", "Bosses" }, EditorStyles.toolbarButton, GUILayout.Width(220));
                GUILayout.FlexibleSpace();
                GUILayout.Label("Orange = lower than the same mech's previous stage", EditorStyles.miniLabel);
                if (GUILayout.Button("Reload", EditorStyles.toolbarButton, GUILayout.Width(60))) Reload();
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawHeader();
            string lastMech = null;
            Row previous = null;
            foreach (var row in rows)
            {
                if (filter == Filter.Grunts && row.stage > 3) continue;
                if (filter == Filter.Bosses && row.stage != 9) continue;
                if (row.mech != lastMech)
                {
                    GUILayout.Space(6);
                    EditorGUILayout.LabelField(row.mech, EditorStyles.boldLabel);
                    lastMech = row.mech;
                    previous = null;
                }
                // Compare grunts with the previous grunt stage of the same mech (bosses stand apart).
                DrawRow(row, row.stage <= 3 ? previous : null);
                if (row.stage <= 3) previous = row;
            }
            EditorGUILayout.EndScrollView();
        }

        private static void DrawHeader()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("", GUILayout.Width(150));
                foreach (var c in Columns) GUILayout.Label(c.label, EditorStyles.miniBoldLabel, GUILayout.Width(c.width));
                GUILayout.Label("Jump", EditorStyles.miniBoldLabel, GUILayout.Width(36));
                GUILayout.Label("Attacks (weight · damage · range)", EditorStyles.miniBoldLabel);
            }
        }

        private static void DrawRow(Row row, Row previous)
        {
            row.so.Update();
            previous?.so.Update();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(row.label, EditorStyles.linkLabel, GUILayout.Width(150)))
                {
                    Selection.activeObject = row.tuning;
                    EditorGUIUtility.PingObject(row.tuning);
                }

                foreach (var c in Columns)
                {
                    var prop = row.so.FindProperty(c.field);
                    if (prop == null) { GUILayout.Label("-", GUILayout.Width(c.width)); continue; }
                    float value = prop.propertyType == SerializedPropertyType.Integer ? prop.intValue : prop.floatValue;
                    bool weaker = false;
                    var prevProp = previous?.so.FindProperty(c.field);
                    if (prevProp != null)
                    {
                        float prev = prevProp.propertyType == SerializedPropertyType.Integer ? prevProp.intValue : prevProp.floatValue;
                        weaker = c.higherIsTougher ? value < prev - 0.0001f : value > prev + 0.0001f;
                    }
                    var old = GUI.backgroundColor;
                    if (weaker) GUI.backgroundColor = new Color(1f, 0.6f, 0.2f);
                    if (prop.propertyType == SerializedPropertyType.Integer)
                        prop.intValue = EditorGUILayout.IntField(prop.intValue, GUILayout.Width(c.width));
                    else
                        prop.floatValue = EditorGUILayout.FloatField((float)System.Math.Round(prop.floatValue, 3), GUILayout.Width(c.width));
                    GUI.backgroundColor = old;
                }

                var jump = row.so.FindProperty("canJump");
                if (jump != null) jump.boolValue = EditorGUILayout.Toggle(jump.boolValue, GUILayout.Width(36));

                DrawAttacks(row, previous);
                GUILayout.FlexibleSpace();
            }
            if (row.so.hasModifiedProperties)
            {
                Undo.RecordObject(row.tuning, "Enemy tuning");
                row.so.ApplyModifiedProperties();
            }
        }

        private static void DrawAttacks(Row row, Row previous)
        {
            var attacks = row.so.FindProperty("attacks");
            if (attacks == null) return;
            for (int i = 0; i < attacks.arraySize; i++)
            {
                var option = attacks.GetArrayElementAtIndex(i);
                string move = option.FindPropertyRelative("name").stringValue;
                GUILayout.Label(move, EditorStyles.miniLabel, GUILayout.Width(40));
                var weight = option.FindPropertyRelative("weight");
                weight.floatValue = EditorGUILayout.FloatField((float)System.Math.Round(weight.floatValue, 2), GUILayout.Width(34));

                var data = option.FindPropertyRelative("attack").objectReferenceValue as AttackData;
                if (data != null)
                {
                    var dataSo = new SerializedObject(data);
                    var damage = dataSo.FindProperty("damage");
                    bool weaker = PreviousDamage(previous, move, out float prevDamage) && damage.floatValue < prevDamage - 0.0001f;
                    var old = GUI.backgroundColor;
                    if (weaker) GUI.backgroundColor = new Color(1f, 0.6f, 0.2f);
                    float newDamage = EditorGUILayout.FloatField(damage.floatValue, GUILayout.Width(34));
                    GUI.backgroundColor = old;
                    if (!Mathf.Approximately(newDamage, damage.floatValue))
                    {
                        Undo.RecordObject(data, "Attack damage");
                        damage.floatValue = newDamage;
                        dataSo.ApplyModifiedProperties();
                    }
                }
                else GUILayout.Label("-", GUILayout.Width(34));

                var range = option.FindPropertyRelative("range");
                range.floatValue = EditorGUILayout.FloatField((float)System.Math.Round(range.floatValue, 2), GUILayout.Width(34));
                GUILayout.Space(10);
            }
        }

        private static bool PreviousDamage(Row previous, string move, out float damage)
        {
            damage = 0f;
            var attacks = previous?.so.FindProperty("attacks");
            if (attacks == null) return false;
            for (int i = 0; i < attacks.arraySize; i++)
            {
                var option = attacks.GetArrayElementAtIndex(i);
                if (option.FindPropertyRelative("name").stringValue != move) continue;
                var data = option.FindPropertyRelative("attack").objectReferenceValue as AttackData;
                if (data == null) return false;
                damage = data.Damage;
                return true;
            }
            return false;
        }
    }
}
