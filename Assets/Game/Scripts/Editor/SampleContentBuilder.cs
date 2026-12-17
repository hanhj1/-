using System.IO;
using HookPlatformer.Config;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HookPlatformer.EditorTools
{
    /// <summary>
    /// 一键生成示例内容：图层、占位图、配置、预制体和示例场景。
    /// 可重复执行：已存在的配置、预制体和场景不会被覆盖。
    /// </summary>
    public static class SampleContentBuilder
    {
        private const string Root = "Assets/Game";
        private const string ConfigFolder = Root + "/Configs";
        private const string ArtFolder = Root + "/Art/Generated";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string SceneFolder = Root + "/Scenes";
        private const string ScenePath = SceneFolder + "/SampleScene.unity";

        // TagManager 中前 8 个图层是内置图层，用户图层从第 8 个开始。
        private const int FirstUserLayer = 8;

        [MenuItem("Tools/Platformer/Build Sample Content")]
        public static void BuildSampleContent()
        {
            EnsureFolders();

            int groundLayer = EnsureLayer("Ground");
            int playerLayer = EnsureLayer("Player");

            Sprite playerSprite = EnsurePlaceholderSprite("PlayerPlaceholder", 26, 52, new Color(0.3f, 0.85f, 1f));
            Sprite groundSprite = EnsurePlaceholderSprite("GroundPlaceholder", 32, 32, new Color(0.32f, 0.36f, 0.43f));
            Sprite platformSprite = EnsurePlaceholderSprite("PlatformPlaceholder", 32, 32, new Color(0.95f, 0.62f, 0.25f));
            Sprite hookTipSprite = EnsurePlaceholderSprite("HookTipPlaceholder", 32, 32, Color.white);
            // 占位图用白色，激活状态颜色由 Checkpoint 组件染色。
            Sprite checkpointSprite = EnsurePlaceholderSprite("CheckpointPlaceholder", 24, 48, Color.white);

            GameConfig config = EnsureConfigs(
                groundLayer, playerSprite, groundSprite, platformSprite, hookTipSprite);

            GameObject playerPrefab = EnsurePlayerPrefab(config, playerLayer);
            GameObject groundPrefab = EnsureBlockPrefab("GroundBlock", config, BlockType.Ground, groundLayer);
            GameObject platformPrefab = EnsureBlockPrefab("PlatformBlock", config, BlockType.Platform, groundLayer);
            GameObject checkpointPrefab = EnsureCheckpointPrefab(checkpointSprite);

            bool sceneExisted = BuildScene(config, playerPrefab, groundPrefab, platformPrefab, checkpointPrefab, false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);

            Debug.Log(sceneExisted
                ? "[SampleContentBuilder] 示例内容已就绪。示例场景已存在，未覆盖；如需重建请使用 Tools/Platformer/Rebuild Sample Scene。"
                : "[SampleContentBuilder] 示例内容生成完成。打开 " + ScenePath + " 后即可 Play。");
        }

        [MenuItem("Tools/Platformer/Rebuild Sample Scene")]
        public static void RebuildSampleScene()
        {
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigFolder + "/GameConfig.asset");
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/Player.prefab");
            GameObject groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/GroundBlock.prefab");
            GameObject platformPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/PlatformBlock.prefab");
            GameObject checkpointPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/Checkpoint.prefab");

            if (config == null || playerPrefab == null || groundPrefab == null || platformPrefab == null || checkpointPrefab == null)
            {
                Debug.LogWarning("[SampleContentBuilder] 缺少配置或预制体，请先执行 Tools/Platformer/Build Sample Content。");
                return;
            }

            BuildScene(config, playerPrefab, groundPrefab, platformPrefab, checkpointPrefab, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[SampleContentBuilder] 示例场景已重建：" + ScenePath);
        }

        /// <summary>
        /// 向当前打开的场景补充存档点配置：RespawnManager 与 Checkpoint，
        /// 不重建、不覆盖场景，也不重置已有配置与对象；不自动保存场景。
        /// </summary>
        [MenuItem("Tools/Platformer/Add Respawn Setup To Open Scene")]
        public static void AddRespawnSetupToOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("[SampleContentBuilder] 当前没有打开的场景，无法补充存档点。");
                return;
            }

            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigFolder + "/GameConfig.asset");
            if (config == null)
            {
                Debug.LogWarning("[SampleContentBuilder] 缺少 GameConfig.asset，请先执行 Tools/Platformer/Build Sample Content。");
                return;
            }

            bool changed = false;

            if (config.respawn == null)
            {
                RespawnConfig respawn = GetOrCreate<RespawnConfig>(ConfigFolder + "/RespawnConfig.asset", out _);
                config.respawn = respawn;
                EditorUtility.SetDirty(config);
                changed = true;
            }

            PlayerController player = Object.FindObjectOfType<PlayerController>();

            RespawnManager respawnManager = Object.FindObjectOfType<RespawnManager>();
            if (respawnManager == null)
            {
                GameFlowController flow = Object.FindObjectOfType<GameFlowController>();
                GameObject host = flow != null ? flow.gameObject : new GameObject("RespawnManager");
                respawnManager = host.AddComponent<RespawnManager>();
                SetObjectReference(respawnManager, "config", config);
                if (player != null)
                {
                    SetObjectReference(respawnManager, "player", player);
                }

                changed = true;
            }
            else
            {
                if (SetObjectReferenceIfNull(respawnManager, "config", config))
                {
                    changed = true;
                }

                if (player != null && SetObjectReferenceIfNull(respawnManager, "player", player))
                {
                    changed = true;
                }
            }

            if (Object.FindObjectsOfType<Checkpoint>().Length == 0)
            {
                Sprite checkpointSprite = EnsurePlaceholderSprite("CheckpointPlaceholder", 24, 48, Color.white);
                GameObject checkpointPrefab = EnsureCheckpointPrefab(checkpointSprite);
                GameObject checkpointObject = checkpointPrefab != null
                    ? PrefabUtility.InstantiatePrefab(checkpointPrefab) as GameObject
                    : null;
                if (checkpointObject != null)
                {
                    checkpointObject.name = "Checkpoint";
                    checkpointObject.transform.position = player != null ? player.transform.position : Vector3.zero;
                    changed = true;
                }
            }

            if (!changed)
            {
                Debug.Log("[SampleContentBuilder] 当前场景已包含 RespawnManager 与 Checkpoint，无需重复添加。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SampleContentBuilder] 已在当前场景补充 RespawnManager 与 Checkpoint。场景未自动保存，请确认后手动保存。");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(ConfigFolder);
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(SceneFolder);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 确保图层存在并返回其索引；没有空闲图层时返回 -1。
        /// </summary>
        private static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
            {
                return existing;
            }

            Object tagManagerAsset = AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset");
            SerializedObject tagManager = new SerializedObject(tagManagerAsset);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null || !layers.isArray)
            {
                Debug.LogWarning("[SampleContentBuilder] 无法访问 TagManager 的图层列表，请手动创建图层 " + layerName + "。");
                return -1;
            }

            for (int i = FirstUserLayer; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue))
                {
                    continue;
                }

                layer.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            Debug.LogWarning("[SampleContentBuilder] 没有空闲图层，请手动创建图层 " + layerName + "。");
            return -1;
        }

        private static Sprite EnsurePlaceholderSprite(string name, int width, int height, Color color)
        {
            string path = ArtFolder + "/" + name + ".png";

            if (!File.Exists(path))
            {
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[width * height];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = color;
                }

                texture.SetPixels(pixels);
                texture.Apply();

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[SampleContentBuilder] 无法读取贴图导入设置：" + path);
                return null;
            }

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spritePixelsPerUnit != 32f)
            {
                importer.spritePixelsPerUnit = 32f;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameConfig EnsureConfigs(int groundLayer, Sprite playerSprite, Sprite groundSprite,
            Sprite platformSprite, Sprite hookTipSprite)
        {
            CharacterConfig character = GetOrCreate<CharacterConfig>(ConfigFolder + "/CharacterConfig.asset", out bool characterCreated);
            GrappleConfig grapple = GetOrCreate<GrappleConfig>(ConfigFolder + "/GrappleConfig.asset", out _);
            InputConfig input = GetOrCreate<InputConfig>(ConfigFolder + "/InputConfig.asset", out _);
            CharacterArtConfig characterArt = GetOrCreate<CharacterArtConfig>(ConfigFolder + "/CharacterArtConfig.asset", out _);
            EnvironmentArtConfig environmentArt = GetOrCreate<EnvironmentArtConfig>(ConfigFolder + "/EnvironmentArtConfig.asset", out _);
            CameraScriptConfig cameraScript = GetOrCreate<CameraScriptConfig>(ConfigFolder + "/CameraScriptConfig.asset", out _);
            CameraConfig camera = GetOrCreate<CameraConfig>(ConfigFolder + "/CameraConfig.asset", out _);
            RespawnConfig respawn = GetOrCreate<RespawnConfig>(ConfigFolder + "/RespawnConfig.asset", out _);
            GameConfig game = GetOrCreate<GameConfig>(ConfigFolder + "/GameConfig.asset", out _);

            // 已存在的配置不重置数值，只补齐缺失的引用和图层。
            if (groundLayer >= 0)
            {
                int groundMask = 1 << groundLayer;
                if (character.solidLayerMask.value == 0)
                {
                    character.solidLayerMask = groundMask;
                }

                if (grapple.grappleLayerMask.value == 0)
                {
                    grapple.grappleLayerMask = groundMask;
                }
            }

            if (characterCreated)
            {
                character.showDebugHud = true;
            }

            if (characterArt.bodySprite == null)
            {
                characterArt.bodySprite = playerSprite;
            }

            if (characterArt.hookTipSprite == null)
            {
                characterArt.hookTipSprite = hookTipSprite;
            }

            if (environmentArt.groundSprite == null)
            {
                environmentArt.groundSprite = groundSprite;
            }

            if (environmentArt.platformSprite == null)
            {
                environmentArt.platformSprite = platformSprite;
            }

            if (game.character == null)
            {
                game.character = character;
            }

            if (game.grapple == null)
            {
                game.grapple = grapple;
            }

            if (game.input == null)
            {
                game.input = input;
            }

            if (game.characterArt == null)
            {
                game.characterArt = characterArt;
            }

            if (game.environmentArt == null)
            {
                game.environmentArt = environmentArt;
            }

            if (cameraScript.steps == null || cameraScript.steps.Length == 0)
            {
                cameraScript.steps = CreateDefaultCameraSteps();
            }

            if (camera.defaultScript == null)
            {
                camera.defaultScript = cameraScript;
            }

            if (game.camera == null)
            {
                game.camera = camera;
            }

            if (game.respawn == null)
            {
                game.respawn = respawn;
            }

            EditorUtility.SetDirty(character);
            EditorUtility.SetDirty(grapple);
            EditorUtility.SetDirty(input);
            EditorUtility.SetDirty(characterArt);
            EditorUtility.SetDirty(environmentArt);
            EditorUtility.SetDirty(cameraScript);
            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(respawn);
            EditorUtility.SetDirty(game);

            return game;
        }

        private static CameraScriptConfig.Step[] CreateDefaultCameraSteps()
        {
            return new[]
            {
                new CameraScriptConfig.Step
                {
                    position = new Vector2(-6f, 0f),
                    moveDuration = 1f,
                    holdDuration = 1f
                },
                new CameraScriptConfig.Step
                {
                    position = new Vector2(5f, 1f),
                    moveDuration = 1f,
                    holdDuration = 1f
                }
            };
        }

        private static T GetOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                created = false;
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            created = true;
            return asset;
        }

        private static GameObject EnsurePlayerPrefab(GameConfig config, int playerLayer)
        {
            string path = PrefabFolder + "/Player.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject player = new GameObject("Player");
            if (playerLayer >= 0)
            {
                player.layer = playerLayer;
            }

            SpriteRenderer sprite = player.AddComponent<SpriteRenderer>();
            if (config.characterArt != null)
            {
                sprite.sprite = config.characterArt.bodySprite;
            }

            BoxCollider2D box = player.AddComponent<BoxCollider2D>();
            if (config.character != null)
            {
                box.size = config.character.colliderSize;
                box.offset = config.character.colliderOffset;
            }

            SetConfig(player.AddComponent<PlayerController>(), config);
            SetConfig(player.AddComponent<GrappleHook>(), config);
            SetConfig(player.AddComponent<HookRopeView>(), config);
            SetConfig(player.AddComponent<PlayerDebugHUD>(), config);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(player, path);
            Object.DestroyImmediate(player);
            return prefab;
        }

        private static GameObject EnsureBlockPrefab(string name, GameConfig config, BlockType blockType, int groundLayer)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject block = new GameObject(name);
            if (groundLayer >= 0)
            {
                block.layer = groundLayer;
            }

            SpriteRenderer sprite = block.AddComponent<SpriteRenderer>();
            if (config.environmentArt != null)
            {
                sprite.sprite = blockType == BlockType.Ground
                    ? config.environmentArt.groundSprite
                    : config.environmentArt.platformSprite;
            }

            // BoxCollider2D 默认 1 x 1，通过 Transform.Scale 拉伸成任意长方形。
            block.AddComponent<BoxCollider2D>();

            EnvironmentArtBinder binder = block.AddComponent<EnvironmentArtBinder>();
            SetConfig(binder, config);
            binder.BlockType = blockType;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(block, path);
            Object.DestroyImmediate(block);
            return prefab;
        }

        private static GameObject EnsureCheckpointPrefab(Sprite checkpointSprite)
        {
            string path = PrefabFolder + "/Checkpoint.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject checkpoint = new GameObject("Checkpoint");
            SpriteRenderer sprite = checkpoint.AddComponent<SpriteRenderer>();
            sprite.sprite = checkpointSprite;
            sprite.sortingOrder = 1;
            checkpoint.AddComponent<Checkpoint>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(checkpoint, path);
            Object.DestroyImmediate(checkpoint);
            return prefab;
        }

        /// <summary>
        /// 把 GameConfig 写入组件上序列化的 config 字段。
        /// </summary>
        private static void SetConfig(Component component, GameConfig config)
        {
            SetObjectReference(component, "config", config);
        }

        private static void SetObjectReference(Component component, string fieldName, Object value)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning("[SampleContentBuilder] 找不到序列化字段：" + component.GetType().Name + "." + fieldName);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 仅在序列化字段为空时写入引用，返回是否发生了修改。
        /// </summary>
        private static bool SetObjectReferenceIfNull(Component component, string fieldName, Object value)
        {
            if (value == null)
            {
                return false;
            }

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogWarning("[SampleContentBuilder] 找不到序列化字段：" + component.GetType().Name + "." + fieldName);
                return false;
            }

            if (property.objectReferenceValue != null)
            {
                return false;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>
        /// 创建示例场景。返回 true 表示场景已存在且未覆盖。
        /// </summary>
        private static bool BuildScene(GameConfig config, GameObject playerPrefab, GameObject groundPrefab,
            GameObject platformPrefab, GameObject checkpointPrefab, bool overwrite)
        {
            if (!overwrite && File.Exists(ScenePath))
            {
                return true;
            }

            // 以 Additive 方式创建，避免替换用户当前打开的场景。
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            // 目标场景若仍在编辑器中打开，先关闭旧场景，否则无法将新场景保存到同一路径。
            CloseLoadedSceneAtPath(ScenePath);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 1f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(27f / 255f, 36f / 255f, 48f / 255f);
            cameraObject.AddComponent<AudioListener>();

            CameraController cameraController = cameraObject.AddComponent<CameraController>();
            SetConfig(cameraController, config);
            SceneManager.MoveGameObjectToScene(cameraObject, scene);

            Place(groundPrefab, scene, "Ground", new Vector3(0f, -3f, 0f), new Vector3(30f, 1f, 1f));
            Place(platformPrefab, scene, "Platform A", new Vector3(-6f, -0.5f, 0f), new Vector3(4f, 0.5f, 1f));
            Place(platformPrefab, scene, "Platform B", new Vector3(5f, 1.5f, 0f), new Vector3(3f, 0.5f, 1f));
            GameObject playerInstance = Place(playerPrefab, scene, "Player", new Vector3(0f, -1.5f, 0f), Vector3.one);

            SetObjectReference(cameraController, "followTarget", playerInstance.transform);

            GameObject flowObject = new GameObject("GameFlow");
            GameFlowController flowController = flowObject.AddComponent<GameFlowController>();
            SetConfig(flowController, config);
            SetObjectReference(flowController, "player", playerInstance.GetComponent<PlayerController>());
            SetObjectReference(flowController, "cameraController", cameraController);

            RespawnManager respawnManager = flowObject.AddComponent<RespawnManager>();
            SetConfig(respawnManager, config);
            SetObjectReference(respawnManager, "player", playerInstance.GetComponent<PlayerController>());
            SceneManager.MoveGameObjectToScene(flowObject, scene);

            Place(checkpointPrefab, scene, "Checkpoint A", new Vector3(-8f, -1.7f, 0f), Vector3.one);
            Place(checkpointPrefab, scene, "Checkpoint B", new Vector3(8f, -1.7f, 0f), Vector3.one);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);

            // 若重建时关闭的是唯一打开的场景，重新打开新场景，避免编辑器中没有已加载场景。
            if (SceneManager.sceneCount == 0)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            return false;
        }

        private static void CloseLoadedSceneAtPath(string path)
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene openScene = SceneManager.GetSceneAt(i);
                if (openScene.isLoaded && openScene.path == path)
                {
                    EditorSceneManager.CloseScene(openScene, true);
                }
            }
        }

        private static GameObject Place(GameObject prefab, Scene scene, string name, Vector3 position, Vector3 scale)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            instance.name = name;
            instance.transform.position = position;
            instance.transform.localScale = scale;
            SceneManager.MoveGameObjectToScene(instance, scene);
            return instance;
        }
    }
}
