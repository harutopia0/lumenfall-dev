using System.Collections.Generic;
using System.IO;
using Lumenfall.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AreaTitleHudBuilder
{
    private const string CatalogPath = "Assets/Data/UI/AreaTitleCatalog.asset";
    private const string CorePersistentScenePath = "Assets/Scenes/Core_Persistent.unity";
    private const string TrajanFontPath = "Assets/Fonts/AbilityPopup/TrajanPro-Bold SDF.asset";
    private const string PerpetuaFontPath = "Assets/Fonts/AbilityPopup/Perpetua SDF.asset";
    private const string FleurSpritePath = "Assets/Graphics/UI/AbilityPopup/UI_Popup_Fleur.png";

    [MenuItem("Lumenfall/UI/Build Area Title HUD")]
    public static void BuildAll()
    {
        AreaTitleCatalogSO catalog = BuildOrUpdateCatalog();
        BuildCanvasInCorePersistent(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AreaTitleHudBuilder] Built AreaTitleCatalog and Canvas_AreaTitle in Core_Persistent.unity.");
    }

    public static AreaTitleCatalogSO BuildOrUpdateCatalog()
    {
        string dir = Path.GetDirectoryName(CatalogPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        AreaTitleCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AreaTitleCatalogSO>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<AreaTitleCatalogSO>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        List<AreaTitleEntry> areas = new()
        {
            new AreaTitleEntry { zone = MapZone.GlowcapCaverns, upperTitle = string.Empty, mainTitle = "GLOWCAP CAVERNS", subTitle = string.Empty },
            new AreaTitleEntry { zone = MapZone.Ribhaven, upperTitle = string.Empty, mainTitle = "RIBHAVEN", subTitle = string.Empty },
            new AreaTitleEntry { zone = MapZone.TrefoilSanctum, upperTitle = string.Empty, mainTitle = "TREFOIL SANCTUM", subTitle = string.Empty },
        };

        List<BossTitleEntry> bosses = new()
        {
            new BossTitleEntry { encounterId = "GC05_Boss_BriarTamer", showTitle = true, upperTitle = string.Empty, mainTitle = "BRIAR TAMER", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "RH10_Boss_LumenDouble", showTitle = true, upperTitle = string.Empty, mainTitle = "LUMEN DOUBLE", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "RH11_Echo_DashSlash", showTitle = true, upperTitle = string.Empty, mainTitle = "ECHO OF SWIFT STEP", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "RH15_Echo_CycloneSlash", showTitle = true, upperTitle = string.Empty, mainTitle = "ECHO OF TEMPEST", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS02_Echo_GreatSlash", showTitle = true, upperTitle = string.Empty, mainTitle = "ECHO OF SUNDER", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS17_Boss_RingfallElder", showTitle = true, upperTitle = string.Empty, mainTitle = "RINGFALL ELDER", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS19_Boss_LumenDouble", showTitle = true, upperTitle = string.Empty, mainTitle = "LUMEN DOUBLE (AWAKENED)", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "RH04_Boss_MarrowDuelist", showTitle = false, upperTitle = string.Empty, mainTitle = "MARROW DUELIST", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "RH08_Boss_Ambush", showTitle = false, upperTitle = string.Empty, mainTitle = "OSSUARY AMBUSH", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS05_Boss_BloomflameSprout", showTitle = false, upperTitle = string.Empty, mainTitle = "BLOOMFLAME SPROUT", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS13_Boss_BloomflameWarden", showTitle = false, upperTitle = string.Empty, mainTitle = "BLOOMFLAME WARDEN", subTitle = string.Empty },
            new BossTitleEntry { encounterId = "TS14_Boss_BloomflameDread", showTitle = false, upperTitle = string.Empty, mainTitle = "BLOOMFLAME DREAD", subTitle = string.Empty },
        };

        catalog.SetEntries(areas, bosses);
        EditorUtility.SetDirty(catalog);
        return catalog;
    }

    private static void BuildCanvasInCorePersistent(AreaTitleCatalogSO catalog)
    {
        Scene scene = EditorSceneManager.OpenScene(CorePersistentScenePath, OpenSceneMode.Single);

        TMP_FontAsset trajanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TrajanFontPath);
        TMP_FontAsset perpetuaFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PerpetuaFontPath);
        Sprite fleurSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FleurSpritePath);

        GameObject existing = GameObject.Find("Canvas_AreaTitle");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        GameObject canvasGo = new("Canvas_AreaTitle");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        AreaAndBossTitleController controller = canvasGo.AddComponent<AreaAndBossTitleController>();

        // Title Large Root (Center)
        GameObject largeRoot = CreateUIObject("TitleLargeRoot", canvasGo.transform);
        RectTransform largeRect = largeRoot.GetComponent<RectTransform>();
        largeRect.anchorMin = new Vector2(0.5f, 0.5f);
        largeRect.anchorMax = new Vector2(0.5f, 0.5f);
        largeRect.pivot = new Vector2(0.5f, 0.5f);
        largeRect.anchoredPosition = new Vector2(0f, 90f);
        largeRect.sizeDelta = new Vector2(1100f, 220f);
        CanvasGroup largeGroup = largeRoot.AddComponent<CanvasGroup>();
        largeGroup.alpha = 0f;

        TextMeshProUGUI largeUpper = CreateTmpText("LargeUpperText", largeRoot.transform, perpetuaFont, 30f, new Vector2(0f, 58f), new Vector2(900f, 44f), TextAlignmentOptions.Center);
        TextMeshProUGUI largeMain = CreateTmpText("LargeMainText", largeRoot.transform, trajanFont, 68f, new Vector2(0f, 0f), new Vector2(1050f, 90f), TextAlignmentOptions.Center);
        TextMeshProUGUI largeSub = CreateTmpText("LargeSubText", largeRoot.transform, perpetuaFont, 28f, new Vector2(0f, -58f), new Vector2(900f, 44f), TextAlignmentOptions.Center);

        Image fleurLeft = CreateFleur("FleurLeft", largeRoot.transform, fleurSprite, new Vector2(-360f, -58f), 1f);
        Image fleurRight = CreateFleur("FleurRight", largeRoot.transform, fleurSprite, new Vector2(360f, -58f), -1f);

        // Title Small Root (Corner)
        GameObject smallRoot = CreateUIObject("TitleSmallRoot", canvasGo.transform);
        RectTransform smallRect = smallRoot.GetComponent<RectTransform>();
        smallRect.anchorMin = new Vector2(0f, 0f);
        smallRect.anchorMax = new Vector2(0f, 0f);
        smallRect.pivot = new Vector2(0f, 0f);
        smallRect.anchoredPosition = new Vector2(110f, 110f);
        smallRect.sizeDelta = new Vector2(720f, 140f);
        CanvasGroup smallGroup = smallRoot.AddComponent<CanvasGroup>();
        smallGroup.alpha = 0f;

        TextMeshProUGUI smallUpper = CreateTmpText("SmallUpperText", smallRoot.transform, perpetuaFont, 24f, new Vector2(0f, 44f), new Vector2(700f, 34f), TextAlignmentOptions.BottomLeft);
        TextMeshProUGUI smallMain = CreateTmpText("SmallMainText", smallRoot.transform, trajanFont, 46f, new Vector2(0f, 0f), new Vector2(720f, 64f), TextAlignmentOptions.BottomLeft);
        TextMeshProUGUI smallSub = CreateTmpText("SmallSubText", smallRoot.transform, perpetuaFont, 22f, new Vector2(0f, -40f), new Vector2(700f, 34f), TextAlignmentOptions.BottomLeft);

        SerializedObject so = new(controller);
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.FindProperty("titleLargeGroup").objectReferenceValue = largeGroup;
        so.FindProperty("largeUpperText").objectReferenceValue = largeUpper;
        so.FindProperty("largeMainText").objectReferenceValue = largeMain;
        so.FindProperty("largeSubText").objectReferenceValue = largeSub;
        so.FindProperty("fleurLeftRect").objectReferenceValue = fleurLeft.rectTransform;
        so.FindProperty("fleurRightRect").objectReferenceValue = fleurRight.rectTransform;
        so.FindProperty("fleurLeftImage").objectReferenceValue = fleurLeft;
        so.FindProperty("fleurRightImage").objectReferenceValue = fleurRight;
        so.FindProperty("titleSmallGroup").objectReferenceValue = smallGroup;
        so.FindProperty("titleSmallRect").objectReferenceValue = smallRect;
        so.FindProperty("smallUpperText").objectReferenceValue = smallUpper;
        so.FindProperty("smallMainText").objectReferenceValue = smallMain;
        so.FindProperty("smallSubText").objectReferenceValue = smallSub;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TextMeshProUGUI CreateTmpText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        float fontSize,
        Vector2 anchoredPos,
        Vector2 size,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private static Image CreateFleur(string name, Transform parent, Sprite sprite, Vector2 anchoredPos, float scaleX)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(180f, 36f);
        rect.localScale = new Vector3(scaleX, 1f, 1f);

        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        return img;
    }
}
