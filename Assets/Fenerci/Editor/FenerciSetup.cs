using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fenerci.EditorTools
{
    /// <summary>
    /// Proje ilk açıldığında bir kez çalışır: ana sahneyi oluşturur, build listesine ekler,
    /// Android/mobil ayarlarını yapar. Tekrar çalıştırmak için: menü → Fenerci → Kurulumu Çalıştır.
    /// </summary>
    [InitializeOnLoad]
    public static class FenerciSetup
    {
        const string ScenePath = "Assets/Fenerci/Scenes/Main.unity";

        static FenerciSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath)) Run();
            };
        }

        [MenuItem("Fenerci/Kurulumu Çalıştır")]
        public static void Run()
        {
            ConfigurePlayer();
            EnsureLegacyInput();
            CreateScene();
            Debug.Log("[Fenerci] Kurulum tamam. Play'e basarak oynayabilirsin. Android için: File → Build Profiles → Android.");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Fenerci";
            PlayerSettings.productName = "Fenerci";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fenerci.oyun");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true; // çentiği oyun kendisi hesaba katıyor
        }

        /// <summary>Oyun klasik Input API'sini kullanır. Proje "yalnızca Input System" ise "Both" yapar.</summary>
        static void EnsureLegacyInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue == 1)
            {
                p.intValue = 2;
                so.ApplyModifiedProperties();
                Debug.LogWarning("[Fenerci] Active Input Handling 'Both' yapıldı. Değişikliğin etkinleşmesi için Unity'yi yeniden başlat.");
            }
        }

        static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var light = GameObject.Find("Directional Light");
                if (light) Object.DestroyImmediate(light);
                new GameObject("Fenerci").AddComponent<Game>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
