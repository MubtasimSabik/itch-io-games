using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.Level;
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
        public const string PromptPrefabPath = "Assets/_Project/Prefabs/TutorialPrompt.prefab";

        private static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private static readonly Color Plate = new Color(0.06f, 0.05f, 0.14f, 1f);

        [MenuItem("NRB/Build Story Assets")]
        public static void BuildAll()
        {
            var player = Speaker("Player", "ZE", "Portrait_Player", true, "#00F0FF");
            var flying = Speaker("FlyingBot", "MACKIE", "Portrait_FlyingBot", false, "#FFB347");
            var chez = Speaker("LeggedBot", "CHEZ", "Portrait_LeggedBot", false, "#FFD27A");
            var leelaSpeaker = Speaker("Leela", "LEELA", "Portrait_Leela", false, "#C9CFDA");
            var georgeSpeaker = Speaker("George", "GEORGE", "Portrait_George", false, "#6FD68E");
            var mikeSpeaker = Speaker("Mike", "MIKE", "Portrait_Mike", false, "#5EC4FF");
            var stanSpeaker = Speaker("Stan", "STAN", "Portrait_Stan", false, "#FF4A3D");

            // The developer's script (2026-12-02). Created once; edit the assets, rebuilding won't overwrite them.
            var lines = new IntroLines
            {
                wakeUp = Sequence("Intro_1_WakeUp", new[]
                {
                    (player, "*Sigh* Another day, another AI slop.."),
                    (player, "Life is so dull.."),
                }),
                conversation = Sequence("Intro_2_Mackie", new[]
                {
                    (flying, "Master, there might be purpose to our existence.."),
                    (flying, "Perhaps to show combat and game design skills?"),
                    (chez, "Yes! Yes! fighting time!"),
                    (player, "Maybe you're right.. let's throw some punches"),
                    (flying, "Right this way. Your punching bag is already set up"),
                }),
                chezCheer = Sequence("Intro_3_Chez", new[] { (chez, "Yay! Punching bag time!") }),
                zeThought = Sequence("Intro_4_ZeThought", new[] { (player, "(Why do I have a robot butler?)") }),
                atTheBag = Sequence("Tutorial_1_AtTheBag", new[]
                {
                    (flying, "Master, you can take out all of your anger on this bag. It WONT break!"),
                    (chez, "Punches! Kicks!"),
                }),
                feelsWeak = Sequence("Tutorial_2_FeelsWeak", new[]
                {
                    (player, "Hmm.. doesn't feel right.."),
                    (player, "I could do more damage"),
                    (flying, "Try to sync your attacks with these chill beats"),
                }),
                syncAbove = Sequence("Tutorial_3_SyncAbove", new[] { (flying, "The sync above might be of help") }),
                firstOnBeat = Sequence("Tutorial_4_Wowie", new[]
                {
                    (chez, "Wowie!"),
                    (flying, "Master, try these combos"),
                    (flying, "J-J-J"),
                }),
                tryJKJ = Sequence("Tutorial_5_TryJKJ", new[] { (flying, "J-K-J") }),
                afterBreak = Sequence("Tutorial_6_Medpack", new[]
                {
                    (chez, "Eeeek!"),
                    (flying, "Oof! You punched it too hard master.."),
                    (player, "It dropped my old medpack"),
                }),
                oldMech = Sequence("Tutorial_7_OldMech", new[]
                {
                    (flying, "No worries.. Chez and I found this old mech the other day."),
                    (flying, "Should work the same, it might attack back though."),
                }),
                canBlock = Sequence("Tutorial_8_Block", new[] { (flying, "Master! You can block it's attacks.") }),
                parryCall = Sequence("Tutorial_9_Parry", new[] { (chez, "Parry! Parry!") }),
                cheapMech = Sequence("Kidnap_1_CheapMech", new[] { (flying, "Oh well.. good thing we only paid a dollar for it") }),
                boysNow = Sequence("Kidnap_2_BoysNow", new[] { (leelaSpeaker, "Boys! Now!") }),
                gloat = Sequence("Kidnap_3_Gloat", new[]
                {
                    (georgeSpeaker, "Haha! We got them!"),
                    (mikeSpeaker, "These are the special AIs!"),
                    (stanSpeaker, "We'll never have to do our laundries ever again!"),
                }),
                soLong = Sequence("Kidnap_4_SoLong", new[] { (leelaSpeaker, "So long sucker!") }),
                beatdown = Sequence("Tutorial_10_Beatdown", new[]
                {
                    (player, "Damn mechs stole my butler and his little buddy.."),
                    (player, "Time for a beatdown!"),
                }),
                jumpCall = Sequence("Kidnap_5_Jump", new[]
                {
                    (flying, "Master! Press Space to juuump!!.."),
                    (chez, "Obviously!!.."),
                }),
            };

            if (AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBoxPrefabPath) == null) BuildDialogueBoxPrefab();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PromptPrefabPath) == null) BuildPromptPrefab();
            AssetDatabase.SaveAssets();

            if (SceneManager.GetActiveScene().path == TutorialSceneBuilder.ScenePath) AddIntroToOpenScene(lines);
            else Debug.Log("[NRB] Story assets built. Open the Tutorial scene and run again to add the intro cutscene.");
        }

        private struct IntroLines
        {
            public DialogueSequence wakeUp, conversation, chezCheer, zeThought, atTheBag;
            public DialogueSequence feelsWeak, syncAbove, firstOnBeat, tryJKJ;
            public DialogueSequence afterBreak, oldMech, canBlock, parryCall;
            public DialogueSequence cheapMech, boysNow, gloat, soLong, jumpCall, beatdown;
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

        /// <summary>
        /// Adds the dialogue box, the tutorial prompt, the intro cutscene and the tutorial director to the open Tutorial
        /// scene and wires them. Safe to re-run: reuses what's there and doesn't move anything the developer placed
        /// (bag marks are created once, the player is seated only when the intro is first added).
        /// </summary>
        private static void AddIntroToOpenScene(IntroLines lines)
        {
            var dialogue = Object.FindAnyObjectByType<DialogueBox>();
            if (dialogue == null)
                dialogue = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBoxPrefabPath)))
                    .GetComponent<DialogueBox>();
            var prompt = Object.FindAnyObjectByType<TutorialPrompt>();
            if (prompt == null)
                prompt = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PromptPrefabPath)))
                    .GetComponent<TutorialPrompt>();

            var player = Object.FindAnyObjectByType<PlayerController>();
            var bag = Object.FindAnyObjectByType<NeonRhythmBrawl.Level.PunchingBag>();
            FriendBot flying = null, leggy = null;
            foreach (var bot in Object.FindObjectsByType<FriendBot>(FindObjectsSortMode.None))
            {
                if (bot.name.Contains("Arms")) flying = bot;
                else if (bot.name.Contains("Legs")) leggy = bot;
            }

            var cutscene = Object.FindAnyObjectByType<IntroCutscene>();
            bool newIntro = cutscene == null;
            if (newIntro) cutscene = new GameObject("IntroCutscene").AddComponent<IntroCutscene>();
            BuilderUtils.SetRef(cutscene, "player", player);
            BuilderUtils.SetRef(cutscene, "dialogue", dialogue);
            BuilderUtils.SetRef(cutscene, "flyingBot", flying);
            BuilderUtils.SetRef(cutscene, "leggyBot", leggy);
            BuilderUtils.SetRef(cutscene, "wakeUp", lines.wakeUp);
            BuilderUtils.SetRef(cutscene, "conversation", lines.conversation);
            BuilderUtils.SetRef(cutscene, "chezCheer", lines.chezCheer);
            BuilderUtils.SetRef(cutscene, "zeThought", lines.zeThought);

            // Chapter title ("THE WORKSHOP") on black, fading into the room; the intro waits for it.
            var card = Object.FindAnyObjectByType<TitleCard>(FindObjectsInactive.Include);
            if (card == null) card = new GameObject("TitleCard").AddComponent<TitleCard>();
            BuilderUtils.SetRef(cutscene, "titleCard", card);

            // Where the bots go at the bag: Mackie behind it (its right), Chez in front (its left). Created once,
            // under Level/Cast/Marks, for the developer to drag (only X is used).
            if (bag != null)
            {
                float bx = bag.transform.position.x;
                BuilderUtils.SetRef(cutscene, "mackieBagMark", Mark("Mark_Mackie_AtBag", bx + 1.4f, flying));
                BuilderUtils.SetRef(cutscene, "chezBagMark", Mark("Mark_Chez_AtBag", bx - 1.4f, leggy));
            }

            var director = Object.FindAnyObjectByType<TutorialDirector>();
            if (director == null) director = new GameObject("TutorialDirector").AddComponent<TutorialDirector>();
            BuilderUtils.SetRef(director, "player", player);
            BuilderUtils.SetRef(director, "dialogue", dialogue);
            BuilderUtils.SetRef(director, "after", cutscene);
            BuilderUtils.SetRef(director, "prompt", prompt);
            BuilderUtils.SetRef(director, "bag", bag);
            BuilderUtils.SetRef(director, "atTheBag", lines.atTheBag);
            BuilderUtils.SetRef(director, "feelsWeak", lines.feelsWeak);
            BuilderUtils.SetRef(director, "syncAbove", lines.syncAbove);
            BuilderUtils.SetRef(director, "firstOnBeat", lines.firstOnBeat);
            BuilderUtils.SetRef(director, "tryJKJ", lines.tryJKJ);
            BuilderUtils.SetRef(director, "healthPacks", Object.FindAnyObjectByType<HealthPackSpawner>());
            BuilderUtils.SetRef(director, "afterBreak", lines.afterBreak);
            BuilderUtils.SetRef(director, "oldMech", lines.oldMech);
            BuilderUtils.SetRef(director, "canBlock", lines.canBlock);
            BuilderUtils.SetRef(director, "parryCall", lines.parryCall);
            BuilderUtils.SetRef(director, "flyingBot", flying);
            BuilderUtils.SetRef(director, "leggyBot", leggy);

            // The old mech (Leela playing a training dummy): her own weak, stationary tuning; the bots stand around
            // her like at the bag (marks created once, for the developer to drag; only X is used).
            var leela = Object.FindAnyObjectByType<DormantEnemy>();
            BuilderUtils.SetRef(director, "leela", leela);
            if (leela != null)
            {
                BuilderUtils.SetRef(leela.GetComponent<EnemyController>(), "tuning", TutorialLeelaTuning());
                float lx = leela.transform.position.x;
                BuilderUtils.SetRef(director, "mackieMechMark", Mark("Mark_Mackie_AtMech", lx + 1.4f, flying));
                BuilderUtils.SetRef(director, "chezMechMark", Mark("Mark_Chez_AtMech", lx - 1.4f, leggy));
                BuilderUtils.SetRef(director, "kidnap", WireKidnap(lines, player, dialogue, leela, flying, leggy));
                BuilderUtils.SetRef(director, "chasmRespawn", Object.FindAnyObjectByType<FallRespawn>(FindObjectsInactive.Include));
                BuilderUtils.SetRef(director, "beatdown", lines.beatdown);
            }
            var hud = Object.FindAnyObjectByType<PlayerHealthHUD>();
            if (hud != null)
            {
                var health = hud.transform.Find("PlayerHealth");
                var beat = hud.transform.Find("BeatRing");
                BuilderUtils.SetRef(director, "healthBar", health != null ? health.gameObject : null);
                BuilderUtils.SetRef(director, "beatHud", beat != null ? beat.gameObject : null);
            }

            // Seat the player on the developer's chair (x only; the play plane stays at z = 0).
            var chair = GameObject.Find("Chair");
            if (newIntro && chair != null && player != null)
            {
                var p = player.transform.position;
                player.transform.position = new Vector3(chair.transform.position.x, p.y, p.z);
            }

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[NRB] Intro cutscene + tutorial director wired in " + scene.path);
        }

        // ---------- Kidnapping cutscene ----------

        private static readonly (string name, string prefab, Vector3 landing)[] Villains =
        {
            // Behind where the bots stand (behind Leela). Stan lands deeper (z) so he walks behind Mike to Chez.
            ("George", "Assets/_Project/Prefabs/Boss_George.prefab", new Vector3(9.0f, 0f, 0f)),
            ("Stan", "Assets/_Project/Prefabs/Boss_Stan.prefab", new Vector3(8.0f, 0f, 0.8f)),
            ("Mike", "Assets/_Project/Prefabs/Boss_Mike.prefab", new Vector3(7.0f, 0f, -0.3f)),
        };

        /// <summary>
        /// Creates (once) the three villains as dormant actors under Level/Cast/Villains, their landing marks and
        /// the bots' marks behind Leela, the KidnapCutscene object, and wires it plus the room's breakable pieces.
        /// Re-running only re-wires; marks and villains the developer moved stay where they are.
        /// </summary>
        private static KidnapCutscene WireKidnap(IntroLines lines, PlayerController player, DialogueBox dialogue,
            DormantEnemy leela, FriendBot flying, FriendBot leggy)
        {
            var cast = GameObject.Find("Level/Cast");
            Transform villains = cast != null ? cast.transform.Find("Villains") : null;
            if (villains == null)
            {
                villains = new GameObject("Villains").transform;
                if (cast != null) villains.SetParent(cast.transform, false);
            }

            var kidnap = Object.FindAnyObjectByType<KidnapCutscene>(FindObjectsInactive.Include);
            if (kidnap == null)
            {
                kidnap = new GameObject("KidnapCutscene").AddComponent<KidnapCutscene>();
                var ks = new SerializedObject(kidnap);
                ks.FindProperty("playOnStart").boolValue = false;
                ks.ApplyModifiedPropertiesWithoutUndo();
            }
            BuilderUtils.SetRef(kidnap, "player", player);
            BuilderUtils.SetRef(kidnap, "dialogue", dialogue);
            BuilderUtils.SetRef(kidnap, "leela", leela);
            BuilderUtils.SetRef(kidnap, "flyingBot", flying);
            BuilderUtils.SetRef(kidnap, "leggyBot", leggy);
            BuilderUtils.SetRef(kidnap, "beatClock", Object.FindAnyObjectByType<NeonRhythmBrawl.Core.BeatClock>());
            BuilderUtils.SetRef(kidnap, "cheapMech", lines.cheapMech);
            BuilderUtils.SetRef(kidnap, "boysNow", lines.boysNow);
            BuilderUtils.SetRef(kidnap, "gloat", lines.gloat);
            BuilderUtils.SetRef(kidnap, "soLong", lines.soLong);
            BuilderUtils.SetRef(kidnap, "jumpCall", lines.jumpCall);
            BuilderUtils.SetRefArray(kidnap, "landSounds", new Object[] { Sfx("impactMetal_heavy_000") });

            float lx = leela.transform.position.x;
            BuilderUtils.SetRef(kidnap, "mackieBehindMark", Mark("Mark_Mackie_BehindMech", lx + 1.6f, flying));
            BuilderUtils.SetRef(kidnap, "chezBehindMark", Mark("Mark_Chez_BehindMech", lx + 1.5f, leggy));

            foreach (var (name, prefabPath, landing) in Villains)
            {
                string field = name.ToLowerInvariant();
                var existing = villains.Find("Villain_" + name);
                GameObject go;
                if (existing != null) go = existing.gameObject;
                else
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, villains);
                    go.name = "Villain_" + name;
                    go.transform.position = landing + Vector3.up * 12f; // parked above the roof until the drop
                    var dormant = go.AddComponent<DormantEnemy>();
                    BuilderUtils.SetRef(dormant, "visual", go.transform.Find("Visual"));
                    go.SetActive(false);
                }
                BuilderUtils.SetRef(kidnap, field, go.GetComponent<DormantEnemy>());
                BuilderUtils.SetRef(kidnap, field + "Landing", MarkAt("Mark_" + name + "_Land", landing));
            }

            var room = Object.FindAnyObjectByType<TutorialRoom>();
            BuilderUtils.SetRef(kidnap, "room", room);
            if (room != null)
            {
                var structure = room.transform.Find("Structure");
                if (structure != null)
                {
                    // Only fills empty slots: the developer reshapes the room by hand (2026-12-02 the chasm block
                    // nearest the player is "Floor_Collapse (1)" and there is no exit block).
                    SetRefIfEmpty(room, "wall", Child(structure, "Wall_Right"));
                    SetRefIfEmpty(room, "chasmFloor", Child(structure, "Floor_Collapse"));
                    SetRefIfEmpty(room, "exitFloor", Child(structure, "Floor_Exit"));
                    var ceiling = structure.Find("Ceiling");
                    SetRefIfEmpty(room, "ceiling", ceiling != null ? ceiling.GetComponent<Renderer>() : null);
                }
                BuilderUtils.SetRefArray(room, "wallSounds", new Object[] { Sfx("lowFrequency_explosion_000"), Sfx("explosionCrunch_002") });
                BuilderUtils.SetRefArray(room, "floorSounds", new Object[] { Sfx("explosionCrunch_003"), Sfx("impactPlate_heavy_000") });
                BuilderUtils.SetRefArray(room, "roofSounds", new Object[] { Sfx("impactPlank_medium_000") });
            }
            return kidnap;
        }

        private static void SetRefIfEmpty(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            if (so.FindProperty(field).objectReferenceValue == null) BuilderUtils.SetRef(target, field, value);
        }

        private static GameObject Child(Transform parent, string name)
        {
            var t = parent.Find(name);
            return t != null ? t.gameObject : null;
        }

        private static AudioClip Sfx(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:AudioClip", new[] { "Assets/_Project/Audio/SFX" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            Debug.LogWarning("[NRB] Sound not found: " + name);
            return null;
        }

        /// <summary>A mark at an explicit position under Level/Cast/Marks (created once).</summary>
        private static Transform MarkAt(string name, Vector3 position)
        {
            var cast = GameObject.Find("Level/Cast");
            var marks = cast != null ? cast.transform.Find("Marks") : null;
            bool exists = marks != null && marks.Find(name) != null;
            var mark = Mark(name, position.x, null);
            if (!exists) mark.position = position;
            return mark;
        }

        private const string TutorialLeelaTuningPath = "Assets/_Project/Data/Enemies/Tutorial_Leela_Tuning.asset";
        private const string TutorialLeelaKickPath = "Assets/_Project/Data/Attacks/Tutorial/Tutorial_Leela_Kick.asset";

        /// <summary>
        /// Leela as the tutorial's training dummy (developer script 2026-12-02): a copy of her boss tuning that only
        /// does slow, weak kicks, never walks or guards, and shows as "OLD MECH". Created once; edit the assets.
        /// </summary>
        private static EnemyTuning TutorialLeelaTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>(TutorialLeelaTuningPath);
            if (tuning != null) return tuning;

            BuilderUtils.EnsureFolder("Assets/_Project/Data/Attacks/Tutorial");
            AssetDatabase.CopyAsset("Assets/_Project/Data/Attacks/Bosses/Boss_Leela_Kick.asset", TutorialLeelaKickPath);
            var kick = AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Combat.AttackData>(TutorialLeelaKickPath);
            var ks = new SerializedObject(kick);
            ks.FindProperty("damage").floatValue = 5f;
            ks.FindProperty("knockback").vector2Value = new Vector2(3f, 1.5f);
            ks.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CopyAsset("Assets/_Project/Data/Enemies/Boss_Leela_Tuning.asset", TutorialLeelaTuningPath);
            tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>(TutorialLeelaTuningPath);
            var so = new SerializedObject(tuning);
            so.FindProperty("displayName").stringValue = "OLD MECH";
            so.FindProperty("moveSpeed").floatValue = 0f;
            so.FindProperty("attackCooldown").floatValue = 1.21f;
            so.FindProperty("minWindup").floatValue = 0.49f;
            so.FindProperty("reactiveGuardChance").floatValue = 0f;
            so.FindProperty("dropsHealthPack").boolValue = false;
            so.FindProperty("showStatusIcon").boolValue = false;
            so.FindProperty("pushTolerance").floatValue = 9999f;
            so.FindProperty("knockbackImmune").boolValue = true;
            // Kicks only (drop the jump-stomp).
            var attacks = so.FindProperty("attacks");
            for (int i = attacks.arraySize - 1; i >= 0; i--)
                if (attacks.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue != "Kick")
                    attacks.DeleteArrayElementAtIndex(i);
            if (attacks.arraySize > 0)
            {
                var k = attacks.GetArrayElementAtIndex(0);
                k.FindPropertyRelative("attack").objectReferenceValue = kick;
                k.FindPropertyRelative("weight").floatValue = 1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return tuning;
        }

        private static Transform Mark(string name, float x, FriendBot bot)
        {
            var cast = GameObject.Find("Level/Cast");
            var marks = cast != null ? cast.transform.Find("Marks") : null;
            if (marks == null)
            {
                marks = new GameObject("Marks").transform;
                if (cast != null) marks.SetParent(cast.transform, false);
            }
            var mark = marks.Find(name);
            if (mark != null) return mark;
            mark = new GameObject(name).transform;
            mark.SetParent(marks, false);
            float y = bot != null ? bot.transform.position.y : 0f;
            float z = bot != null ? bot.transform.position.z : 0f;
            mark.position = new Vector3(x, y, z);
            return mark;
        }

        // ---------- Tutorial prompt prefab ----------

        /// <summary>Top-centre banner under the beat indicator: dark plate, cyan border, big white text.</summary>
        [MenuItem("NRB/Story/Rebuild Tutorial Prompt")]
        public static GameObject BuildPromptPrefab()
        {
            var canvasGo = new GameObject("TutorialPrompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55; // above the HUD, below the dialogue box
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var plate = Rect("Plate", canvasGo.transform);
            plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.sizeDelta = new Vector2(900f, 84f);
            plate.anchoredPosition = new Vector2(0f, -130f);
            plate.gameObject.AddComponent<Image>().color = Plate;
            var outline = plate.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, 3f);
            outline.effectColor = new Color(0f, 0.94f, 1f);
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var label = MakeText(plate, "Text", 40, Color.white, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            label.supportRichText = true;
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            label.text = "Prompt";

            var prompt = canvasGo.AddComponent<TutorialPrompt>();
            BuilderUtils.SetRef(prompt, "group", group);
            BuilderUtils.SetRef(prompt, "label", label);

            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, PromptPrefabPath);
            Object.DestroyImmediate(canvasGo);
            Debug.Log("[NRB] Built " + PromptPrefabPath);
            return prefab;
        }
    }
}
