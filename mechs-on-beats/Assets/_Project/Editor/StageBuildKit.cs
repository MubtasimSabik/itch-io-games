using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.Enemies;
using NeonRhythmBrawl.Friends;
using NeonRhythmBrawl.FX;
using NeonRhythmBrawl.Level;
using NeonRhythmBrawl.Player;
using NeonRhythmBrawl.Story;
using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Shared pieces for building story stages from code (Stage 1, Stage 2, ...): tiled solids and buildings, one-way
    /// kit platforms, kit props, lamps, chasms, placed health packs, fights, the stage's systems (camera, music, player,
    /// HUD, FX, pause, director) and its title card. Call <see cref="Begin"/> first (new empty scene + materials).
    /// Conventions: play plane z 0, depth <see cref="FloorDepth"/>, kit props at 1.6×, roofs on the Ground layer.
    /// </summary>
    public static class StageBuildKit
    {
        public const float FloorDepth = 6f;
        public const float GateHeight = 9f;
        public const float CameraDistance = 24f;
        public const float CameraPitch = 5f;
        public const float CameraFov = 24f;
        // How high the camera rides above the player, and its lowest height: with the pitch and FOV above, the floor's
        // front edge (y 0, z -FloorDepth/2) sits 15% above the bottom of the screen, as in the Gauntlet.
        public const float CameraHeight = 5.03f;
        private const string TilePath = "Assets/_Project/Art/Textures/Level/metal_panel_tile.png";
        private const string Kit = "Assets/_Project/Art/Props/Kit/";

        public static readonly Color LampPink = new Color(1f, 0.54f, 0.9f);
        public static readonly Color LampCyan = new Color(0.62f, 0.96f, 1f);

        public static int Ground { get; private set; }
        public static int OneWay { get; private set; }
        public static Material Panel { get; private set; }
        public static Material PanelDark { get; private set; }
        public static Material CyanStrip { get; private set; }
        public static Material MagentaStrip { get; private set; }
        public static Material VioletStrip { get; private set; }
        public static Material GateMat { get; private set; }

        /// <summary>Saves open scenes, starts a new empty one and loads the shared materials.</summary>
        public static UnityEngine.SceneManagement.Scene Begin()
        {
            EditorSceneManager.SaveOpenScenes();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LoadMaterials();
            return scene;
        }

        public static void LoadMaterials()
        {
            Ground = LayerMask.NameToLayer("Ground");
            OneWay = LayerMask.NameToLayer("OneWay");
            Panel = GetOrCreatePanelMaterial("M_Level_MetalPanel", new Color(0.8f, 0.8f, 0.85f), 4f);
            PanelDark = GetOrCreatePanelMaterial("M_Level_MetalPanel_Dark", new Color(0.4f, 0.38f, 0.5f), 3f);
            CyanStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripCyan", Color.black, BuilderUtils.Hex("#00F0FF") * 3f);
            MagentaStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripMagenta", Color.black, BuilderUtils.Hex("#FF2BD6") * 3f);
            VioletStrip = BuilderUtils.GetOrCreateMaterial("M_Street_StripViolet", Color.black, BuilderUtils.Hex("#8A5CFF") * 3f);
            GateMat = BuilderUtils.GetOrCreateMaterial("M_Street_Gate", BuilderUtils.Hex("#3A0B33"), BuilderUtils.Hex("#FF2BD6") * 2f);
        }

        /// <summary>The metal panel tile on NeonTiled (point filtered, repeating), tinted.</summary>
        private static Material GetOrCreatePanelMaterial(string name, Color tint, float tileSize)
        {
            var importer = AssetImporter.GetAtPath(TilePath) as TextureImporter;
            if (importer != null && (importer.filterMode != FilterMode.Point || importer.wrapMode != TextureWrapMode.Repeat))
            {
                importer.filterMode = FilterMode.Point; // pixel-art panels stay crisp when magnified
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            string path = "Assets/_Project/Art/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("NeonRhythmBrawl/NeonTiled"));
                AssetDatabase.CreateAsset(mat, path);
                // Tuned values live on the asset after this; only set them when it's first made.
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_TileSize", tileSize);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TilePath));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Geometry ----------

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>A solid tiled block spanning x0..x1, y0..y1, full depth (Ground layer).</summary>
        public static GameObject Solid(string name, Transform parent, float x0, float x1, float y0, float y1)
        {
            return SandboxSceneBuilder.Block(name, parent, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f),
                new Vector3(x1 - x0, y1 - y0, FloorDepth), Panel, Ground);
        }

        /// <summary>A building from <paramref name="baseY"/> up to its roof, with a neon roof edge.</summary>
        public static void Building(string name, Transform parent, float x0, float x1, float roofY, float baseY = 0f)
        {
            var root = Group(name, parent);
            Solid("Body", root, x0, x1, baseY, roofY);
            SandboxSceneBuilder.Decor("RoofEdge", root, new Vector3((x0 + x1) / 2f, roofY - 0.05f, -FloorDepth / 2f - 0.03f),
                new Vector3(x1 - x0, 0.08f, 0.05f), CyanStrip);
        }

        /// <summary>
        /// A one-way platform: an invisible collider exactly x0..x1 with its top at <paramref name="topY"/>, wearing
        /// the kit's flat slab (Platform_4x1_Empty, or Platform_2x1_Empty for small steps) stretched along X to fit,
        /// held up by two kit struts at the back. The kit's full Platform_4x1 hangs ~4 m of machinery under itself,
        /// which characters walking underneath would clip through, so only the slabs are used.
        /// </summary>
        public static void Platform(string name, Transform parent, float x0, float x1, float topY, bool struts = true)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2f;
            var root = Group(name, parent);
            var col = SandboxSceneBuilder.Block("Collider", root, new Vector3(cx, topY - 0.125f, 0.5f), new Vector3(w, 0.25f, 2.5f), Panel, OneWay);
            Object.DestroyImmediate(col.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(col.GetComponent<MeshFilter>());

            bool big = w >= 4f;
            // Measured at 1.6x: Platform_4x1_Empty is 6.18 wide, Platform_2x1_Empty 3.03; both tops 0.17 above origin.
            float modelWidth = big ? 6.18f : 3.03f;
            var model = Prop(big ? "Platform_4x1_Empty" : "Platform_2x1_Empty", root,
                new Vector3(cx, topY - 0.17f, 0.5f), new Vector3(0f, 180f, 0f));
            if (model != null)
            {
                var s = model.transform.localScale;
                model.transform.localScale = new Vector3(s.x * w / modelWidth, s.y, s.z);
            }
            if (!struts) return;
            // Struts behind the play plane (Support_Short is 3.54 tall at 1.6x, centred on its origin); any part
            // below the ground hides inside the solid street/roof.
            Prop("Support_Short", root, new Vector3(x0 + 0.3f, topY - 1.9f, 1.6f), new Vector3(0f, 180f, 0f));
            Prop("Support_Short", root, new Vector3(x1 - 0.3f, topY - 1.9f, 1.6f), new Vector3(0f, 0f, 0f));
        }

        public static void Rails(Transform parent, float x0, float x1, float y)
        {
            var group = Group("Rails", parent);
            for (float rx = x0 + 2f; rx < x1 - 1.5f; rx += 3.8f)
                Prop("Rail_Long", group, new Vector3(rx, y, 2.7f), new Vector3(0f, 180f, 0f));
        }

        /// <summary>A kit prop at 1.6× (×<paramref name="extraScale"/>), rotated by <paramref name="euler"/>.</summary>
        public static GameObject Prop(string kitName, Transform parent, Vector3 position, Vector3 euler, float extraScale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + kitName + ".fbx");
            if (asset == null)
            {
                Debug.LogWarning("[NRB] Missing kit prop " + kitName);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(euler) * go.transform.rotation;
            go.transform.localScale *= TutorialSceneBuilder.PropScale * extraScale;
            go.isStatic = true;
            return go;
        }

        public static void Lamp(Transform parent, float x, float floorY, Color color, float intensity = 5f, string model = "Light_Street_1")
        {
            var lamp = Prop(model, parent, new Vector3(x, floorY, 2.2f), new Vector3(0f, 180f, 0f));
            PointLight(lamp != null ? lamp.transform : parent, new Vector3(x, floorY + 4.6f, 1.2f), color, 10f, intensity);
        }

        public static void PointLight(Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(parent, true);
            lightGo.transform.position = position;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        public static void PlacedPack(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.AddComponent<PlacedHealthPack>();
        }

        /// <summary>
        /// A chasm between x0 and x1: a fall trigger well below the roofs that puts the player back at
        /// <paramref name="respawn"/> for <paramref name="damage"/> health and kills enemies that fall in, plus hazard
        /// stripes on both edges at <paramref name="edgeY"/> / <paramref name="farEdgeY"/>.
        /// </summary>
        public static void Chasm(string name, Transform parent, float x0, float x1, Vector3 respawn, float damage,
            float edgeY, float farEdgeY)
        {
            var root = Group(name, parent);
            var trigger = new GameObject("FallTrigger");
            trigger.transform.SetParent(root);
            trigger.transform.position = new Vector3((x0 + x1) / 2f, -12f, 0f);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(x1 - x0 + 0.5f, 6f, FloorDepth);
            var point = new GameObject("RespawnPoint").transform;
            point.SetParent(root);
            point.position = respawn;
            var fall = trigger.AddComponent<FallRespawn>();
            BuilderUtils.SetRef(fall, "respawnPoint", point);
            var so = new SerializedObject(fall);
            so.FindProperty("damage").floatValue = damage;
            so.ApplyModifiedPropertiesWithoutUndo();
            Prop("Sign_Corner_Hazard", root, new Vector3(x0 - 0.8f, edgeY + 0.02f, 0.6f), new Vector3(0f, 180f, 0f));
            Prop("Sign_Corner_Hazard", root, new Vector3(x1 + 0.8f, farEdgeY + 0.02f, 0.6f), new Vector3(0f, 270f, 0f));
        }

        /// <summary>
        /// An indoor hall (Stages 3-4, industrial interiors): tiled floor (4 m deep, fills the
        /// bottom of the frame) from minX to maxX, tall end walls, kit work lights hanging every ~14 m, and the
        /// picture as one far-away back wall (<see cref="FarBackdrop"/>: shown once, never repeated,
        /// breathing on the beat). <paramref name="floorFromTop"/> is where the picture's own floor line sits (0 top,
        /// 1 bottom). Returns the backdrop for tweaking.
        /// </summary>
        public static GameObject IndoorHall(Transform level, float minX, float maxX, string backdropName,
            string texturePath, string materialPath, Color lightColor, float floorFromTop, float tint, float beatPulse)
        {
            var structure = Group("Structure", level);
            Solid("Floor", structure, minX, maxX, -4f, 0f);
            SandboxSceneBuilder.Decor("Strip_FloorEdge", structure, new Vector3((minX + maxX) / 2f, 0.02f, -FloorDepth / 2f - 0.01f),
                new Vector3(maxX - minX, 0.05f, 0.05f), CyanStrip);
            Solid("Wall_Left", structure, minX - 1f, minX, 0f, 18f);
            Solid("Wall_Right", structure, maxX, maxX + 1f, 0f, 18f);

            var backdrop = Group("Backdrop", level);
            var picture = FarBackdrop(backdropName, texturePath, materialPath, minX, maxX, floorFromTop, tint, beatPulse);
            picture.transform.SetParent(backdrop, true);

            var lights = Group("WorkLights", level);
            for (float x = minX + 8f; x < maxX - 4f; x += 14f)
            {
                var lamp = Prop("Light_Square", lights, new Vector3(x, 9.5f, 1.5f), new Vector3(0f, 0f, 0f));
                PointLight(lamp != null ? lamp.transform : lights, new Vector3(x, 8.6f, 0.5f), lightColor, 12f, 6f);
            }
            return picture;
        }

        /// <summary>Distance from the camera to a far backdrop (the camera's far clip is set past it in Systems).</summary>
        public const float FarBackdropDistance = 400f;

        /// <summary>
        /// One picture shown once (no repeat) far behind a stage, sized so its side edges never come into view while
        /// the camera travels the whole stage (the camera is clamped to minX..maxX), and placed so the picture's floor
        /// line sits just behind the stage floor's back edge as seen from the camera's usual height: its floor reads
        /// as the far end of ours. At that distance it drifts a little as you move, like distant scenery.
        /// </summary>
        public static GameObject FarBackdrop(string name, string texturePath, string materialPath, float minX, float maxX,
            float floorFromTop, float tint, float beatPulse)
        {
            // The picture's own proportions (the imported texture may have been resized to a power of two).
            float aspect = 16f / 9f;
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer)
            {
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (h > 0) aspect = (float)w / h;
            }
            const float screenAspect = 16f / 9f, cameraY = CameraHeight, margin = 8f;
            float tanHalfFov = Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
            float d = FarBackdropDistance;
            float halfWidthNear = CameraDistance * tanHalfFov * screenAspect;
            float halfWidthFar = d * tanHalfFov * screenAspect;
            float width = (maxX - minX - 2f * halfWidthNear) + 2f * halfWidthFar + margin;
            float height = width / aspect;
            // The sight line over the floor's back edge (y 0, z = FloorDepth/2) from the camera at its lowest.
            float sightY = cameraY - cameraY * d / (CameraDistance + FloorDepth / 2f);
            // Sink the picture's floor a little below it (3% of its height above the floor) so nothing peeks under.
            float pictureFloorY = sightY - 0.03f * floorFromTop * height;
            float centreY = pictureFloorY + (floorFromTop - 0.5f) * height;
            var centre = new Vector3((minX + maxX) / 2f, centreY, d - CameraDistance);
            return SkylineBuilder.BuildBackdrop(name, texturePath, materialPath, centre, new Vector2(width, height),
                repeat: false, tint: tint, beatPulse: beatPulse);
        }

        // ---------- Hazards ----------

        private const string FlameAttackPath = "Assets/_Project/Data/Attacks/Hazards/Hazard_Flame.asset";
        private const string FlameSprite = "Assets/_Project/Art/VFX/additive/vfx_04_glow_orb_add.png";
        private const string SparkSprite = "Assets/_Project/Art/VFX/additive/vfx_01_hit_spark_add.png";
        private const string FlameMaterialPath = "Assets/_Project/Art/Materials/VFX/M_VFX_Flame.mat";
        private const string SparkMaterialPath = "Assets/_Project/Art/Materials/VFX/M_VFX_VentSpark.mat";

        /// <summary>
        /// The fire's attack (made once; tune it there): a 1.6 x 3.2 m column from the floor, 8 damage, a straight-up
        /// launch (knockback 0, 9.5) that knocks grunts down and tosses the player, short hit-stop.
        /// </summary>
        public static Combat.AttackData FlameAttack()
        {
            var attack = AssetDatabase.LoadAssetAtPath<Combat.AttackData>(FlameAttackPath);
            if (attack != null) return attack;
            BuilderUtils.EnsureFolder("Assets/_Project/Data/Attacks/Hazards");
            attack = ScriptableObject.CreateInstance<Combat.AttackData>();
            var so = new SerializedObject(attack);
            so.FindProperty("animatorState").stringValue = "";
            so.FindProperty("useAnimationEvents").boolValue = false;
            so.FindProperty("hitboxOffset").vector2Value = new Vector2(0f, 1.6f);
            so.FindProperty("hitboxSize").vector2Value = new Vector2(1.6f, 3.2f);
            so.FindProperty("damage").floatValue = 8f;
            so.FindProperty("knockback").vector2Value = new Vector2(0f, 9.5f);
            so.FindProperty("hitStop").floatValue = 0.05f;
            so.FindProperty("shakeTrauma").floatValue = 0.25f;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(attack, FlameAttackPath);
            AssetDatabase.SaveAssets();
            return attack;
        }

        private static Material AdditiveMaterial(string path, string sprite, float intensity)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            BuilderUtils.EnsureFolder("Assets/_Project/Art/Materials/VFX");
            mat = new Material(Shader.Find("NeonRhythmBrawl/NeonAdditive"));
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(sprite));
            mat.SetFloat("_Intensity", intensity);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// A beat-synced flame vent at <paramref name="x"/> on <paramref name="floorY"/> (see Level/FlameVent): a dark
        /// grate with orange hazard strips, an orange warning light, a fire plume and a spark spray (particles), and a
        /// hitbox that hits the player and enemies. Bursts every <paramref name="everyBeats"/> beats on cycle beat
        /// <paramref name="phase"/>.
        /// </summary>
        public static FlameVent Vent(Transform parent, string name, float x, float floorY, int everyBeats, int phase)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent);
            root.position = new Vector3(x, floorY, 0f);

            var grateMat = BuilderUtils.GetOrCreateMaterial("M_Vent_Grate", BuilderUtils.Hex("#15141F"), Color.black);
            var stripMat = BuilderUtils.GetOrCreateMaterial("M_Vent_Strip", Color.black, BuilderUtils.Hex("#FF7A1A") * 2.5f);
            SandboxSceneBuilder.Decor("Grate", root, new Vector3(x, floorY + 0.03f, 0.5f), new Vector3(1.8f, 0.06f, 2.4f), grateMat);
            SandboxSceneBuilder.Decor("Strip_L", root, new Vector3(x - 0.95f, floorY + 0.05f, 0.5f), new Vector3(0.08f, 0.05f, 2.4f), stripMat);
            SandboxSceneBuilder.Decor("Strip_R", root, new Vector3(x + 0.95f, floorY + 0.05f, 0.5f), new Vector3(0.08f, 0.05f, 2.4f), stripMat);

            var lightGo = new GameObject("WarningLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.7f, -0.4f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = BuilderUtils.Hex("#FF7A1A");
            light.range = 5f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;

            // Fire: soft glowing blobs shooting up, yellow-white at the base turning orange then red as they rise and
            // shrink away.
            var fire = Particles(root, "Flames", AdditiveMaterial(FlameMaterialPath, FlameSprite, 1.6f));
            var main = fire.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.55f, 0.12f));
            main.gravityModifier = -0.15f; // flames rise
            var shape = fire.shape;
            shape.angle = 8f;
            shape.radius = 0.3f;
            var colour = fire.colorOverLifetime;
            colour.enabled = true;
            var burn = new Gradient();
            burn.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.35f),
                        new GradientColorKey(new Color(0.85f, 0.12f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colour.color = new ParticleSystem.MinMaxGradient(burn);
            var size = fire.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));

            // Sparks: small streaks flung up and out, falling back down.
            var sparks = Particles(root, "Sparks", AdditiveMaterial(SparkMaterialPath, SparkSprite, 3f));
            var sMain = sparks.main;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(8f, 15f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.2f));
            sMain.gravityModifier = 1.6f;
            var sShape = sparks.shape;
            sShape.angle = 28f;
            sShape.radius = 0.25f;
            var sColour = sparks.colorOverLifetime;
            sColour.enabled = true;
            var cool = new Gradient();
            cool.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            sColour.color = new ParticleSystem.MinMaxGradient(cool);
            var sRenderer = sparks.GetComponent<ParticleSystemRenderer>();
            sRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            sRenderer.velocityScale = 0.06f;
            sRenderer.lengthScale = 1.5f;

            var hitbox = root.gameObject.AddComponent<Combat.Hitbox>();
            var hso = new SerializedObject(hitbox);
            // Player and enemies (grunts were made immune when they kept walking into it; now
            // they avoid it in time instead, EnemyController.AvoidFire, and it hurts them if they're caught).
            hso.FindProperty("targetMask").intValue = LayerMask.GetMask("Player", "Enemy");
            hso.FindProperty("feel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Combat.FeelTuning>(CombatDataBuilder.FeelPath);
            hso.FindProperty("depth").floatValue = 3f;
            hso.FindProperty("applyBeatBonus").boolValue = false;
            hso.ApplyModifiedPropertiesWithoutUndo();

            var vent = root.gameObject.AddComponent<FlameVent>();
            var vso = new SerializedObject(vent);
            vso.FindProperty("hitbox").objectReferenceValue = hitbox;
            vso.FindProperty("flame").objectReferenceValue = FlameAttack();
            vso.FindProperty("plume").objectReferenceValue = fire;
            vso.FindProperty("sparks").objectReferenceValue = sparks;
            vso.FindProperty("glow").objectReferenceValue = light;
            vso.FindProperty("everyBeats").intValue = everyBeats;
            vso.FindProperty("phase").intValue = phase;
            vso.ApplyModifiedPropertiesWithoutUndo();
            return vent;
        }

        /// <summary>An upward cone particle system that only emits when told to (Emit), in world space.</summary>
        private static ParticleSystem Particles(Transform parent, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // ---------- Fights ----------

        /// <summary>
        /// One fight: gates at <paramref name="gateXs"/> standing on <paramref name="floorY"/> (switched off until it
        /// starts), a trigger between <paramref name="triggerMin"/> and <paramref name="triggerMax"/> (inside the gates,
        /// so the player is never caught in a closing gate), the camera locked to camMin..camMax, and its enemies,
        /// standing where they patrol.
        /// </summary>
        public static Encounter Fight(string name, Transform parent, float floorY, float[] gateXs,
            float camMin, float camMax, float triggerMin, float triggerMax, params (string prefab, Vector3 pos)[] enemies)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = new Vector3((triggerMin + triggerMax) / 2f, floorY + 2f, 0f);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(triggerMax - triggerMin, 4f, FloorDepth);
            var encounter = root.AddComponent<Encounter>();

            var gates = new System.Collections.Generic.List<Object>();
            for (int i = 0; i < gateXs.Length; i++)
            {
                var gate = SandboxSceneBuilder.Block("Gate_" + (i + 1), root.transform, new Vector3(gateXs[i], floorY + GateHeight / 2f, 0f),
                    new Vector3(0.3f, GateHeight, FloorDepth), GateMat, Ground);
                gate.isStatic = false; // switched on and off
                gate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                gate.SetActive(false);
                gates.Add(gate);
            }

            var list = new System.Collections.Generic.List<Object>();
            var group = Group("Enemies", root.transform);
            foreach (var (prefabPath, pos) in enemies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[NRB] Missing enemy prefab " + prefabPath);
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                go.transform.position = pos;
                var enemy = go.GetComponent<EnemyController>();
                if (enemy != null) list.Add(enemy);
            }

            BuilderUtils.SetRefArray(encounter, "enemies", list.ToArray());
            BuilderUtils.SetRefArray(encounter, "gates", gates.ToArray());
            var so = new SerializedObject(encounter);
            so.FindProperty("cameraMinX").floatValue = camMin;
            so.FindProperty("cameraMaxX").floatValue = camMax;
            so.ApplyModifiedPropertiesWithoutUndo();
            return encounter;
        }

        /// <summary>A friend bot prefab (Prefabs/Friends/<paramref name="name"/>) facing left (-1) or right (1).</summary>
        public static FriendBot FriendBot(Transform parent, string name, Vector3 position, int facing)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Friends/" + name + ".prefab");
            if (prefab == null)
            {
                Debug.LogWarning("[NRB] Missing friend bot prefab " + name);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            var bot = go.GetComponent<FriendBot>();
            if (bot != null)
            {
                var so = new SerializedObject(bot);
                so.FindProperty("facing").intValue = facing;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return bot;
        }

        // ---------- Systems ----------

        /// <summary>
        /// Camera (stage framing: distance 24, pitch 5°, FOV 24, riding CameraHeight above the player, clamped to
        /// minX..maxX and the height range, never below CameraHeight), sun, music with
        /// its beat map, the player at <paramref name="spawn"/> (he drops in from there), services, HUD, scene FX,
        /// pause menu, prompt, the stage director (fights in order, exit) and the stage's title card.
        /// </summary>
        public static StageDirector Systems(float minX, float maxX, float minY, float maxY, Vector3 cameraStart,
            string musicPath, string beatMapPath, Vector3 spawn, Encounter[] fights, GameObject exit, string title,
            int healthPackPool = 6)
        {
            var camera = SandboxSceneBuilder.BuildCamera();
            var follow = camera.GetComponent<CameraFollow>();
            var camSo = new SerializedObject(follow);
            camSo.FindProperty("offset").vector3Value = new Vector3(0f, CameraHeight, -CameraDistance);
            camSo.FindProperty("arenaMinX").floatValue = minX;
            camSo.FindProperty("arenaMaxX").floatValue = maxX;
            camSo.FindProperty("minY").floatValue = Mathf.Max(minY, CameraHeight);
            camSo.FindProperty("maxY").floatValue = maxY;
            camSo.FindProperty("dialogueDrop").floatValue = 1.5f; // the speakers stand above the dialogue box
            camSo.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.SetPositionAndRotation(new Vector3(cameraStart.x, cameraStart.y, -CameraDistance), Quaternion.Euler(CameraPitch, 0f, 0f));
            camera.fieldOfView = CameraFov;
            camera.farClipPlane = FarBackdropDistance + 200f; // the indoor halls' pictures hang 400 m away

            var sun = new GameObject("Directional Light");
            sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = BuilderUtils.Hex("#8C86FF");
            sunLight.intensity = 0.45f;
            sunLight.shadows = LightShadows.Soft;

            var clock = SandboxSceneBuilder.BuildBeatClock(musicPath);
            var map = AssetDatabase.LoadAssetAtPath<BeatMap>(beatMapPath);
            if (map == null) Debug.LogWarning("[NRB] No beat map at " + beatMapPath + " (run NRB/Audio/Analyze Music Beats).");
            BuilderUtils.SetRef(clock, "beatMap", map);

            var spawnGo = new GameObject("PlayerSpawn");
            spawnGo.transform.position = spawn;
            SandboxSceneBuilder.BuildPlayer(spawn, camera);
            SandboxSceneBuilder.BuildServices();
            SandboxSceneBuilder.BuildHUD();
            FxBuilder.AddSceneFx();
            MenuBuilder.AddPauseMenuToOpenScene();
            var packSpawner = Object.FindAnyObjectByType<NeonRhythmBrawl.Combat.HealthPackSpawner>();
            if (packSpawner != null)
            {
                var packSo = new SerializedObject(packSpawner);
                packSo.FindProperty("poolSize").intValue = healthPackPool;
                packSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var promptPrefab = StagePromptBuilder.Ensure(); // the stages' own prompt box (the tutorial's is wider)
            TutorialPrompt prompt = null;
            if (promptPrefab != null) prompt = ((GameObject)PrefabUtility.InstantiatePrefab(promptPrefab)).GetComponent<TutorialPrompt>();

            var director = new GameObject("StageDirector").AddComponent<StageDirector>();
            BuilderUtils.SetRef(director, "player", Object.FindAnyObjectByType<PlayerController>());
            BuilderUtils.SetRef(director, "prompt", prompt);
            BuilderUtils.SetRefArray(director, "encounters", fights);
            BuilderUtils.SetRef(director, "exit", exit);
            AddTitleCard(title);
            AddDeathLine();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = BuilderUtils.Hex("#2A2650");
            return director;
        }

        /// <summary>
        /// The stage's name card (TitleCard, the tutorial's style) in the open scene, wired to its StageDirector, which
        /// holds the player above the level until the card starts fading. Updates the title if a card is there.
        /// </summary>
        public static TitleCard AddTitleCard(string title)
        {
            var card = Object.FindAnyObjectByType<TitleCard>(FindObjectsInactive.Include);
            if (card == null) card = new GameObject("TitleCard").AddComponent<TitleCard>();
            var so = new SerializedObject(card);
            so.FindProperty("title").stringValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
            var director = Object.FindAnyObjectByType<StageDirector>(FindObjectsInactive.Include);
            if (director != null) BuilderUtils.SetRef(director, "titleCard", card);
            return card;
        }

        /// <summary>A trigger that leads to <paramref name="nextScene"/> (switched on by the director after the boss).</summary>
        public static GameObject Exit(Transform parent, string nextScene, Vector3 position, float doorScale = 2.2f)
        {
            var exitGo = new GameObject("ExitTo" + nextScene);
            exitGo.transform.SetParent(parent);
            exitGo.transform.position = position + new Vector3(0f, 1.5f, 0f);
            var exitBox = exitGo.AddComponent<BoxCollider>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector3(2f, 3f, FloorDepth);
            var stageExit = exitGo.AddComponent<StageExit>();
            var exitSo = new SerializedObject(stageExit);
            exitSo.FindProperty("nextScene").stringValue = nextScene;
            exitSo.ApplyModifiedPropertiesWithoutUndo();
            var door = Prop("Door", parent, new Vector3(position.x, position.y, 2.9f), new Vector3(0f, 180f, 0f), doorScale);
            PointLight(door != null ? door.transform : parent, position + new Vector3(0f, 3f, 1.2f), LampCyan, 9f, 6f);
            return exitGo;
        }

        /// <summary>
        /// Makes the open stage start with Kruft walking in through a door (kit Door, lit cyan) at <paramref name="doorX"/>
        /// on <paramref name="floorY"/>: the Player (and the PlayerSpawn marker) move into the doorway and the director
        /// walks him to <paramref name="walkToX"/> once the title card starts fading.
        /// </summary>
        public static bool WalkInEntrance(float doorX, float floorY, float walkToX)
        {
            var player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            var director = Object.FindAnyObjectByType<StageDirector>(FindObjectsInactive.Include);
            if (player == null || director == null)
            {
                Debug.LogError("[NRB] The open scene needs a Player and a StageDirector.");
                return false;
            }
            var spot = new Vector3(doorX, floorY + 0.05f, 0f);
            player.transform.position = spot;
            var spawn = GameObject.Find("PlayerSpawn");
            if (spawn != null) spawn.transform.position = spot;

            var level = GameObject.Find("Level");
            var parent = level != null ? level.transform : null;
            if (GameObject.Find("EntranceDoor") == null)
            {
                var door = Prop("Door", parent, new Vector3(doorX, floorY, 2.9f), new Vector3(0f, 180f, 0f), 2.2f);
                if (door != null)
                {
                    door.name = "EntranceDoor";
                    PointLight(door.transform, new Vector3(doorX, floorY + 3f, 1.2f), LampCyan, 9f, 5f);
                }
            }

            var so = new SerializedObject(director);
            so.FindProperty("arrival").enumValueIndex = (int)StageDirector.Arrival.WalkIn;
            so.FindProperty("walkInToX").floatValue = walkToX;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // ---------- Story ----------

        private const string SpeakerFolder = "Assets/_Project/Data/Story/Speakers/";
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogue/";

        /// <summary>The scene's DialogueBox (adds the prefab if there is none).</summary>
        public static DialogueBox EnsureDialogueBox()
        {
            var box = Object.FindAnyObjectByType<DialogueBox>(FindObjectsInactive.Include);
            if (box != null) return box;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoryBuilder.DialogueBoxPrefabPath);
            return prefab != null ? ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<DialogueBox>() : null;
        }

        /// <summary>
        /// Data/Story/Dialogue/<paramref name="name"/>: made once from <paramref name="lines"/> (speaker asset name,
        /// text); after that the asset is edited by hand and is returned as it is.
        /// </summary>
        public static DialogueSequence Lines(string name, params (string speaker, string text)[] lines)
        {
            string path = DialogueFolder + name + ".asset";
            var seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
            if (seq != null) return seq;
            seq = ScriptableObject.CreateInstance<DialogueSequence>();
            var list = new DialogueSequence.Line[lines.Length];
            for (int i = 0; i < lines.Length; i++)
                list[i] = new DialogueSequence.Line
                {
                    speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(SpeakerFolder + lines[i].speaker + ".asset"),
                    text = lines[i].text,
                };
            seq.EditorSetLines(list);
            AssetDatabase.CreateAsset(seq, path);
            AssetDatabase.SaveAssets();
            return seq;
        }

        public static Transform StoryRoot()
        {
            var root = GameObject.Find("Story");
            return root != null ? root.transform : new GameObject("Story").transform;
        }

        /// <summary>
        /// A <see cref="LinesCutscene"/> named <paramref name="name"/> under the scene's Story object, hooked to the
        /// StageDirector's <paramref name="directorField"/> ("openingScene" or "bossOutro"). Skips it if one exists.
        /// </summary>
        public static LinesCutscene AddLinesCutscene(string name, DialogueSequence lines, string directorField)
        {
            if (GameObject.Find("Story/" + name) != null)
            {
                Debug.Log("[NRB] " + name + " is already in the scene.");
                return null;
            }
            var director = Object.FindAnyObjectByType<StageDirector>(FindObjectsInactive.Include);
            var go = new GameObject(name);
            go.transform.SetParent(StoryRoot(), false);
            var scene = go.AddComponent<LinesCutscene>();
            WireCutscene(scene, lines);
            if (director != null) BuilderUtils.SetRef(director, directorField, scene);
            return scene;
        }

        public static void WireCutscene(Cutscene scene, DialogueSequence lines)
        {
            // Only objects from the cutscene's own scene: with several scenes open, a link to another scene's player or
            // dialogue box is dropped on save and the cutscene silently does nothing (Stan's defeat line, 2026-12-03).
            var home = scene.gameObject.scene;
            BuilderUtils.SetRef(scene, "player", InScene<PlayerController>(home));
            var box = InScene<DialogueBox>(home);
            BuilderUtils.SetRef(scene, "dialogue", box != null ? box : EnsureDialogueBox());
            BuilderUtils.SetRef(scene, "lines", lines);
        }

        /// <summary>The first <typeparamref name="T"/> in <paramref name="scene"/> (inactive included), or null.</summary>
        public static T InScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// A boss's pre-fight talk: the boss under <paramref name="fightPath"/> (an Encounter) waits dormant until
        /// he's 30% into the screen, the lines play, then he wakes and the fight starts (its trigger is switched off).
        /// </summary>
        public static BossIntroCutscene AddBossIntro(string fightPath, string name, DialogueSequence lines)
        {
            if (GameObject.Find(fightPath + "/" + name) != null)
            {
                Debug.Log("[NRB] " + name + " is already in the scene.");
                return null;
            }
            var fightGo = GameObject.Find(fightPath);
            var fight = fightGo != null ? fightGo.GetComponent<Encounter>() : null;
            var boss = fightGo != null ? fightGo.GetComponentInChildren<EnemyController>(true) : null;
            if (fight == null || boss == null)
            {
                Debug.LogError("[NRB] Couldn't find " + fightPath + " with its boss under it.");
                return null;
            }
            var dormant = boss.GetComponent<DormantEnemy>();
            if (dormant == null) dormant = boss.gameObject.AddComponent<DormantEnemy>();
            BuilderUtils.SetRef(dormant, "visual", boss.transform.Find("Visual"));
            var fightSo = new SerializedObject(fight);
            fightSo.FindProperty("beginOnEnter").boolValue = false;
            fightSo.ApplyModifiedPropertiesWithoutUndo();

            var go = new GameObject(name);
            go.transform.SetParent(fightGo.transform, false);
            var intro = go.AddComponent<BossIntroCutscene>();
            WireCutscene(intro, lines);
            BuilderUtils.SetRef(intro, "boss", dormant);
            BuilderUtils.SetRef(intro, "fight", fight);
            return intro;
        }

        /// <summary>Gives <paramref name="bot"/> a FriendFollower (following the scene's player), on or off.</summary>
        public static FriendFollower AddFollower(FriendBot bot, bool enabled)
        {
            if (bot == null) return null;
            var follower = bot.GetComponent<FriendFollower>();
            if (follower == null) follower = bot.gameObject.AddComponent<FriendFollower>();
            BuilderUtils.SetRef(follower, "player", Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include));
            follower.enabled = enabled;
            return follower;
        }

        /// <summary>Kruft's line when he dies in a stage ("ugh.. respawn.."), on the director.</summary>
        public static void AddDeathLine()
        {
            var director = Object.FindAnyObjectByType<StageDirector>(FindObjectsInactive.Include);
            if (director == null) return;
            BuilderUtils.SetRef(director, "deathLines", Lines("Player_Death", ("Speaker_Player", "ugh.. respawn..")));
            BuilderUtils.SetRef(director, "dialogue", EnsureDialogueBox());
        }

        /// <summary>Adds the death line to every stage scene (opens, edits, saves each; the open scene must be saved).</summary>
        [MenuItem("NRB/Stages/Add Death Line To All Stages")]
        public static void AddDeathLineToAllStages()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string activePath = active.path;
            foreach (var path in new[] { Stage1SceneBuilder.ScenePath, Stage2SceneBuilder.ScenePath, Stage3SceneBuilder.ScenePath, Stage4SceneBuilder.ScenePath })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AddDeathLine();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[NRB] Death line added to " + path);
            }
            if (!string.IsNullOrEmpty(activePath)) EditorSceneManager.OpenScene(activePath, OpenSceneMode.Single);
        }

        /// <summary>
        /// For every boss intro in the open scene: the other enemies under its fight's Enemies group become the boss's
        /// companions (dormant until the talk ends, then woken with him) and are added to the fight's enemy list (so
        /// the fight only clears when they're down too). Drop grunts under a boss fight's Enemies group, then run this.
        /// </summary>
        [MenuItem("NRB/Stages/Boss Fights: Grunts Wait For The Boss Intro")]
        public static void BossCompanionsMenu()
        {
            int total = 0;
            foreach (var intro in Object.FindObjectsByType<BossIntroCutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(intro);
                var boss = so.FindProperty("boss").objectReferenceValue as DormantEnemy;
                var fight = so.FindProperty("fight").objectReferenceValue as Encounter;
                if (fight == null) continue;
                var companions = new System.Collections.Generic.List<Object>();
                var all = new System.Collections.Generic.List<Object>();
                foreach (var enemy in fight.GetComponentsInChildren<EnemyController>(true))
                {
                    all.Add(enemy);
                    if (boss != null && enemy.gameObject == boss.gameObject) continue;
                    var dormant = enemy.GetComponent<DormantEnemy>();
                    if (dormant == null) dormant = enemy.gameObject.AddComponent<DormantEnemy>();
                    BuilderUtils.SetRef(dormant, "visual", enemy.transform.Find("Visual"));
                    companions.Add(dormant);
                }
                BuilderUtils.SetRefArray(intro, "companions", companions.ToArray());
                BuilderUtils.SetRefArray(fight, "enemies", all.ToArray());
                total += companions.Count;
                Debug.Log($"[NRB] {intro.name}: {companions.Count} companion(s) wait for the talk; the fight now counts {all.Count} enemies.");
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (total == 0) Debug.Log("[NRB] No extra enemies under any boss fight's Enemies group.");
        }

        public static void Save(UnityEngine.SceneManagement.Scene scene, string path)
        {
            BuilderUtils.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, path);
            SandboxSceneBuilder.AddToBuildSettings(path);
            Debug.Log("[NRB] Built " + path);
        }
    }
}
