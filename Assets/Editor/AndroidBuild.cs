using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Android.Types;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace App.Editor
{
    /// <summary>
    /// Android player builds from the Build menu: a development APK, a release APK - the game as a
    /// player gets it, for a phone - and the AAB that goes to Google Play.
    /// </summary>
    /// <remarks>
    /// Output goes to <c>Desktop/Builds/&lt;product&gt;/&lt;kind&gt;/</c>, outside the project, so a
    /// build never lands in git or in Unity's import.
    /// <para>
    /// The release APK is not a store build: Google Play takes only the AAB. It exists because an AAB
    /// does not install on a phone, and a development build is not what the player gets - it carries the
    /// FPS overlay and runs slower.
    /// </para>
    /// <para>
    /// Versioning: <c>bundleVersion</c> is the player-facing semver MAJOR.MINOR.PATCH, raised by hand
    /// from the Version submenu. <c>bundleVersionCode</c> is what Google Play orders uploads by: only the
    /// AAB raises it, by one, and gives it back if the build fails, so a code is spent only on a file that
    /// can be uploaded. Both APKs leave it alone.
    /// </para>
    /// <para>
    /// The AAB is always a clean build - it is rare, and what reaches the store must not come from a
    /// stale IL2CPP or Gradle cache. The APKs are incremental unless the Clean Build toggle is on.
    /// </para>
    /// <para>
    /// Nothing here opens a dialog: a modal window would stall an unattended build.
    /// Refusals and results go to the console with a <c>[Build]</c> tag; in batch mode
    /// (<c>-executeMethod App.Editor.AndroidBuild.BuildApkDevelopment</c>) a failure also sets the exit code.
    /// </para>
    /// </remarks>
    internal static class AndroidBuild
    {
        private const string MenuRoot = "Build/Android/";
        /// <summary>The debug menu goes into both APKs: they are for those who check the game. The store build has none.</summary>
        private const string DebugMenuDefine = "DEBUG_MENU";

        private const string CleanBuildItem = MenuRoot + "Clean Build (APKs)";

        // A signing key belongs to one game, so the variables carry the product name: PAINTSWEEPER_KEYSTORE_PATH.
        // Read from the Unity process, so a newly set variable needs the Hub and the Editor restarted.
        private const string KeystorePathVar = "_KEYSTORE_PATH";
        private const string KeystorePassVar = "_KEYSTORE_PASS";
        private const string KeyAliasVar = "_KEY_ALIAS";
        private const string KeyPassVar = "_KEY_PASS";

        private static readonly Regex SemVer = new Regex(@"^(\d+)\.(\d+)\.(\d+)$");

        // Takes "1.0" as 1.0.0, so the Version submenu can bring a short version to the full form.
        private static readonly Regex LooseVersion = new Regex(@"^(\d+)(?:\.(\d+))?(?:\.(\d+))?$");

        private enum Kind
        {
            ApkDevelopment,
            ApkRelease,
            AabRelease,
        }

        private sealed class Keystore
        {
            public string Path;
            public string Pass;
            public string Alias;
            public string AliasPass;
        }

        private static string ProductStem => PlayerSettings.productName.Replace(" ", "");

        private static string EnvPrefix => Regex.Replace(PlayerSettings.productName, "[^A-Za-z0-9]", "").ToUpperInvariant();

        private static string BuildsRoot => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Builds", ProductStem);

        // EditorPrefs are per machine, not per project: without the path, the toggle set in one game would follow into the next.
        private static string CleanBuildPrefKey => "AndroidBuild.CleanApk." + Application.dataPath;

        private static bool CleanApkBuilds
        {
            get => EditorPrefs.GetBool(CleanBuildPrefKey, false);
            set => EditorPrefs.SetBool(CleanBuildPrefKey, value);
        }

        [MenuItem(MenuRoot +"APK - Development", false, 0)]
        private static void BuildApkDevelopment() => Build(Kind.ApkDevelopment);

        [MenuItem(MenuRoot +"APK - Release", false, 1)]
        private static void BuildApkRelease() => Build(Kind.ApkRelease);

        [MenuItem(MenuRoot +"AAB - Release", false, 2)]
        private static void BuildAabRelease() => Build(Kind.AabRelease);

        [MenuItem(CleanBuildItem, false, 10)]
        private static void ToggleCleanBuild() => CleanApkBuilds = !CleanApkBuilds;

        [MenuItem(CleanBuildItem, true)]
        private static bool ShowCleanBuildState()
        {
            UnityEditor.Menu.SetChecked(CleanBuildItem, CleanApkBuilds);
            return true;
        }

        [MenuItem(MenuRoot +"Version/Bump Patch (x.y.Z)", false, 20)]
        private static void BumpPatch() => BumpVersion(static (major, minor, patch) => (major, minor, patch + 1));

        [MenuItem(MenuRoot +"Version/Bump Minor (x.Y.0)", false, 21)]
        private static void BumpMinor() => BumpVersion(static (major, minor, _) => (major, minor + 1, 0));

        [MenuItem(MenuRoot +"Version/Bump Major (X.0.0)", false, 22)]
        private static void BumpMajor() => BumpVersion(static (major, _, _) => (major + 1, 0, 0));

        [MenuItem(MenuRoot +"Open Builds Folder", false, 40)]
        private static void OpenBuildsFolder()
        {
            Directory.CreateDirectory(BuildsRoot);
            EditorUtility.RevealInFinder(BuildsRoot);
        }

        private static void Build(Kind kind)
        {
            bool development = kind == Kind.ApkDevelopment;
            bool store = kind == Kind.AabRelease;
            string version = PlayerSettings.bundleVersion;
            if (store && !SemVer.IsMatch(version))
            {
                Debug.LogError($"[Build] Version \"{version}\" is not MAJOR.MINOR.PATCH. " +
                               $"Set it in Player Settings or through {MenuRoot}Version before a store build.");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(static s => s.enabled).Select(static s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[Build] No scene is enabled in Build Settings.");
                return;
            }

            if (!TryResolveKeystore(store, out Keystore keystore))
                return;

            int previousCode = PlayerSettings.Android.bundleVersionCode;
            int code = store ? previousCode + 1 : previousCode;
            string folder = Path.Combine(BuildsRoot, FolderName(kind));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, FileName(kind, version, code));

            BuildOptions options = development ? BuildOptions.Development : BuildOptions.None;
            bool clean = store || CleanApkBuilds;
            if (clean)
                options |= BuildOptions.CleanBuildCache;
            Debug.Log($"[Build] {kind}: {(clean ? "clean" : "incremental")} build started.");

            bool previousAppBundle = EditorUserBuildSettings.buildAppBundle;
            DebugSymbolLevel previousSymbolLevel = UserBuildSettings.DebugSymbols.level;
            DebugSymbolFormat previousSymbolFormat = UserBuildSettings.DebugSymbols.format;
            bool previousCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string previousKeystore = PlayerSettings.Android.keystoreName;
            string previousAlias = PlayerSettings.Android.keyaliasName;
            string previousKeystorePass = PlayerSettings.Android.keystorePass;
            string previousAliasPass = PlayerSettings.Android.keyaliasPass;
            DateTime started = DateTime.Now;
            BuildReport report = null;
            try
            {
                PlayerSettings.Android.bundleVersionCode = code;
                EditorUserBuildSettings.buildAppBundle = store;
                // The symbol table is what Play Console needs to name the functions in a native crash;
                // Zip writes it as symbols.zip next to the build, where the upload step looks for it.
                UserBuildSettings.DebugSymbols.level = store ? DebugSymbolLevel.SymbolTable : DebugSymbolLevel.None;
                UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.Zip;
                if (keystore != null)
                    ApplyKeystore(keystore);

                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = path,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = options,
                    extraScriptingDefines = store ? null : new[] { DebugMenuDefine },
                });
            }
            finally
            {
                // Restored before the save, so a keystore path from the environment never reaches ProjectSettings.asset.
                EditorUserBuildSettings.buildAppBundle = previousAppBundle;
                UserBuildSettings.DebugSymbols.level = previousSymbolLevel;
                UserBuildSettings.DebugSymbols.format = previousSymbolFormat;
                PlayerSettings.Android.useCustomKeystore = previousCustomKeystore;
                PlayerSettings.Android.keystoreName = previousKeystore;
                PlayerSettings.Android.keyaliasName = previousAlias;
                // Back to what was typed in Player Settings, so a keystore set there keeps working after an env-signed build.
                PlayerSettings.Android.keystorePass = previousKeystorePass;
                PlayerSettings.Android.keyaliasPass = previousAliasPass;
                if (report == null || report.summary.result != BuildResult.Succeeded)
                    PlayerSettings.Android.bundleVersionCode = previousCode;
                AssetDatabase.SaveAssets();
            }

            Report(report, kind, path, folder, started);
        }

        /// <summary>
        /// The environment wins; without it, a keystore set in Player Settings is used as it stands; without
        /// either, the debug key.
        /// </summary>
        private static bool TryResolveKeystore(bool store, out Keystore keystore)
        {
            keystore = null;
            string prefix = EnvPrefix;
            string path = Environment.GetEnvironmentVariable(prefix + KeystorePathVar);
            if (string.IsNullOrEmpty(path))
                return CheckPlayerSettingsKeystore(store, prefix);

            keystore = new Keystore
            {
                Path = path,
                Pass = Environment.GetEnvironmentVariable(prefix + KeystorePassVar),
                Alias = Environment.GetEnvironmentVariable(prefix + KeyAliasVar),
                AliasPass = Environment.GetEnvironmentVariable(prefix + KeyPassVar),
            };
            if (File.Exists(path) && keystore.Pass != null && keystore.Alias != null && keystore.AliasPass != null)
                return true;

            Debug.LogError($"[Build] {prefix}{KeystorePathVar} is set, but the file is missing or one of " +
                           $"{prefix}{KeystorePassVar}, {prefix}{KeyAliasVar}, {prefix}{KeyPassVar} is not. Nothing was built.");
            return false;
        }

        private static bool CheckPlayerSettingsKeystore(bool store, string prefix)
        {
            if (!PlayerSettings.Android.useCustomKeystore)
            {
                if (store)
                    Debug.LogWarning($"[Build] Neither {prefix}{KeystorePathVar} nor a keystore in Player Settings is set, " +
                                     "so this build is signed with the debug key. It installs on a phone; Google Play will refuse it.");
                return true;
            }

            // Unity never saves these two, so they are empty in every new Editor session until typed in again.
            if (!string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) &&
                !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                return true;

            Debug.LogError("[Build] Player Settings sign with a keystore, but its passwords are not entered in this session: " +
                           $"Player Settings > Publishing Settings, or set {prefix}{KeystorePathVar} and the rest. Nothing was built.");
            return false;
        }

        private static void ApplyKeystore(Keystore keystore)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore.Path;
            PlayerSettings.Android.keystorePass = keystore.Pass;
            PlayerSettings.Android.keyaliasName = keystore.Alias;
            PlayerSettings.Android.keyaliasPass = keystore.AliasPass;
        }

        private static void Report(BuildReport report, Kind kind, string path, string folder, DateTime started)
        {
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Build] {kind}: {summary.result}, {summary.totalErrors} error(s). " +
                               $"The version code stays at {PlayerSettings.Android.bundleVersionCode}.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            // The file on disk, not summary.totalSize: that one counts uncompressed content and reads several times larger.
            double mebibytes = new FileInfo(path).Length / (1024.0 * 1024.0);
            Debug.Log($"[Build] {kind} {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}): " +
                      $"{mebibytes:F1} MiB in {summary.totalTime:mm\\:ss}\n{path}");

            if (kind == Kind.AabRelease)
            {
                string symbols = Directory.GetFiles(folder, "*.symbols.zip")
                    .FirstOrDefault(file => File.GetLastWriteTime(file) >= started);
                if (symbols == null)
                    Debug.LogWarning("[Build] No symbols.zip was written next to the build - " +
                                     "Play Console will show native crashes without function names.");
                else
                    Debug.Log($"[Build] Symbols for Play Console: {symbols}");
            }

            if (!Application.isBatchMode)
                EditorUtility.RevealInFinder(path);
        }

        private static void BumpVersion(Func<int, int, int, (int, int, int)> bump)
        {
            string current = PlayerSettings.bundleVersion;
            Match match = LooseVersion.Match(current);
            if (!match.Success)
            {
                Debug.LogError($"[Build] Version \"{current}\" is not numeric; set MAJOR.MINOR.PATCH in Player Settings.");
                return;
            }

            (int major, int minor, int patch) = bump(Part(match, 1), Part(match, 2), Part(match, 3));
            PlayerSettings.bundleVersion = $"{major}.{minor}.{patch}";
            AssetDatabase.SaveAssets();
            Debug.Log($"[Build] Version {current} -> {PlayerSettings.bundleVersion}. The version code stays at " +
                      $"{PlayerSettings.Android.bundleVersionCode}; the next AAB raises it.");
        }

        private static int Part(Match match, int group) =>
            match.Groups[group].Success ? int.Parse(match.Groups[group].Value) : 0;

        private static string FolderName(Kind kind) => kind switch
        {
            Kind.ApkDevelopment => "APK-Development",
            Kind.ApkRelease => "APK-Release",
            _ => "AAB-Release",
        };

        private static string FileName(Kind kind, string version, int code)
        {
            string flavour = kind == Kind.ApkDevelopment ? "dev" : "release";
            string extension = kind == Kind.AabRelease ? "aab" : "apk";
            return $"{ProductStem}_v{version}_b{code}_{flavour}_{DateTime.Now:yyyyMMdd-HHmm}.{extension}";
        }
    }
}
