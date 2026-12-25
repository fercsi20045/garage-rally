using UnityEditor;
using UnityEngine;

// Az autómodellek importbeállításai: olvasható mesh és textúra kell az átfestéshez,
// a Kenney palettát éles pixelekkel (Point) használjuk.
public class CarModelImport : AssetPostprocessor
{
    const string Folder = "Assets/RallyGame/Resources/CarModels";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var mi = (ModelImporter)assetImporter;
        mi.isReadable = true;
        mi.importAnimation = false;
        mi.addCollider = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("/Previews/"))
        {
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            return;
        }
        ti.isReadable = true;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
    }

    [MenuItem("Rally/Autómodellek újraimportálása")]
    public static void ReimportModels()
    {
        foreach (var guid in AssetDatabase.FindAssets("", new[] { Folder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.IsValidFolder(p)) continue;
            var imp = AssetImporter.GetAtPath(p);
            bool needs = false;
            if (imp is ModelImporter mi && !mi.isReadable) needs = true;
            if (imp is TextureImporter ti && !p.Contains("/Previews/") && !ti.isReadable) needs = true;
            if (needs) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
        }
    }
}
