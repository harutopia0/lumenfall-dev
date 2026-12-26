using UnityEditor;
using UnityEngine;

public static class BoneLiftAssetBuilder
{
    private const string LeverBaseSpritePath = "Assets/Graphics/World/Interactables/BoneLift_Lever_Base.png";
    private const string LeverArmSpritePath = "Assets/Graphics/World/Interactables/BoneLift_Lever_Arm.png";
    private const string ChainRepeatSpritePath = "Assets/Graphics/Map/Ribhaven/Props/RH_Hang_Censer_01_ChainRepeat.png";
    private const string BoneLiftPrefabPath = "Assets/Prefabs/World/Interactables/BoneLift.prefab";
    private const string CallChainPrefabPath = "Assets/Prefabs/World/Interactables/BoneLift_CallChain.prefab";
    private const string SpriteLitMatGuid = "a97c105638bdf8b4a8650670310a4cd3";

    public static void RebuildBoneLiftPrefabsOnly()
    {
        ConfigureLeverSpriteImporter(LeverBaseSpritePath);
        ConfigureLeverSpriteImporter(LeverArmSpritePath);
        AssetDatabase.Refresh();

        Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LeverBaseSpritePath);
        Sprite armSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LeverArmSpritePath);
        Sprite chainRepeatSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ChainRepeatSpritePath);
        Material spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteLitMatGuid));

        if (baseSprite == null || armSprite == null || chainRepeatSprite == null || spriteLitMat == null)
        {
            Debug.LogError("[BoneLiftAssetBuilder] Missing required sprite or material asset.");
            return;
        }

        UpdateBoneLiftPrefab(baseSprite, armSprite, chainRepeatSprite, spriteLitMat);
        UpdateCallChainPrefab(baseSprite, armSprite, spriteLitMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BoneLiftAssetBuilder] RebuildBoneLiftPrefabsOnly completed.");
    }

    private static void ConfigureLeverSpriteImporter(string path)
    {
        if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 90f;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        TextureImporterSettings tis = new TextureImporterSettings();
        ti.ReadTextureSettings(tis);
        tis.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        tis.spritePivot = new Vector2(0.5f, 0f);
        ti.SetTextureSettings(tis);
        ti.SaveAndReimport();
    }

    private static void UpdateBoneLiftPrefab(Sprite baseSprite, Sprite armSprite, Sprite chainRepeatSprite, Material spriteLitMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BoneLiftPrefabPath);
        try
        {
            Transform visualTr = root.transform.Find("Visual");
            Transform shaftTr = visualTr.Find("ShaftChainTiled");
            if (shaftTr == null)
            {
                GameObject shaftGo = new GameObject("ShaftChainTiled");
                shaftGo.layer = visualTr.gameObject.layer;
                shaftTr = shaftGo.transform;
                shaftTr.SetParent(visualTr, false);
            }

            const float attachY = 9.55f;
            const float defaultHeight = 192.45f;
            const float chainWidth = 0.65625f;
            const float chainZ = 0.0013f;

            shaftTr.localPosition = new Vector3(0f, attachY + defaultHeight * 0.5f, chainZ);
            shaftTr.localRotation = Quaternion.identity;
            shaftTr.localScale = Vector3.one;

            SpriteRenderer shaftSr = shaftTr.GetComponent<SpriteRenderer>();
            if (shaftSr == null) shaftSr = shaftTr.gameObject.AddComponent<SpriteRenderer>();
            shaftSr.sharedMaterial = spriteLitMat;
            shaftSr.sprite = chainRepeatSprite;
            shaftSr.drawMode = SpriteDrawMode.Tiled;
            shaftSr.tileMode = SpriteTileMode.Continuous;
            shaftSr.size = new Vector2(chainWidth, defaultHeight);
            shaftSr.sortingLayerName = "Gameplay";
            shaftSr.sortingOrder = 0;

            BoneLift lift = root.GetComponent<BoneLift>();
            SerializedObject liftSo = new SerializedObject(lift);
            liftSo.FindProperty("tiledShaftChainRenderer").objectReferenceValue = shaftSr;
            liftSo.FindProperty("shaftChainAttachLocalY").floatValue = attachY;
            liftSo.FindProperty("shaftChainCeilingOffsetY").floatValue = 14f;
            liftSo.FindProperty("shaftChainWidth").floatValue = chainWidth;
            liftSo.FindProperty("shaftChainLocalZ").floatValue = chainZ;
            liftSo.ApplyModifiedPropertiesWithoutUndo();

            Transform cabinChainTr = root.transform.Find("CabinChain");
            Transform chainVisualTr = cabinChainTr.Find("ChainVisual");
            UpdateLeverAssembly(cabinChainTr, chainVisualTr, baseSprite, armSprite, spriteLitMat);

            PrefabUtility.SaveAsPrefabAsset(root, BoneLiftPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateCallChainPrefab(Sprite baseSprite, Sprite armSprite, Material spriteLitMat)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CallChainPrefabPath);
        try
        {
            Transform visualTr = root.transform.Find("Visual");
            UpdateLeverAssembly(root.transform, visualTr, baseSprite, armSprite, spriteLitMat);
            PrefabUtility.SaveAsPrefabAsset(root, CallChainPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateLeverAssembly(
        Transform leverRoot,
        Transform baseVisualTr,
        Sprite baseSprite,
        Sprite armSprite,
        Material spriteLitMat)
    {
        baseVisualTr.localPosition = new Vector3(0f, 0f, 0.0012f);
        baseVisualTr.localRotation = Quaternion.identity;
        baseVisualTr.localScale = Vector3.one;
        SpriteRenderer baseSr = baseVisualTr.GetComponent<SpriteRenderer>();
        baseSr.sharedMaterial = spriteLitMat;
        baseSr.sprite = baseSprite;
        baseSr.sortingLayerName = "Gameplay";
        baseSr.sortingOrder = 0;

        Transform armTr = leverRoot.Find("LeverArmPivot");
        if (armTr == null)
        {
            GameObject armGo = new GameObject("LeverArmPivot");
            armGo.layer = leverRoot.gameObject.layer;
            armTr = armGo.transform;
            armTr.SetParent(leverRoot, false);
        }

        armTr.localPosition = new Vector3(0f, 0.44f, 0.0013f);
        armTr.localRotation = Quaternion.identity;
        armTr.localScale = Vector3.one;
        SpriteRenderer armSr = armTr.GetComponent<SpriteRenderer>();
        if (armSr == null) armSr = armTr.gameObject.AddComponent<SpriteRenderer>();
        armSr.sharedMaterial = spriteLitMat;
        armSr.sprite = armSprite;
        armSr.sortingLayerName = "Gameplay";
        armSr.sortingOrder = 0;

        BoxCollider2D col = leverRoot.GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.offset = new Vector2(0f, 1.15f);
            col.size = new Vector2(2.3f, 2.4f);
        }

        BoneLiftChain chain = leverRoot.GetComponent<BoneLiftChain>();
        SerializedObject so = new SerializedObject(chain);
        so.FindProperty("chainVisualRoot").objectReferenceValue = baseVisualTr;
        so.FindProperty("leverArmPivot").objectReferenceValue = armTr;
        so.FindProperty("engagedAngle").floatValue = 38f;
        so.FindProperty("engageDuration").floatValue = 0.10f;
        so.FindProperty("returnDuration").floatValue = 0.22f;
        so.FindProperty("callHoldDuration").floatValue = 0.14f;
        so.FindProperty("blockedRattleAngle").floatValue = 7f;
        so.FindProperty("blockedRattleDuration").floatValue = 0.18f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
