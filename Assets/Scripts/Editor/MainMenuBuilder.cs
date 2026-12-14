using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Tools > Molten Revolver > Build Main Menu
/// Sets up the button sprites, the font assets, the StyledButton prefabs,
/// the Splash / MainMenu / Game scenes and the Build Profiles scene list.
/// Safe to run again, for example after adding the fonts.
/// </summary>
public static class MainMenuBuilder
{
    private const string ArtDir = "Assets/Art/UI";
    private const string FontsDir = "Assets/Fonts";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string ScenesDir = "Assets/Scenes";
    private const string AudioDir = "Assets/Audio";
    private const string GameArtDir = "Assets/Art/Game";
    private const string GamePrefabsDir = "Assets/Prefabs/Game";
    private const string IntroClipPath = "Assets/Audio/WildWestIntro.wav";
    private const string GunshotClipPath = "Assets/Audio/GunshotRevolver.wav";

    // Basic Latin plus the Turkish letters, so nothing shows up as a square.
    private const string FontCharacters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·ÇĞİÖŞÜçğıöşü";

    private static readonly Color Parchment = Hex("#EDE2C8");
    private static readonly Color Gunsmoke = Hex("#231A16");
    private static readonly Color Brass = Hex("#D3A23D");
    private static readonly Color WantedRed = Hex("#B3262A");

    // Sprite borders for 9-slicing, in pixels of the 2x sprites: left, bottom, right, top.
    private static readonly (string file, Vector4 border, int maxSize)[] SpriteSpecs =
    {
        ("UI_Button_Primary_Normal", new Vector4(28, 40, 40, 28), 512),
        ("UI_Button_Primary_Hover", new Vector4(28, 40, 40, 28), 512),
        ("UI_Button_Primary_Pressed", new Vector4(38, 32, 32, 38), 512),
        ("UI_Button_Primary_Disabled", new Vector4(28, 40, 40, 28), 512),
        ("UI_Button_Secondary_Normal", new Vector4(28, 40, 40, 28), 512),
        ("UI_Button_Secondary_Hover", new Vector4(28, 40, 40, 28), 512),
        ("UI_Button_Secondary_Pressed", new Vector4(38, 32, 32, 38), 512),
        ("UI_Button_Secondary_Disabled", new Vector4(28, 40, 40, 28), 512),
        ("UI_Bar_Fill", Vector4.zero, 32),
        ("UI_Slider_Handle", Vector4.zero, 128),
        ("UI_Panel_Settings", Vector4.zero, 1024),
    };

    [MenuItem("Tools/Molten Revolver/Build Main Menu")]
    public static void Build()
    {
        if (!PrepareAssets(out TMP_FontAsset display, out TMP_FontAsset body, out GameObject textButton))
        {
            return;
        }

        EnsureSceneWithCamera("Game");
        if (!BuildMainMenuScene(textButton, display, body))
        {
            return;
        }
        SetBuildOrder();
        Debug.Log("[MainMenuBuilder] Main menu built: Assets/Scenes/MainMenu.unity.");
    }

    [MenuItem("Tools/Molten Revolver/Build Splash Screen")]
    public static void BuildSplash()
    {
        if (!PrepareAssets(out TMP_FontAsset display, out TMP_FontAsset body, out _))
        {
            return;
        }

        EnsureSceneWithCamera("Game");
        if (!BuildSplashScene(display))
        {
            return;
        }
        SetBuildOrder();
        Debug.Log("[MainMenuBuilder] Splash built: Assets/Scenes/Splash.unity. Press Play in it to try the whole sequence.");
    }

    [MenuItem("Tools/Molten Revolver/Build Game Scene")]
    public static void BuildGame()
    {
        if (!PrepareAssets(out TMP_FontAsset display, out TMP_FontAsset body, out GameObject textButton))
        {
            return;
        }

        EnsureFolder(GameArtDir);
        EnsureFolder(GamePrefabsDir);
        ConfigureGameSprites();
        Material unlit = GetOrCreateUnlitSpriteMaterial();
        Bullet bullet = CreateBulletPrefab(unlit);
        Enemy enemy = CreateEnemyPrefab(unlit);
        if (!BuildGameScene(display, body, textButton, unlit, bullet, enemy))
        {
            return;
        }
        SetBuildOrder();
        Debug.Log("[MainMenuBuilder] Game greybox built: Assets/Scenes/Game.unity.");
    }

    // Leftovers from earlier versions that nothing uses any more.
    private static readonly string[] UnusedAssets =
    {
        "Assets/Scenes/SampleScene.unity",
        "Assets/Art/MainMenuPoster.jpg",
        "Assets/Art/UI/UI_Panel_Frame.png",
    };

    [MenuItem("Tools/Molten Revolver/Tidy Unused Assets")]
    public static void TidyUnusedAssets()
    {
        string[] existing = UnusedAssets.Where(p => AssetDatabase.LoadMainAssetAtPath(p) != null).ToArray();
        if (existing.Length == 0)
        {
            Debug.Log("[MainMenuBuilder] Nothing to tidy.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Tidy Unused Assets",
                "Move these unused files to the Recycle Bin?\n\n" + string.Join("\n", existing), "Move to Recycle Bin", "Cancel"))
        {
            return;
        }
        var failed = new System.Collections.Generic.List<string>();
        AssetDatabase.MoveAssetsToTrash(existing, failed);
        Debug.Log($"[MainMenuBuilder] Moved {existing.Length - failed.Count} unused file(s) to the Recycle Bin."
                  + (failed.Count > 0 ? " Could not move: " + string.Join(", ", failed) : ""));
    }

