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
    private const string PosterPath = "Assets/Art/MainMenuPoster.jpg";

    // Basic Latin plus the Turkish letters, so nothing shows up as a square.
    private const string FontCharacters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·ÇĞİÖŞÜçğıöşü";

    private static readonly Color Parchment = Hex("#EDE2C8");
    private static readonly Color Gunsmoke = Hex("#231A16");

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
        ("UI_Panel_Frame", new Vector4(28, 28, 28, 28), 128),
    };

    [MenuItem("Tools/Molten Revolver/Build Main Menu")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }
        if (!TmpEssentialsReady())
        {
            return;
        }

        EnsureFolder(ArtDir);
        EnsureFolder(FontsDir);
        EnsureFolder(PrefabsDir);
        EnsureFolder(ScenesDir);

        ConfigureSprites();

        TMP_FontAsset body = GetOrCreateFontAsset("ZillaSlab-Bold") ?? GetOrCreateFontAsset("ZillaSlab");
        TMP_FontAsset display = GetOrCreateFontAsset("Rye");
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (body == null || display == null)
        {
            Debug.LogWarning("[MainMenuBuilder] Rye and/or Zilla Slab not found in Assets/Fonts. Using the TextMesh Pro default font for now. " +
                             "Add Rye-Regular.ttf and ZillaSlab-Bold.ttf to Assets/Fonts and run the builder again.");
        }
        body = body != null ? body : fallback;
        display = display != null ? display : body;

        GameObject primary = CreateButtonPrefab("StyledButton", "Primary", body, Parchment, Gunsmoke);
        CreateButtonPrefab("StyledButtonSecondary", "Secondary", body, Gunsmoke, Gunsmoke);

        EnsurePlaceholderScene("Splash");
        EnsurePlaceholderScene("Game");
        if (!BuildMainMenuScene(primary, display, body))
        {
            return;
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{ScenesDir}/Splash.unity", true),
            new EditorBuildSettingsScene($"{ScenesDir}/MainMenu.unity", true),
            new EditorBuildSettingsScene($"{ScenesDir}/Game.unity", true),
        };

        AssetDatabase.SaveAssets();
        Debug.Log("[MainMenuBuilder] Main menu built: Assets/Scenes/MainMenu.unity. Press Play to try it.");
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

    private static Sprite LoadPoster()
    {
        if (!(AssetImporter.GetAtPath(PosterPath) is TextureImporter importer))
        {
            return null;
        }
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(PosterPath);
    }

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

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsDir}/{prefabName}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ------------------------------------------------------------------ scenes

    private static void EnsurePlaceholderScene(string sceneName)
    {
        string path = $"{ScenesDir}/{sceneName}.unity";
        if (File.Exists(path))
        {
            return;
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        EditorSceneManager.SaveScene(scene, path);
    }

    private static Camera CreateCamera()
    {
        var cameraObject = new GameObject("MainCamera", typeof(Camera)) { tag = "MainCamera" };
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Parchment;
        return camera;
    }

    private static bool BuildMainMenuScene(GameObject buttonPrefab, TMP_FontAsset display, TMP_FontAsset body)
    {
        string path = $"{ScenesDir}/MainMenu.unity";
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Build Main Menu",
                "Assets/Scenes/MainMenu.unity already exists. Replace it with a freshly built one?", "Replace", "Cancel"))
        {
            return false;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();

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

        // Background and frame
        var background = CreateImage("Background", canvas, Parchment, null);
        Stretch(background.rectTransform, 0f);

        var frame = CreateImage("ScreenFrame", canvas, Color.white, LoadSprite("UI_Panel_Frame"));
        frame.type = UnityEngine.UI.Image.Type.Sliced;
        frame.fillCenter = false;
        Stretch(frame.rectTransform, 36f);

        // Title (breathes)
        var titleGroup = new GameObject("TitleGroup", typeof(RectTransform), typeof(TitleBreathe));
        titleGroup.transform.SetParent(canvas, false);
        var titleRect = (RectTransform)titleGroup.transform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(900f, 380f);
        titleRect.anchoredPosition = new Vector2(150f + 450f, -90f - 190f);

        var title = CreateText("TitleText", titleRect, "MOLTEN\n<color=#B3262A>REVOLVER</color>", display, 150f, Gunsmoke, TextAlignmentOptions.TopLeft);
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

        var subtitle = CreateText("SubtitleText", titleRect, "AT THE GATES OF DAWN", display, 44f, Gunsmoke, TextAlignmentOptions.BottomLeft);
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
        columnRect.anchorMin = columnRect.anchorMax = new Vector2(0f, 1f);
        columnRect.pivot = new Vector2(0f, 1f);
        columnRect.sizeDelta = new Vector2(460f, 3 * 128f + 2 * 30f);
        columnRect.anchoredPosition = new Vector2(150f, -520f);
        var layout = column.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 30f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var play = CreateButton(buttonPrefab, columnRect, "PlayButton", "PLAY");
        var settings = CreateButton(buttonPrefab, columnRect, "SettingsButton", "SETTINGS");
        var quit = CreateButton(buttonPrefab, columnRect, "QuitButton", "QUIT");

        // Key art (right side, as in the wireframe): the poster inside a double frame
        Sprite poster = LoadPoster();
        float artHeight = 760f;
        float artWidth = poster != null ? artHeight * poster.rect.width / poster.rect.height : 560f;
        const float framePadding = 26f;
        var keyArt = CreateImage("KeyArt", canvas, Gunsmoke, null);
        var keyArtRect = keyArt.rectTransform;
        keyArtRect.anchorMin = keyArtRect.anchorMax = new Vector2(1f, 0.5f);
        keyArtRect.pivot = new Vector2(1f, 0.5f);
        keyArtRect.sizeDelta = new Vector2(artWidth + framePadding * 2f, artHeight + framePadding * 2f);
        keyArtRect.anchoredPosition = new Vector2(-190f, 0f);
        var keyArtFrame = CreateImage("KeyArtFrame", keyArtRect, Color.white, LoadSprite("UI_Panel_Frame"));
        keyArtFrame.type = UnityEngine.UI.Image.Type.Sliced;
        keyArtFrame.fillCenter = false;
        Stretch(keyArtFrame.rectTransform, -14f);
        if (poster != null)
        {
            var posterImage = CreateImage("KeyArtPoster", keyArtRect, Color.white, poster);
            posterImage.preserveAspect = true;
            Stretch(posterImage.rectTransform, framePadding);
        }
        else
        {
            Debug.LogWarning($"[MainMenuBuilder] {PosterPath} not found. The key art stays empty.");
        }

        // Version label
        var version = CreateText("VersionText", canvas, "v0.1", body, 24f, new Color(Gunsmoke.r, Gunsmoke.g, Gunsmoke.b, 0.6f), TextAlignmentOptions.BottomLeft);
        var versionRect = version.rectTransform;
        versionRect.anchorMin = versionRect.anchorMax = Vector2.zero;
        versionRect.pivot = Vector2.zero;
        versionRect.sizeDelta = new Vector2(300f, 40f);
        versionRect.anchoredPosition = new Vector2(150f, 60f);

        // Logic
        var controller = new GameObject("MainMenuController", typeof(MainMenu));
        controller.GetComponent<MainMenu>().Configure(play, settings, quit);

        // Input: this project uses the Input System package only
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        EditorSceneManager.SaveScene(scene, path);
        return true;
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
