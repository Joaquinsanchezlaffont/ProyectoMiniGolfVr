using System.IO;
using UnityEditor;
using UnityEditor.PackageManager.UI;

// Son los recursos de los paquetes de Unity que usan las escenas guardadas.
[InitializeOnLoad]
public static class ImportarStarterAssets
{
    static ImportarStarterAssets()
    {
        if (AssetDatabase.IsAssetImportWorkerProcess()) return;
        EditorApplication.delayCall += Importar;
    }

    private static void Importar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Importar;
            return;
        }

        // TextMesh Pro se importa antes para que los Starter Assets encuentren su fuente.
        if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
        {
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            if (ugui != null)
            {
                string archivo = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(archivo)) AssetDatabase.ImportPackage(archivo, false);
            }
        }

        var paqueteXR = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(
            "Packages/com.unity.xr.interaction.toolkit/package.json");
        if (paqueteXR == null)
        {
            // Al abrir un proyecto nuevo, Unity todavía puede estar descargando el paquete.
            EditorApplication.delayCall += Importar;
            return;
        }

        foreach (Sample ejemplo in Sample.FindByPackage(paqueteXR.name, paqueteXR.version))
        {
            bool seUsa = ejemplo.displayName == "Starter Assets" ||
                         ejemplo.displayName == "XR Interaction Simulator";
            if (seUsa && !ejemplo.isImported)
            {
                if (ejemplo.Import(Sample.ImportOptions.None))
                    EditorApplication.delayCall += Importar;
                return;
            }
        }
    }
}
