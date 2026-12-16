using Tayx.Graphy;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace App.Editor
{
    /// <summary>
    /// Puts the Graphy FPS/memory overlay into the first scene of a development build, and nowhere else.
    /// </summary>
    /// <remarks>
    /// Injected at build time rather than placed in the scene, so a release build never references the
    /// prefab: neither its assets nor its code reach the player, and nobody has to remember to remove it
    /// before a store build. Play mode in the Editor does not get it either - the Stats window covers that.
    /// </remarks>
    public class GraphyDevBuildInjector : IProcessSceneWithReport
    {
        private const string PrefabPath = "Packages/com.tayx.graphy/Prefab/[Graphy].prefab";

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // report is null when the scene is processed for entering Play mode, not for a build.
            if (report == null || (report.summary.options & BuildOptions.Development) == 0)
                return;
            if (scene.buildIndex != 0)
                return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Build] Graphy prefab not found at {PrefabPath} - this development build has no FPS overlay.");
                return;
            }

            GameObject overlay = Object.Instantiate(prefab);
            overlay.name = prefab.name;
            SceneManager.MoveGameObjectToScene(overlay, scene);
            ShowOnlyFps(overlay);
        }

        /// <summary>The other modules cover the palette and half of the header: the build could not be played as it is.</summary>
        private static void ShowOnlyFps(GameObject overlay)
        {
            var settings = new SerializedObject(overlay.GetComponent<GraphyManager>());
            SetState(settings, "m_fpsModuleState", GraphyManager.ModuleState.BASIC);
            SetState(settings, "m_ramModuleState", GraphyManager.ModuleState.OFF);
            SetState(settings, "m_audioModuleState", GraphyManager.ModuleState.OFF);
            SetState(settings, "m_advancedModuleState", GraphyManager.ModuleState.OFF);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetState(SerializedObject settings, string property, GraphyManager.ModuleState state) =>
            settings.FindProperty(property).enumValueIndex = (int)state;
    }
}
