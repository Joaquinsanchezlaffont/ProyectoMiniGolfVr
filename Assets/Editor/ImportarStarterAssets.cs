using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

// Recupera las dependencias de la escena sin reemplazar sus objetos ni sus ajustes.
[InitializeOnLoad]
public static class ImportarStarterAssets
{
    private const string Paquete = "com.unity.xr.interaction.toolkit";
    private const string Version = "3.5.1";
    private const string Destino = "Assets/Samples/XR Interaction Toolkit/" + Version;
    private const string GuidJugador = "f6336ac4ac8b4d34bc5072418cdc62a0";
    private const string PrefabJugador = "/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    private const string TmpIntentado = "Minigolf.TmpImportIntentado";
    private static double siguienteIntento;
    private static double limite;
    private static bool manual;

    static ImportarStarterAssets()
    {
        Programar(false);
    }

    [MenuItem("Minigolf/Reparar recursos VR")]
    private static void Reparar()
    {
        SessionState.SetBool(TmpIntentado, false);
        Programar(true);
    }

    private static void Programar(bool desdeMenu)
    {
        manual = desdeMenu;
        siguienteIntento = EditorApplication.timeSinceStartup + 1;
        limite = siguienteIntento + 120;
        EditorApplication.update -= Importar;
        EditorApplication.update += Importar;
    }

    private static void Importar()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (EditorApplication.timeSinceStartup < siguienteIntento)
            return;

        siguienteIntento = EditorApplication.timeSinceStartup + 1;
        try
        {
            var paquete = PackageInfo.FindForAssetPath("Packages/" + Paquete + "/package.json");
            if (paquete == null || !Directory.Exists(Path.Combine(paquete.resolvedPath, "Samples~")))
            {
                if (EditorApplication.timeSinceStartup >= limite)
                    Fallar("XR Interaction Toolkit aun no esta disponible. Revisa Package Manager y usa Minigolf > Reparar recursos VR.");
                return;
            }

            if (paquete.version != Version)
            {
                Fallar("Se necesita XR Interaction Toolkit " + Version + ", no " + paquete.version + ".");
                return;
            }

            // TextMesh Pro es una dependencia de los recursos de ejemplo.
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset") &&
                !SessionState.GetBool(TmpIntentado, false))
            {
                var ugui = PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
                if (ugui != null)
                {
                    string archivo = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
                    if (File.Exists(archivo))
                    {
                        SessionState.SetBool(TmpIntentado, true);
                        AssetDatabase.ImportPackage(archivo, false);
                        return;
                    }
                }
            }

            string origen = Path.Combine(paquete.resolvedPath, "Samples~");
            string metaOriginal = Path.Combine(origen, "Starter Assets", "Prefabs", "XR Origin (XR Rig).prefab.meta");
            if (!File.Exists(metaOriginal) || !File.ReadAllText(metaOriginal).Contains("guid: " + GuidJugador))
            {
                Fallar("No se encontro el prefab original del jugador con el GUID esperado. No se modifico la escena.");
                return;
            }

            // Copiar los ejemplos directamente desde el paquete instalado permite
            // conservar todos sus .meta, incluso si una importacion quedo incompleta.
            bool cambio = false;
            foreach (string nombre in new[] { "Starter Assets", "XR Interaction Simulator" })
            {
                string fuente = Path.Combine(origen, nombre);
                if (!Directory.Exists(fuente))
                    throw new DirectoryNotFoundException(fuente);
                cambio |= CopiarFaltantes(fuente, Path.Combine(Destino, nombre));
            }

            EditorApplication.update -= Importar;
            if (cambio)
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string ruta = AssetDatabase.GUIDToAssetPath(GuidJugador);
            if (ruta != Destino + PrefabJugador ||
                AssetDatabase.LoadAssetAtPath<GameObject>(ruta) == null)
            {
                Debug.LogError("Minigolf: el prefab VR no quedo registrado con el GUID original. Revisa los Starter Assets 3.5.1 antes de guardar la escena.");
                return;
            }

            if (cambio || manual)
                Debug.Log("Minigolf: recursos VR recuperados. Reabre Assets/Scenes/MinigolfVR.unity para comprobar el jugador.");
        }
        catch (Exception error)
        {
            Fallar("No se pudieron recuperar los recursos VR: " + error.Message);
        }
    }

    private static bool CopiarFaltantes(string fuente, string destino)
    {
        bool cambio = false;
        Directory.CreateDirectory(destino);
        foreach (string carpeta in Directory.GetDirectories(fuente))
            cambio |= CopiarFaltantes(carpeta, Path.Combine(destino, Path.GetFileName(carpeta)));

        foreach (string archivo in Directory.GetFiles(fuente))
        {
            string ruta = Path.Combine(destino, Path.GetFileName(archivo));
            if (File.Exists(ruta))
                continue;

            File.Copy(archivo, ruta);
            cambio = true;
        }
        return cambio;
    }

    private static void Fallar(string mensaje)
    {
        EditorApplication.update -= Importar;
        Debug.LogError("Minigolf: " + mensaje);
    }
}