    private static bool PrepareAssets(out TMP_FontAsset display, out TMP_FontAsset body, out GameObject textButton)
    {
        display = null;
        body = null;
        textButton = null;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || !TmpEssentialsReady())
        {
            return false;
        }

        EnsureFolder(ArtDir);
        EnsureFolder(FontsDir);
        EnsureFolder(PrefabsDir);
        EnsureFolder(ScenesDir);
        EnsureFolder(AudioDir);

        ConfigureSprites();
        ConfigureAudio();

        body = GetOrCreateFontAsset("ZillaSlab-Bold") ?? GetOrCreateFontAsset("ZillaSlab");
        display = GetOrCreateFontAsset("Rye");
        if (body == null || display == null)
        {
            Debug.LogWarning("[MainMenuBuilder] Rye and/or Zilla Slab not found in Assets/Fonts. Using the TextMesh Pro default font for now.");
        }
        body = body != null ? body : TMP_Settings.defaultFontAsset;
        display = display != null ? display : body;

        CreateButtonPrefab("StyledButton", "Primary", body, Parchment, Gunsmoke);
        CreateButtonPrefab("StyledButtonSecondary", "Secondary", body, Gunsmoke, Gunsmoke);
        textButton = CreateTextButtonPrefab("TextButton", display);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static void SetBuildOrder()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{ScenesDir}/Splash.unity", true),
            new EditorBuildSettingsScene($"{ScenesDir}/MainMenu.unity", true),
            new EditorBuildSettingsScene($"{ScenesDir}/Game.unity", true),
        };
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureAudio()
    {
        ConfigureClip(IntroClipPath, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis);
        ConfigureClip(GunshotClipPath, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM);
    }

    private static void ConfigureClip(string path, AudioClipLoadType loadType, AudioCompressionFormat format)
    {
        if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
        {
            Debug.LogWarning($"[MainMenuBuilder] Missing audio: {path}");
            return;
        }
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (settings.loadType == loadType && settings.compressionFormat == format)
        {
            return;
        }
        settings.loadType = loadType;
        settings.compressionFormat = format;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------ setup

    private static bool TmpEssentialsReady()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0 && TMP_Settings.defaultFontAsset != null)
        {
            return true;
        }

        System.Type importer = System.Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.TextMeshPro.Editor");
        MethodInfo import = importer?.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static);
        if (import != null && import.GetParameters().Length == 3)
        {
            import.Invoke(null, new object[] { true, false, false });
            Debug.Log("[MainMenuBuilder] Importing TextMesh Pro Essentials. When the import finishes, run Tools > Molten Revolver > Build Main Menu again.");
        }
        else
        {
            Debug.LogWarning("[MainMenuBuilder] Import TextMesh Pro Essentials (Window > TextMeshPro > Import TMP Essential Resources), then run the builder again.");
        }
        return false;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void ConfigureSprites()
    {
        foreach (var (file, border, maxSize) in SpriteSpecs)
        {
            string path = $"{ArtDir}/{file}.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                Debug.LogWarning($"[MainMenuBuilder] Missing sprite: {path}");
                continue;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maxSize;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteBorder = border;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{file}.png");

    private static TMP_FontAsset GetOrCreateFontAsset(string fileStart)
    {
        string fontPath = AssetDatabase.FindAssets("t:Font", new[] { FontsDir })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => !p.EndsWith(".asset"))
            .OrderBy(p => p.Length)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).Replace(" ", "")
                .StartsWith(fileStart, System.StringComparison.OrdinalIgnoreCase));
        if (fontPath == null)
        {
            return null;
        }

        string assetName = Path.GetFileNameWithoutExtension(fontPath).Replace("-", "").Replace(" ", "") + "_SDF";
        string assetPath = $"{FontsDir}/{assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
        if (fontAsset == null)
        {
            Debug.LogWarning($"[MainMenuBuilder] Could not create a font asset from {fontPath}.");
            return null;
        }

        fontAsset.name = assetName;
        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.atlasTextures != null)
        {
            foreach (Texture2D atlas in fontAsset.atlasTextures.Where(t => t != null))
            {
                atlas.name = assetName + "_Atlas";
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            }
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = assetName + "_Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        fontAsset.TryAddCharacters(FontCharacters, out string missing);
        if (!string.IsNullOrEmpty(missing))
        {
            Debug.LogWarning($"[MainMenuBuilder] {assetName} has no glyphs for: {missing}");
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    // ------------------------------------------------------------------ prefabs

    private static GameObject CreateButtonPrefab(string prefabName, string kind, TMP_FontAsset font, Color textColour, Color hoverTextColour)
    {
        var root = new GameObject(prefabName, typeof(RectTransform), typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button), typeof(ButtonPunch), typeof(ButtonLabelStates));
        ((RectTransform)root.transform).sizeDelta = new Vector2(440f, 128f);

        var image = root.GetComponent<UnityEngine.UI.Image>();
        image.sprite = LoadSprite($"UI_Button_{kind}_Normal");
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.fillCenter = true;

        var button = root.GetComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
        button.spriteState = new UnityEngine.UI.SpriteState
        {
            highlightedSprite = LoadSprite($"UI_Button_{kind}_Hover"),
            pressedSprite = LoadSprite($"UI_Button_{kind}_Pressed"),
            selectedSprite = null,
            disabledSprite = LoadSprite($"UI_Button_{kind}_Disabled"),
        };

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(root.transform, false);
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 22f);
        labelRect.offsetMax = new Vector2(-24f, -16f);

        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = "BUTTON";
        label.font = font;
        label.fontSize = 46f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 24f;
        label.fontSizeMax = 46f;
        label.characterSpacing = 6f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = textColour;
        label.raycastTarget = false;

        root.GetComponent<ButtonLabelStates>().Configure(label, textColour, hoverTextColour);
        root.AddComponent<ButtonSound>().Configure(AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotClipPath));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/{prefabName}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateTextButtonPrefab(string prefabName, TMP_FontAsset font)
    {
        var root = new GameObject(prefabName, typeof(RectTransform), typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button), typeof(ButtonPunch), typeof(ButtonLabelStates));
        ((RectTransform)root.transform).sizeDelta = new Vector2(480f, 96f);

        // Invisible hit area, so the whole row is clickable and not just the letters.
        var hitArea = root.GetComponent<UnityEngine.UI.Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);

        var button = root.GetComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hitArea;
        button.transition = UnityEngine.UI.Selectable.Transition.None;

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(root.transform, false);
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = "BUTTON";
        label.font = font;
        label.fontSize = 60f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 30f;
        label.fontSizeMax = 60f;
        label.characterSpacing = 6f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Gunsmoke;
        label.raycastTarget = false;

        root.GetComponent<ButtonLabelStates>().Configure(label, Gunsmoke, Brass, Vector2.zero, true);
        root.AddComponent<ButtonSound>().Configure(AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotClipPath));

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/{prefabName}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ------------------------------------------------------------------ scenes

    private static void EnsureSceneWithCamera(string sceneName)
    {
        string path = $"{ScenesDir}/{sceneName}.unity";
        if (!File.Exists(path))
        {
            var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(Parchment);
            EditorSceneManager.SaveScene(newScene, path);
            return;
        }

        // Older placeholder scenes had no AudioListener, so nothing could be heard in them.
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (Object.FindAnyObjectByType<AudioListener>() == null)
        {
            Camera camera = Object.FindAnyObjectByType<Camera>();
            if (camera != null)
            {
                camera.gameObject.AddComponent<AudioListener>();
                EditorSceneManager.SaveScene(scene);
            }
        }
    }

    private static Camera CreateCamera(Color background)
    {
        var cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        return camera;
    }

    private static Transform CreateCanvas(string objectName)
    {
        var canvasObject = new GameObject(objectName, typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvasObject.transform;
    }

    private static void CreateTitle(Transform parent, TMP_FontAsset display, Color titleColour, Color subtitleColour)
    {
        var title = CreateText("TitleText", parent, "MOLTEN\n<color=#B3262A>REVOLVER</color>", display, 150f, titleColour, TextAlignmentOptions.Top);
        title.lineSpacing = -18f;
        title.characterSpacing = 4f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 80f;
        title.fontSizeMax = 150f;
        var titleTextRect = title.rectTransform;
        titleTextRect.anchorMin = new Vector2(0f, 1f);
        titleTextRect.anchorMax = new Vector2(1f, 1f);
        titleTextRect.pivot = new Vector2(0.5f, 1f);
        titleTextRect.sizeDelta = new Vector2(0f, 300f);
        titleTextRect.anchoredPosition = Vector2.zero;

        var subtitle = CreateText("SubtitleText", parent, "AT THE GATES OF DAWN", display, 44f, subtitleColour, TextAlignmentOptions.Bottom);
        subtitle.characterSpacing = 10f;
        subtitle.enableAutoSizing = true;
        subtitle.fontSizeMin = 24f;
        subtitle.fontSizeMax = 44f;
        var subtitleRect = subtitle.rectTransform;
        subtitleRect.anchorMin = new Vector2(0f, 0f);
        subtitleRect.anchorMax = new Vector2(1f, 0f);
        subtitleRect.pivot = new Vector2(0.5f, 0f);
        subtitleRect.sizeDelta = new Vector2(0f, 70f);
        subtitleRect.anchoredPosition = new Vector2(0f, 10f);
    }

    private static bool BuildSplashScene(TMP_FontAsset display)
    {
        string path = $"{ScenesDir}/Splash.unity";
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Build Splash Screen",
                "Assets/Scenes/Splash.unity already exists. Replace it with a freshly built one?", "Replace", "Cancel"))
        {
            return false;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(Color.black);
        Transform canvas = CreateCanvas("SplashCanvas");

        var background = CreateImage("Background", canvas, Color.black, null);
        Stretch(background.rectTransform, 0f);

        // Logo: title + subtitle, faded and scaled in by SplashScreen
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(CanvasGroup));
        logo.transform.SetParent(canvas, false);
        var logoRect = (RectTransform)logo.transform;
        logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.sizeDelta = new Vector2(1100f, 380f);
        logoRect.anchoredPosition = new Vector2(0f, 110f);
        CreateTitle(logoRect, display, Parchment, Brass);

        // Loading bar: Wanted Red fill over a faint track
        Sprite barSprite = LoadSprite("UI_Bar_Fill");
        var bar = new GameObject("LoadingBar", typeof(RectTransform), typeof(CanvasGroup));
        bar.transform.SetParent(canvas, false);
        var barRect = (RectTransform)bar.transform;
        barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0.5f);
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.sizeDelta = new Vector2(820f, 30f);
        barRect.anchoredPosition = new Vector2(0f, -250f);

        var track = CreateImage("BarTrack", barRect, new Color(Parchment.r, Parchment.g, Parchment.b, 0.12f), barSprite);
        Stretch(track.rectTransform, 0f);
        var fill = CreateImage("BarFill", barRect, WantedRed, barSprite);
        fill.type = UnityEngine.UI.Image.Type.Filled;
        fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        Stretch(fill.rectTransform, 0f);

        var loadingLabel = CreateText("LoadingText", barRect, "LOADING", display, 26f,
            new Color(Parchment.r, Parchment.g, Parchment.b, 0.6f), TextAlignmentOptions.Bottom);
        loadingLabel.characterSpacing = 12f;
        var loadingRect = loadingLabel.rectTransform;
        loadingRect.anchorMin = new Vector2(0f, 1f);
        loadingRect.anchorMax = new Vector2(1f, 1f);
        loadingRect.pivot = new Vector2(0.5f, 0f);
        loadingRect.sizeDelta = new Vector2(0f, 40f);
        loadingRect.anchoredPosition = new Vector2(0f, 14f);

        // Fade to black on top of everything
        var fade = CreateImage("FadeOverlay", canvas, new Color(0f, 0f, 0f, 0f), null);
        Stretch(fade.rectTransform, 0f);

        var controller = new GameObject("SplashController", typeof(SplashScreen));
        controller.GetComponent<SplashScreen>().Configure(logo.GetComponent<CanvasGroup>(), bar.GetComponent<CanvasGroup>(),
            fill, fade, AssetDatabase.LoadAssetAtPath<AudioClip>(IntroClipPath));

        EditorSceneManager.SaveScene(scene, path);
        return true;
    }

    private static bool BuildMainMenuScene(GameObject buttonPrefab, TMP_FontAsset display, TMP_FontAsset body)
    {
        string path = $"{ScenesDir}/MainMenu.unity";
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Build Main Menu",
                "Assets/Scenes/MainMenu.unity already exists. Replace it with a freshly built one?", "Replace", "Cancel"))
        {
            return false;
        }

        GameObject settingsPrefab = CreateSettingsPanelPrefab(display, buttonPrefab);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(Parchment);

        // Canvas
        var canvasObject = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasObject.transform;

        // Background
        var background = CreateImage("Background", canvas, Parchment, null);
        Stretch(background.rectTransform, 0f);

        // Title (breathes)
        var titleGroup = new GameObject("TitleGroup", typeof(RectTransform), typeof(TitleBreathe));
        titleGroup.transform.SetParent(canvas, false);
        var titleRect = (RectTransform)titleGroup.transform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(1100f, 380f);
        titleRect.anchoredPosition = new Vector2(0f, -100f - 190f);

        var title = CreateText("TitleText", titleRect, "MOLTEN\n<color=#B3262A>REVOLVER</color>", display, 150f, Gunsmoke, TextAlignmentOptions.Top);
        title.lineSpacing = -18f;
        title.characterSpacing = 4f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 80f;
        title.fontSizeMax = 150f;
        var titleTextRect = title.rectTransform;
        titleTextRect.anchorMin = new Vector2(0f, 1f);
        titleTextRect.anchorMax = new Vector2(1f, 1f);
        titleTextRect.pivot = new Vector2(0.5f, 1f);
        titleTextRect.sizeDelta = new Vector2(0f, 300f);
        titleTextRect.anchoredPosition = Vector2.zero;

        var subtitle = CreateText("SubtitleText", titleRect, "AT THE GATES OF DAWN", display, 44f, Gunsmoke, TextAlignmentOptions.Bottom);
        subtitle.characterSpacing = 10f;
        subtitle.enableAutoSizing = true;
        subtitle.fontSizeMin = 24f;
        subtitle.fontSizeMax = 44f;
        var subtitleRect = subtitle.rectTransform;
        subtitleRect.anchorMin = new Vector2(0f, 0f);
        subtitleRect.anchorMax = new Vector2(1f, 0f);
        subtitleRect.pivot = new Vector2(0.5f, 0f);
        subtitleRect.sizeDelta = new Vector2(0f, 70f);
        subtitleRect.anchoredPosition = new Vector2(0f, 10f);

        // Buttons
        var column = new GameObject("ButtonColumn", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
        column.transform.SetParent(canvas, false);
        var columnRect = (RectTransform)column.transform;
        columnRect.anchorMin = columnRect.anchorMax = new Vector2(0.5f, 1f);
        columnRect.pivot = new Vector2(0.5f, 1f);
        columnRect.sizeDelta = new Vector2(480f, 3 * 96f + 2 * 18f);
        columnRect.anchoredPosition = new Vector2(0f, -540f);
        var layout = column.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var play = CreateButton(buttonPrefab, columnRect, "PlayButton", "PLAY");
        var settings = CreateButton(buttonPrefab, columnRect, "SettingsButton", "SETTINGS");
        var quit = CreateButton(buttonPrefab, columnRect, "QuitButton", "QUIT");

        // Settings panel (hidden until SETTINGS is clicked)
        var settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas);
        settingsInstance.name = "SettingsPanel";

        // Version label
        var version = CreateText("VersionText", canvas, "v0.1", body, 24f, new Color(Gunsmoke.r, Gunsmoke.g, Gunsmoke.b, 0.6f), TextAlignmentOptions.BottomLeft);
        var versionRect = version.rectTransform;
        versionRect.anchorMin = versionRect.anchorMax = Vector2.zero;
        versionRect.pivot = Vector2.zero;
        versionRect.sizeDelta = new Vector2(300f, 40f);
        versionRect.anchoredPosition = new Vector2(150f, 60f);

        // Fade in from black (the Splash fades out to black)
        // Hidden while editing; ScreenFader turns it on (black) when the scene starts.
        var fadeIn = CreateImage("FadeOverlay", canvas, new Color(0f, 0f, 0f, 0f), null);
        Stretch(fadeIn.rectTransform, 0f);
        fadeIn.gameObject.SetActive(false);

        // Logic
        var controller = new GameObject("MainMenuController", typeof(MainMenu), typeof(ScreenFader));
        controller.GetComponent<MainMenu>().Configure(play, settings, quit, settingsInstance.GetComponent<SettingsPanel>());
        controller.GetComponent<ScreenFader>().Configure(fadeIn);

        // Input: this project uses the Input System package only
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        EditorSceneManager.SaveScene(scene, path);
        return true;
    }

    // ------------------------------------------------------------------ game greybox

    private static void ConfigureGameSprites()
    {
        foreach (string file in new[] { "Player_Square", "Enemy_Triangle", "Bullet_Circle" })
        {
            string path = $"{GameArtDir}/{file}.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                Debug.LogWarning($"[MainMenuBuilder] Missing sprite: {path}");
                continue;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 128;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadGameSprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{GameArtDir}/{file}.png");

    // Unlit, so the white shapes stay pure white without any 2D lights in the scene.
    private static Material GetOrCreateUnlitSpriteMaterial()
    {
        string path = $"{GameArtDir}/SpriteUnlit.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            return material;
        }
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Bullet CreateBulletPrefab(Material unlit)
    {
        var bullet = new GameObject("Bullet", typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Bullet));
        var sprite = bullet.GetComponent<SpriteRenderer>();
        sprite.sprite = LoadGameSprite("Bullet_Circle");
        sprite.sharedMaterial = unlit;
        sprite.sortingOrder = 1;
        var body = bullet.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var collider = bullet.GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.12f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(bullet, $"{GamePrefabsDir}/Bullet.prefab");
        Object.DestroyImmediate(bullet);
        return prefab.GetComponent<Bullet>();
    }

    private static Enemy CreateEnemyPrefab(Material unlit)
    {
        var enemy = new GameObject("Enemy", typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Enemy));
        var sprite = enemy.GetComponent<SpriteRenderer>();
        sprite.sprite = LoadGameSprite("Enemy_Triangle");
        sprite.sharedMaterial = unlit;
        var body = enemy.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var collider = enemy.GetComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.26f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, $"{GamePrefabsDir}/Enemy.prefab");
        Object.DestroyImmediate(enemy);
        return prefab.GetComponent<Enemy>();
    }

    private static bool BuildGameScene(TMP_FontAsset display, TMP_FontAsset body, GameObject textButton, Material unlit, Bullet bulletPrefab, Enemy enemyPrefab)
    {
        string path = $"{ScenesDir}/Game.unity";
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Build Game Scene",
                "Assets/Scenes/Game.unity already exists. Replace it with a freshly built one?", "Replace", "Cancel"))
        {
            return false;
        }

        GameObject settingsPrefab = CreateSettingsPanelPrefab(display, textButton);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera camera = CreateCamera(Color.black);
        camera.orthographicSize = 6f;

        // Player: the white square
        var player = new GameObject("Player", typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlayerController));
        var playerSprite = player.GetComponent<SpriteRenderer>();
        playerSprite.sprite = LoadGameSprite("Player_Square");
        playerSprite.sharedMaterial = unlit;
        playerSprite.sortingOrder = 2;
        var playerBody = player.GetComponent<Rigidbody2D>();
        playerBody.bodyType = RigidbodyType2D.Kinematic;
        playerBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        var playerCollider = player.GetComponent<BoxCollider2D>();
        playerCollider.isTrigger = true;
        playerCollider.size = new Vector2(0.56f, 0.56f);
        var playerController = player.GetComponent<PlayerController>();
        playerController.Configure(bulletPrefab, AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotClipPath));

        // HUD
        Transform canvas = CreateCanvas("HUDCanvas");
        var hud = canvas.gameObject.AddComponent<GameHUD>();
        Color white = Color.white;

        var health = CreateText("HealthText", canvas, "HEALTH 3", body, 40f, white, TextAlignmentOptions.TopLeft);
        PlaceCorner(health.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -40f));
        var wave = CreateText("WaveText", canvas, "WAVE 1/5", body, 40f, white, TextAlignmentOptions.Top);
        PlaceCorner(wave.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f));
        var score = CreateText("ScoreText", canvas, "SCORE 0", body, 40f, white, TextAlignmentOptions.TopRight);
        PlaceCorner(score.rectTransform, new Vector2(1f, 1f), new Vector2(-60f, -40f));

        var banner = new GameObject("WaveBanner", typeof(RectTransform), typeof(CanvasGroup));
        banner.transform.SetParent(canvas, false);
        var bannerRect = (RectTransform)banner.transform;
        bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.sizeDelta = new Vector2(1400f, 160f);
        bannerRect.anchoredPosition = new Vector2(0f, 200f);
        var bannerText = CreateText("BannerText", bannerRect, "WAVE 1", display, 96f, white, TextAlignmentOptions.Center);
        bannerText.characterSpacing = 8f;
        Stretch(bannerText.rectTransform, 0f);

        var end = new GameObject("EndScreen", typeof(RectTransform), typeof(CanvasGroup));
        end.transform.SetParent(canvas, false);
        Stretch((RectTransform)end.transform, 0f);
        var endGroup = end.GetComponent<CanvasGroup>();
        endGroup.blocksRaycasts = false;
        var endShade = CreateImage("Shade", end.transform, new Color(0f, 0f, 0f, 0.6f), null);
        Stretch(endShade.rectTransform, 0f);
        var endTitle = CreateText("EndTitleText", end.transform, "YOU SURVIVED", display, 120f, white, TextAlignmentOptions.Center);
        var endTitleRect = endTitle.rectTransform;
        endTitleRect.anchorMin = endTitleRect.anchorMax = new Vector2(0.5f, 0.5f);
        endTitleRect.sizeDelta = new Vector2(1600f, 160f);
        endTitleRect.anchoredPosition = new Vector2(0f, 80f);
        var endHint = CreateText("EndHintText", end.transform, "SCORE 0", body, 36f, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Top);
        endHint.lineSpacing = 20f;
        var endHintRect = endHint.rectTransform;
        endHintRect.anchorMin = endHintRect.anchorMax = new Vector2(0.5f, 0.5f);
        endHintRect.sizeDelta = new Vector2(1600f, 140f);
        endHintRect.anchoredPosition = new Vector2(0f, -60f);

        hud.Configure(health, wave, score, banner.GetComponent<CanvasGroup>(), bannerText, endGroup, endTitle, endHint);
        // Hidden in the editor too; GameHUD fades them in when needed.
        banner.GetComponent<CanvasGroup>().alpha = 0f;
        endGroup.alpha = 0f;

        // Pause menu (Esc), then the Settings panel above it
        PauseMenu pauseMenu = CreatePauseMenu(canvas, display, textButton);
        var settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas);
        settingsInstance.name = "SettingsPanel";
        var settingsPanel = settingsInstance.GetComponent<SettingsPanel>();
        var settingsSerialized = new SerializedObject(settingsPanel);
        settingsSerialized.FindProperty("closeWithEscape").boolValue = false; // Esc goes through the pause menu here
        settingsSerialized.ApplyModifiedProperties();
        var pauseSerialized = new SerializedObject(pauseMenu);
        pauseSerialized.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
        pauseSerialized.ApplyModifiedProperties();

        // Fade in from black, like the Main Menu
        var fadeIn = CreateImage("FadeOverlay", canvas, new Color(0f, 0f, 0f, 0f), null);
        Stretch(fadeIn.rectTransform, 0f);
        fadeIn.gameObject.SetActive(false);

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var manager = new GameObject("GameManager", typeof(GameManager), typeof(ScreenFader));
        manager.GetComponent<GameManager>().Configure(playerController, enemyPrefab, hud, pauseMenu);
        manager.GetComponent<ScreenFader>().Configure(fadeIn);

        EditorSceneManager.SaveScene(scene, path);
        return true;
    }

    private static PauseMenu CreatePauseMenu(Transform canvas, TMP_FontAsset display, GameObject textButton)
    {
        var root = new GameObject("PauseMenu", typeof(RectTransform), typeof(CanvasGroup), typeof(PauseMenu));
        root.transform.SetParent(canvas, false);
        var rootRect = (RectTransform)root.transform;
        Stretch(rootRect, 0f);
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var dim = CreateImage("Dim", rootRect, new Color(0f, 0f, 0f, 0.6f), null);
        Stretch(dim.rectTransform, 0f);
        dim.raycastTarget = true;

        var parchment = CreateImage("Parchment", rootRect, Color.white, LoadSprite("UI_Panel_Settings"));
        parchment.raycastTarget = true;
        parchment.preserveAspect = true;
        var panelRect = parchment.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(640f, 812f);
        panelRect.anchoredPosition = Vector2.zero;

        var title = CreateText("TitleText", panelRect, "PAUSED", display, 72f, Gunsmoke, TextAlignmentOptions.Center);
        title.characterSpacing = 6f;
        var titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 100f);
        titleRect.anchoredPosition = new Vector2(0f, -90f);

        var column = new GameObject("ButtonColumn", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
        column.transform.SetParent(panelRect, false);
        var columnRect = (RectTransform)column.transform;
        columnRect.anchorMin = columnRect.anchorMax = new Vector2(0.5f, 0.5f);
        columnRect.pivot = new Vector2(0.5f, 0.5f);
        columnRect.sizeDelta = new Vector2(480f, 3 * 96f + 2 * 24f);
        columnRect.anchoredPosition = new Vector2(0f, -50f);
        var layout = column.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var resume = CreateButton(textButton, columnRect, "ResumeButton", "RESUME");
        var settings = CreateButton(textButton, columnRect, "SettingsButton", "SETTINGS");
        var mainMenu = CreateButton(textButton, columnRect, "MainMenuButton", "MAIN MENU");

        var pauseMenu = root.GetComponent<PauseMenu>();
        pauseMenu.Configure(group, panelRect, resume, settings, mainMenu, null);
        root.SetActive(false);
        return pauseMenu;
    }

    private static void PlaceCorner(RectTransform rect, Vector2 anchor, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = new Vector2(500f, 60f);
        rect.anchoredPosition = position;
    }

    // ------------------------------------------------------------------ settings panel

    private static GameObject CreateSettingsPanelPrefab(TMP_FontAsset display, GameObject textButtonPrefab)
    {
        var root = new GameObject("SettingsPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(SettingsPanel));
        var rootRect = (RectTransform)root.transform;
        Stretch(rootRect, 0f);
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Darkens the Main Menu and blocks clicks on it while Settings is open
        var dim = CreateImage("Dim", rootRect, new Color(Gunsmoke.r, Gunsmoke.g, Gunsmoke.b, 0.6f), null);
        Stretch(dim.rectTransform, 0f);
        dim.raycastTarget = true;

        // The parchment sheet
        var parchment = CreateImage("Parchment", rootRect, Color.white, LoadSprite("UI_Panel_Settings"));
        parchment.raycastTarget = true;
        parchment.preserveAspect = true;
        var panelRect = parchment.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 964f);
        panelRect.anchoredPosition = Vector2.zero;

        var title = CreateText("TitleText", panelRect, "SETTINGS", display, 64f, Gunsmoke, TextAlignmentOptions.Center);
        title.characterSpacing = 6f;
        var titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 90f);
        titleRect.anchoredPosition = new Vector2(0f, -80f);

        // The list of settings
        var list = new GameObject("SettingsList", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
        list.transform.SetParent(panelRect, false);
        var listRect = (RectTransform)list.transform;
        listRect.anchorMin = new Vector2(0f, 1f);
        listRect.anchorMax = new Vector2(1f, 1f);
        listRect.pivot = new Vector2(0.5f, 1f);
        listRect.sizeDelta = new Vector2(-190f, 7 * 66f);
        listRect.anchoredPosition = new Vector2(0f, -200f);
        var listLayout = list.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        listLayout.spacing = 0f;
        listLayout.childAlignment = TextAnchor.UpperCenter;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = false;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        var master = CreateSliderRow(listRect, "MasterVolume", "MASTER VOLUME", display);
        var music = CreateSliderRow(listRect, "MusicVolume", "MUSIC VOLUME", display);
        var effects = CreateSliderRow(listRect, "EffectsVolume", "EFFECTS VOLUME", display);
        var musicOn = CreateToggleRow(listRect, "Music", "MUSIC", display);
        var shake = CreateToggleRow(listRect, "ScreenShake", "SCREEN SHAKE", display);
        var fullscreen = CreateToggleRow(listRect, "Fullscreen", "FULLSCREEN", display);
        var quality = CreateCyclerRow(listRect, "Quality", "QUALITY", display);

        // Back: set apart below the list, in bold
        var back = (GameObject)PrefabUtility.InstantiatePrefab(textButtonPrefab, panelRect);
        back.name = "BackButton";
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0f);
        backRect.pivot = new Vector2(0.5f, 0f);
        backRect.sizeDelta = new Vector2(320f, 90f);
        backRect.anchoredPosition = new Vector2(0f, 95f);
        var backLabel = back.GetComponentInChildren<TextMeshProUGUI>();
        backLabel.text = "BACK";
        backLabel.fontStyle = FontStyles.Bold;
        PrefabUtility.RecordPrefabInstancePropertyModifications(backLabel);
        PrefabUtility.RecordPrefabInstancePropertyModifications(backRect);

        root.GetComponent<SettingsPanel>().Configure(group, panelRect, master, music, effects, musicOn, shake, fullscreen,
            quality, back.GetComponent<UnityEngine.UI.Button>());
        root.SetActive(false);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/SettingsPanel.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static RectTransform CreateRow(RectTransform list, string objectName, string labelText, TMP_FontAsset font)
    {
        var row = new GameObject(objectName + "Row", typeof(RectTransform));
        row.transform.SetParent(list, false);
        var rowRect = (RectTransform)row.transform;
        rowRect.sizeDelta = new Vector2(0f, 66f);

        var label = CreateText("Label", rowRect, labelText, font, 30f, Gunsmoke, TextAlignmentOptions.Left);
        label.characterSpacing = 2f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 30f;
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = new Vector2(0.56f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = new Vector2(-10f, 0f);

        var control = new GameObject("Control", typeof(RectTransform));
        control.transform.SetParent(rowRect, false);
        var controlRect = (RectTransform)control.transform;
        controlRect.anchorMin = new Vector2(0.56f, 0f);
        controlRect.anchorMax = Vector2.one;
        controlRect.offsetMin = Vector2.zero;
        controlRect.offsetMax = Vector2.zero;
        return controlRect;
    }

    private static UnityEngine.UI.Slider CreateSliderRow(RectTransform list, string objectName, string labelText, TMP_FontAsset font)
    {
        RectTransform control = CreateRow(list, objectName, labelText, font);
        Sprite bar = LoadSprite("UI_Bar_Fill");

        var sliderObject = new GameObject(objectName + "Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
        sliderObject.transform.SetParent(control, false);
        var sliderRect = (RectTransform)sliderObject.transform;
        sliderRect.anchorMin = new Vector2(0f, 0.5f);
        sliderRect.anchorMax = new Vector2(1f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(0f, 40f);
        sliderRect.anchoredPosition = Vector2.zero;

        var track = CreateImage("Background", sliderRect, new Color(Gunsmoke.r, Gunsmoke.g, Gunsmoke.b, 0.3f), bar);
        track.raycastTarget = true;
        var trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 0.5f);
        trackRect.anchorMax = new Vector2(1f, 0.5f);
        trackRect.sizeDelta = new Vector2(0f, 10f);
        trackRect.anchoredPosition = Vector2.zero;

        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderRect, false);
        var fillAreaRect = (RectTransform)fillArea.transform;
        fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRect.sizeDelta = new Vector2(0f, 10f);
        fillAreaRect.anchoredPosition = Vector2.zero;
        var fill = CreateImage("Fill", fillAreaRect, WantedRed, bar);
        var fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.5f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
        handleArea.transform.SetParent(sliderRect, false);
        var handleAreaRect = (RectTransform)handleArea.transform;
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(20f, 0f);
        handleAreaRect.offsetMax = new Vector2(-20f, 0f);
        var handle = CreateImage("Handle", handleAreaRect, Color.white, LoadSprite("UI_Slider_Handle"));
        handle.raycastTarget = true;
        handle.preserveAspect = true;
        handle.rectTransform.sizeDelta = new Vector2(40f, 0f);

        var slider = sliderObject.GetComponent<UnityEngine.UI.Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        var colours = slider.colors;
        colours.highlightedColor = new Color(1f, 0.93f, 0.78f);
        colours.pressedColor = new Color(0.85f, 0.8f, 0.7f);
        colours.selectedColor = Color.white;
        slider.colors = colours;
        return slider;
    }

    private static UnityEngine.UI.Toggle CreateToggleRow(RectTransform list, string objectName, string labelText, TMP_FontAsset font)
    {
        RectTransform control = CreateRow(list, objectName, labelText, font);
        var (toggleObject, label) = CreateTextControl(control, objectName + "Toggle", font, typeof(UnityEngine.UI.Toggle), typeof(ToggleText));
        var toggle = toggleObject.GetComponent<UnityEngine.UI.Toggle>();
        toggle.transition = UnityEngine.UI.Selectable.Transition.None;
        toggle.targetGraphic = toggleObject.GetComponent<UnityEngine.UI.Image>();
        toggle.graphic = null;
        toggle.isOn = true;
        toggleObject.GetComponent<ToggleText>().Configure(label);
        label.text = "ON";
        return toggle;
    }

    private static OptionCycler CreateCyclerRow(RectTransform list, string objectName, string labelText, TMP_FontAsset font)
    {
        RectTransform control = CreateRow(list, objectName, labelText, font);
        var (cyclerObject, label) = CreateTextControl(control, objectName + "Cycler", font, typeof(UnityEngine.UI.Button), typeof(OptionCycler));
        var button = cyclerObject.GetComponent<UnityEngine.UI.Button>();
        button.transition = UnityEngine.UI.Selectable.Transition.None;
        button.targetGraphic = cyclerObject.GetComponent<UnityEngine.UI.Image>();
        var cycler = cyclerObject.GetComponent<OptionCycler>();
        cycler.Configure(label);
        label.text = "< HIGH >";
        return cycler;
    }

    private static (GameObject, TextMeshProUGUI) CreateTextControl(RectTransform parent, string objectName, TMP_FontAsset font,
        System.Type selectableType, System.Type extraType)
    {
        // The selectable goes first: the other components require one.
        var controlObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image), selectableType,
            typeof(ButtonLabelStates), typeof(ButtonPunch), typeof(ButtonSound), extraType);
        controlObject.transform.SetParent(parent, false);
        Stretch((RectTransform)controlObject.transform, 0f);
        controlObject.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0f);

        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(controlObject.transform, false);
        Stretch((RectTransform)labelObject.transform, 0f);
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = 30f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 30f;
        label.characterSpacing = 2f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Gunsmoke;
        label.raycastTarget = false;

        controlObject.GetComponent<ButtonLabelStates>().Configure(label, Gunsmoke, Brass, Vector2.zero, true);
        controlObject.GetComponent<ButtonSound>().Configure(AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotClipPath));
        return (controlObject, label);
    }

    // ------------------------------------------------------------------ helpers

    private static UnityEngine.UI.Button CreateButton(GameObject prefab, Transform parent, string objectName, string text)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = objectName;
        var label = instance.GetComponentInChildren<TextMeshProUGUI>();
        label.text = text;
        PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        return instance.GetComponent<UnityEngine.UI.Button>();
    }

    private static UnityEngine.UI.Image CreateImage(string objectName, Transform parent, Color colour, Sprite sprite)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        imageObject.transform.SetParent(parent, false);
        var image = imageObject.GetComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent, string text, TMP_FontAsset font,
        float size, Color colour, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        var label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = text;
        if (font != null)
        {
            label.font = font;
        }
        label.fontSize = size;
        label.color = colour;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color colour);
        return colour;
    }
}
