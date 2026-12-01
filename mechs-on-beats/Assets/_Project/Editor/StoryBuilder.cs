using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.Story;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Story plumbing (NRB/Build Story Assets): dialogue speakers (Data/Story/Speakers), the intro conversation
    /// (Data/Story/Dialogue, placeholder lines until the developer's script), the DialogueBox prefab, and the intro
    /// cutscene added to the open Tutorial scene. Assets are created once and never overwritten (text is hand-edited).
    /// </summary>
    public static class StoryBuilder
    {
        private const string SpeakerFolder = "Assets/_Project/Data/Story/Speakers";
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogue";
        private const string PortraitFolder = "Assets/_Project/Art/UI/Portraits/";
        public const string DialogueBoxPrefabPath = "Assets/_Project/Prefabs/DialogueBox.prefab";

        private static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private static readonly Color Plate = new Color(0.06f, 0.05f, 0.14f, 1f);

        [MenuItem("NRB/Build Story Assets")]
        public static void BuildAll()
        {
            var player = Speaker("Player", "ZE", "Portrait_Player", true, "#00F0FF");
            var flying = Speaker("FlyingBot", "MACKIE", "Portrait_FlyingBot", false, "#FFB347");
            Speaker("LeggedBot", "CHEZ", "Portrait_LeggedBot", false, "#FFD27A");
            Speaker("Leela", "LEELA", "Portrait_Leela", false, "#C9CFDA");
            Speaker("George", "GEORGE", "Portrait_George", false, "#6FD68E");
            Speaker("Mike", "MIKE", "Portrait_Mike", false, "#5EC4FF");
            Speaker("Stan", "STAN", "Portrait_Stan", false, "#FF4A3D");

            // PLACEHOLDER lines until the developer's script arrives (edit the asset; rebuilding won't overwrite).
            var intro = Sequence("Intro_FlyingBot", new[]
            {
                (flying, "Good morning, sir. You fell asleep in your chair again."),
                (player, "...Mm. What time is it?"),
                (flying, "Training time, I'm afraid. The bag won't punch itself."),
                (player, "Alright, alright. I'm up."),
            });

            if (AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBoxPrefabPath) == null) BuildDialogueBoxPrefab();
            AssetDatabase.SaveAssets();

            if (SceneManager.GetActiveScene().path == TutorialSceneBuilder.ScenePath) AddIntroToOpenScene(intro);
            else Debug.Log("[NRB] Story assets built. Open the Tutorial scene and run again to add the intro cutscene.");
        }

        // ---------- Data ----------

        private static DialogueSpeaker Speaker(string file, string display, string portrait, bool isPlayer, string hex)
        {
            BuilderUtils.EnsureFolder(SpeakerFolder);
            string path = SpeakerFolder + "/Speaker_" + file + ".asset";
            var speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(path);
            if (speaker != null) return speaker;
            MakeSprite(PortraitFolder + portrait + ".png");
            speaker = ScriptableObject.CreateInstance<DialogueSpeaker>();
            AssetDatabase.CreateAsset(speaker, path);
            var so = new SerializedObject(speaker);
            so.FindProperty("displayName").stringValue = display;
            so.FindProperty("portrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitFolder + portrait + ".png");
            so.FindProperty("isPlayer").boolValue = isPlayer;
            so.FindProperty("color").colorValue = BuilderUtils.Hex(hex);
            so.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
        }

        private static void MakeSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType == TextureImporterType.Sprite) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        private static DialogueSequence Sequence(string name, (DialogueSpeaker speaker, string text)[] lines)
        {
            BuilderUtils.EnsureFolder(DialogueFolder);
            string path = DialogueFolder + "/" + name + ".asset";
            var seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
            if (seq != null) return seq;
            seq = ScriptableObject.CreateInstance<DialogueSequence>();
            var arr = new DialogueSequence.Line[lines.Length];
            for (int i = 0; i < lines.Length; i++) arr[i] = new DialogueSequence.Line { speaker = lines[i].speaker, text = lines[i].text };
            seq.EditorSetLines(arr);
            AssetDatabase.CreateAsset(seq, path);
            return seq;
        }

        /// <summary>
        /// The portrait PNGs come with a white background baked in. This flood-fills near-white from the image edges
        /// to transparent (so white details inside the character stay), feathering the fringe, and writes the
        /// result over our copies in Art/UI/Portraits (the originals stay in _SourcePacks).
        /// </summary>
        [MenuItem("NRB/Story/Clean Portrait Backgrounds")]
        public static void CleanPortraitBackgrounds()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PortraitFolder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var src = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                int w = src.width, h = src.height;
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                var px = tex.GetPixels32();
                var visited = new bool[px.Length];
                var stack = new System.Collections.Generic.Stack<int>();
                for (int x = 0; x < w; x++) { stack.Push(x); stack.Push((h - 1) * w + x); }
                for (int y = 0; y < h; y++) { stack.Push(y * w); stack.Push(y * w + w - 1); }
                int cleared = 0;
                while (stack.Count > 0)
                {
                    int i = stack.Pop();
                    if (visited[i]) continue;
                    visited[i] = true;
                    var c = px[i];
                    int min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    int max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    if (c.a > 0 && (min < 215 || max - min > 28)) continue; // not background: stop here
                    // Feather: pure white fully clear, light-grey fringe partly.
                    byte alpha = (byte)Mathf.Clamp((255 - min) * 6, 0, 255);
                    px[i] = new Color32(c.r, c.g, c.b, min >= 245 ? (byte)0 : alpha);
                    cleared++;
                    int x0 = i % w, y0 = i / w;
                    if (x0 > 0) stack.Push(i - 1);
                    if (x0 < w - 1) stack.Push(i + 1);
                    if (y0 > 0) stack.Push(i - w);
                    if (y0 < h - 1) stack.Push(i + w);
                }
                tex.SetPixels32(px);
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Debug.Log($"[NRB] {System.IO.Path.GetFileName(path)}: cleared {cleared * 100 / px.Length}% background.");
            }
        }

        // ---------- Dialogue box prefab ----------

        [MenuItem("NRB/Story/Rebuild Dialogue Box")]
        public static GameObject BuildDialogueBoxPrefab()
        {
            var canvasGo = new GameObject("DialogueBox", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // above the HUD, below the pause menu
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var root = Rect("Root", canvasGo.transform);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;

            // The box: bottom-centre, dark plate with a speaker-coloured border.
            var box = Rect("Box", root);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
            box.pivot = new Vector2(0.5f, 0f);
            box.sizeDelta = new Vector2(1500f, 240f);
            box.anchoredPosition = new Vector2(0f, 36f);
            box.gameObject.AddComponent<Image>().color = Plate;
            var border = box.gameObject.AddComponent<Outline>();
            border.effectDistance = new Vector2(3f, 3f);
            border.effectColor = new Color(0f, 0.94f, 1f);

            var body = MakeText(box, "Body", 34, Color.white, TextAnchor.UpperLeft);
            var brt = body.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(48f, 30f); brt.offsetMax = new Vector2(-48f, -52f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.1f;

            // Portraits sit BEHIND the box (developer pick): the busts are cut off at the bottom, so the box hides
            // the cut. Player top-left (faces left), others top-right (face right). They live on a layer that
            // mirrors the box's rect and is drawn before it.
            var portraitLayer = Rect("Portraits", root);
            portraitLayer.anchorMin = box.anchorMin; portraitLayer.anchorMax = box.anchorMax;
            portraitLayer.pivot = box.pivot; portraitLayer.sizeDelta = box.sizeDelta;
            portraitLayer.anchoredPosition = box.anchoredPosition;
            portraitLayer.SetAsFirstSibling();
            var left = Portrait(portraitLayer, "Portrait_Left", true);
            var right = Portrait(portraitLayer, "Portrait_Right", false);
            var leftName = NamePlate(box, "Name_Left", true, out var leftNameText);
            var rightName = NamePlate(box, "Name_Right", false, out var rightNameText);

            var arrow = Rect("Continue", box);
            arrow.anchorMin = arrow.anchorMax = new Vector2(1f, 0f);
            arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.sizeDelta = new Vector2(18f, 18f);
            arrow.anchoredPosition = new Vector2(-46f, 40f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var arrowImg = arrow.gameObject.AddComponent<Image>();
            arrowImg.color = Color.white;
            arrowImg.raycastTarget = false;

            var dialogue = canvasGo.AddComponent<DialogueBox>();
            BuilderUtils.SetRef(dialogue, "root", root.gameObject);
            BuilderUtils.SetRef(dialogue, "border", border);
            BuilderUtils.SetRef(dialogue, "body", body);
            BuilderUtils.SetRef(dialogue, "leftPortrait", left);
            BuilderUtils.SetRef(dialogue, "rightPortrait", right);
            BuilderUtils.SetRef(dialogue, "leftName", leftName);
            BuilderUtils.SetRef(dialogue, "rightName", rightName);
            BuilderUtils.SetRef(dialogue, "leftNameText", leftNameText);
            BuilderUtils.SetRef(dialogue, "rightNameText", rightNameText);
            BuilderUtils.SetRef(dialogue, "continueArrow", arrowImg);

            BuilderUtils.EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, DialogueBoxPrefabPath);
            Object.DestroyImmediate(canvasGo);
            Debug.Log("[NRB] Built " + DialogueBoxPrefabPath);
            return prefab;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            return t;
        }

        private static Image Portrait(RectTransform box, string name, bool left)
        {
            var rt = Rect(name, box);
            rt.anchorMin = rt.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rt.pivot = new Vector2(left ? 0f : 1f, 0f);
            rt.sizeDelta = new Vector2(320f, 320f);
            rt.anchoredPosition = new Vector2(left ? 24f : -24f, -110f); // the bottom third tucks behind the box
            var img = rt.gameObject.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            rt.gameObject.SetActive(false);
            return img;
        }

        private static RectTransform NamePlate(RectTransform box, string name, bool left, out Text text)
        {
            var rt = Rect(name, box);
            rt.anchorMin = rt.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rt.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(330f, 54f);
            rt.anchoredPosition = new Vector2(left ? 560f : -560f, 0f); // straddles the top edge, clear of the widest portrait
            rt.gameObject.AddComponent<Image>().color = Plate;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.35f);
            outline.effectDistance = new Vector2(2f, 2f);
            text = MakeText(rt, "Text", 30, Color.white, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            var trt = text.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            return rt;
        }

        // ---------- Scene ----------

        /// <summary>Adds the dialogue box and the intro cutscene to the open Tutorial scene and seats the player.</summary>
        private static void AddIntroToOpenScene(DialogueSequence intro)
        {
            var dialogue = Object.FindAnyObjectByType<DialogueBox>();
            if (dialogue == null)
                dialogue = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBoxPrefabPath)))
                    .GetComponent<DialogueBox>();

            var cutscene = Object.FindAnyObjectByType<IntroCutscene>();
            if (cutscene == null) cutscene = new GameObject("IntroCutscene").AddComponent<IntroCutscene>();

            var player = Object.FindAnyObjectByType<PlayerController>();
            FriendBot flying = null, leggy = null;
            foreach (var bot in Object.FindObjectsByType<FriendBot>(FindObjectsSortMode.None))
            {
                if (bot.name.Contains("Arms")) flying = bot;
                else if (bot.name.Contains("Legs")) leggy = bot;
            }
            BuilderUtils.SetRef(cutscene, "player", player);
            BuilderUtils.SetRef(cutscene, "dialogue", dialogue);
            BuilderUtils.SetRef(cutscene, "flyingBot", flying);
            BuilderUtils.SetRef(cutscene, "leggyBot", leggy);
            BuilderUtils.SetRef(cutscene, "conversation", intro);

            // Seat the player on the developer's chair (x only; the play plane stays at z = 0).
            var chair = GameObject.Find("Chair");
            if (chair != null && player != null)
            {
                var p = player.transform.position;
                player.transform.position = new Vector3(chair.transform.position.x, p.y, p.z);
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[NRB] Intro cutscene added to " + scene.path);
        }
    }
}
