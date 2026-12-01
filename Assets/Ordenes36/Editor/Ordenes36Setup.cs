#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if VUFORIA_ENGINE
using Vuforia;
#endif
using Image = UnityEngine.UI.Image;

namespace AndesSim.Ordenes36.EditorTools
{
    /// <summary>
    /// Configura de forma 100% reproducible el Escenario 4 «Las 36 órdenes» (AR) de ANDES-SIM:
    /// - 8 Marcadores Vuforia (ORD-01..08) + 36 órdenes completas en ScenarioData (US$ 951M).
    /// - Diorama 3D con modelos propios de Blender + Shader HologramGrid + Post-Processing Bloom.
    /// - AudioManager conectado a los 10 clips .wav SOC.
    /// - UIManager completo (Menú SOC, Retícula AR, Inventario, Final, Guía y Créditos Grupo 4 NRC 30188).
    /// </summary>
    public static class Ordenes36Setup
    {
        const string Root = "Assets/Ordenes36";
        const string ScenePath = "Assets/Scenes/Ordenes_AR.unity";
        const string DataPath = Root + "/Data/ScenarioData_Ordenes36.asset";
        const string VolumePath = Root + "/Data/OrdenesAR_VolumeProfile.asset";
        const string PrefabPath = Root + "/Prefabs/Ficha_Orden.prefab";
        const string ApkPath = "Builds/ANDES-SIM_Grupo4_Ordenes36.apk";
        const float MarkerWidthMeters = 0.20f;
        const int MarkerCount = 8;

        // Paleta Cyber-Slate minimalista de bajo cansancio visual
        static readonly Color ColPanelObsidian = new Color(0.043f, 0.067f, 0.125f, 0.93f); // #0B1120 Scrim
        static readonly Color ColPanelDark     = new Color(0.067f, 0.094f, 0.153f, 0.99f); // #111827 Card
        static readonly Color ColSubSurface    = new Color(0.118f, 0.161f, 0.231f, 0.98f); // #1E293B Elevated Subcard
        static readonly Color ColHairline      = new Color(0.200f, 0.255f, 0.333f, 1.00f); // #334155 Divider
        static readonly Color ColSkyAccent     = new Color(0.220f, 0.741f, 0.973f, 1.00f); // #38BDF8 Sky
        static readonly Color ColEmerald       = new Color(0.063f, 0.725f, 0.506f, 1.00f); // #10B981 Emerald
        static readonly Color ColPrimaryBtn    = new Color(0.145f, 0.388f, 0.922f, 0.98f); // #2563EB Cobalt CTA
        static readonly Color ColSlateBtn      = new Color(0.118f, 0.161f, 0.231f, 0.98f); // #1E293B Neutral Pill
        static readonly Color ColSuccessBtn    = new Color(0.024f, 0.373f, 0.275f, 0.98f); // #065F46 Muted Emerald
        static readonly Color ColMutedDanger   = new Color(0.498f, 0.114f, 0.114f, 0.95f); // #7F1D1D Quiet Crimson
        static readonly Color ColTextPrimary   = new Color(0.973f, 0.980f, 0.988f, 1.00f); // #F8FAFC
        static readonly Color ColTextSoft      = new Color(0.580f, 0.639f, 0.722f, 1.00f); // #94A3B8
        static readonly Color ColTextBody      = new Color(0.796f, 0.835f, 0.882f, 1.00f); // #CBD5E1

        [MenuItem("ANDES-SIM/0. Importar TMP Essential Resources")]
        public static void ImportTmpEssentials()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) { Debug.Log("[Setup] TMP ya importado."); return; }
            string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
        }

        [MenuItem("ANDES-SIM/1. Configurar Escenario 4 completo (Ordenes_AR)")]
        public static void SetupAll()
        {
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                ImportTmpEssentials();
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("ANDES-SIM",
                        "Se importaron los recursos de TextMesh Pro.\nVuelve a ejecutar «ANDES-SIM › 1» cuando termine.", "OK");
                    return;
                }
            }

            ConfigureMarkerAndUiTextures();
            ConfigureModels();
            ConfigureVuforia();
            ConfigureRenderPipeline();
            ConfigurePlayer();

            var data = CreateScenarioData();
            var prefab = CreateCardPrefab();
            BuildScene(data, prefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Setup] Escenario 4 completo (8 targets AR, 36 órdenes, Blender 3D, Audio SOC, Menús e Inventario) listo en " + ScenePath);
        }

        [MenuItem("ANDES-SIM/2. Generar APK (Android)")]
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[Setup] Build: {report.summary.result} · {report.summary.totalSize / (1024f * 1024f):0.0} MB · errores {report.summary.totalErrors} -> {ApkPath}");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        public static void BatchImportTmp() { ImportTmpEssentials(); }
        public static void BatchSetup() { SetupAll(); }
        public static void BatchBuild() { BuildApk(); }

        // ------------------------------------------------------------------ Configuraciones Base
        static void ConfigureMarkerAndUiTextures()
        {
            for (int i = 1; i <= MarkerCount; i++)
            {
                string path = $"{Root}/Markers/Orden_{i:00}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) { Debug.LogWarning("[Setup] Falta marcador: " + path); continue; }
                imp.textureType = TextureImporterType.Default;
                imp.isReadable = true;
                imp.mipmapEnabled = false;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.alphaSource = TextureImporterAlphaSource.None;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }

            var retImp = AssetImporter.GetAtPath($"{Root}/Textures/Reticle_SOC.png") as TextureImporter;
            if (retImp != null)
            {
                retImp.textureType = TextureImporterType.Sprite;
                retImp.alphaIsTransparency = true;
                retImp.mipmapEnabled = false;
                retImp.SaveAndReimport();
            }

            var gridImp = AssetImporter.GetAtPath($"{Root}/Textures/Holo_Grid_Tex.png") as TextureImporter;
            if (gridImp != null)
            {
                gridImp.textureType = TextureImporterType.Default;
                gridImp.alphaIsTransparency = true;
                gridImp.wrapMode = TextureWrapMode.Repeat;
                gridImp.SaveAndReimport();
            }
        }

        static void ConfigureModels()
        {
            var matMap = EnsureModelMaterials();
            string[] modelNames = {
                "Base_Holografica_AR", "BancoAndino_Node", "CorresponsalNY_Node",
                "BancoPacifico_Node", "Impresora_GPOCX", "Paquete_MT103",
                "Escudo_SWIFT", "Lupa_Forense"
            };
            foreach (var m in modelNames)
            {
                string path = $"{Root}/Models/{m}.fbx";
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;

                bool changed = false;
                if (!imp.useFileScale) { imp.useFileScale = true; changed = true; }
                if (imp.importCameras) { imp.importCameras = false; changed = true; }
                if (imp.importLights) { imp.importLights = false; changed = true; }
                if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard) { imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; changed = true; }
                if (imp.materialName != ModelImporterMaterialName.BasedOnMaterialName) { imp.materialName = ModelImporterMaterialName.BasedOnMaterialName; changed = true; }
                if (imp.materialSearch != ModelImporterMaterialSearch.Everywhere) { imp.materialSearch = ModelImporterMaterialSearch.Everywhere; changed = true; }
                if (imp.materialLocation != ModelImporterMaterialLocation.InPrefab) { imp.materialLocation = ModelImporterMaterialLocation.InPrefab; changed = true; }

                var extMap = imp.GetExternalObjectMap();
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Material embeddedMat && matMap.TryGetValue(embeddedMat.name, out var targetMat))
                    {
                        var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name);
                        if (!extMap.TryGetValue(key, out var mapped) || mapped != targetMat)
                        {
                            imp.AddRemap(key, targetMat);
                            changed = true;
                        }
                    }
                }
                if (changed) imp.SaveAndReimport();
            }
        }

        static System.Collections.Generic.Dictionary<string, Material> EnsureModelMaterials()
        {
            EnsureFolder(Root + "/Materials");
            var specs = new (string name, Color baseCol, float met, float sm, Color emCol, bool transp)[]
            {
                ("MAT_SOC_Obsidian",    new Color(0.04f, 0.08f, 0.12f, 1.00f), 0.60f, 0.65f, Color.black, false),
                ("MAT_SOC_Steel",       new Color(0.18f, 0.27f, 0.34f, 1.00f), 0.80f, 0.75f, Color.black, false),
                ("MAT_Bank_Navy",       new Color(0.05f, 0.22f, 0.42f, 1.00f), 0.50f, 0.70f, Color.black, false),
                ("MAT_Branch_Slate",    new Color(0.12f, 0.16f, 0.22f, 1.00f), 0.45f, 0.62f, Color.black, false),
                ("MAT_Printer_Chassis", new Color(0.16f, 0.21f, 0.26f, 1.00f), 0.40f, 0.55f, Color.black, false),
                ("MAT_Printer_Paper",   new Color(0.92f, 0.94f, 0.90f, 1.00f), 0.00f, 0.15f, Color.black, false),
                ("MAT_Packet_Core",     new Color(0.06f, 0.12f, 0.16f, 1.00f), 0.55f, 0.70f, Color.black, false),
                ("MAT_SOC_NeonCyan",    new Color(0.14f, 0.85f, 1.00f, 1.00f), 0.15f, 0.85f, new Color(0.14f, 0.85f, 1.00f) * 2.2f, false),
                ("MAT_SOC_NeonGreen",   new Color(0.18f, 0.95f, 0.52f, 1.00f), 0.15f, 0.85f, new Color(0.18f, 0.95f, 0.52f) * 2.2f, false),
                ("MAT_SOC_NeonAmber",   new Color(1.00f, 0.76f, 0.22f, 1.00f), 0.15f, 0.85f, new Color(1.00f, 0.76f, 0.22f) * 2.2f, false),
                ("MAT_SOC_AlertRed",    new Color(1.00f, 0.28f, 0.24f, 1.00f), 0.15f, 0.85f, new Color(1.00f, 0.28f, 0.24f) * 2.4f, false),
                ("MAT_Printer_Status",  new Color(1.00f, 0.28f, 0.24f, 1.00f), 0.15f, 0.85f, new Color(1.00f, 0.28f, 0.24f) * 2.4f, false),
                ("MAT_Packet_Glow",     new Color(1.00f, 0.28f, 0.24f, 1.00f), 0.15f, 0.85f, new Color(1.00f, 0.28f, 0.24f) * 2.4f, false),
                ("MAT_Packet_Seal",     new Color(1.00f, 0.80f, 0.28f, 1.00f), 0.80f, 0.80f, new Color(1.00f, 0.80f, 0.28f) * 1.4f, false),
                ("MAT_Forensic_Lens",   new Color(0.28f, 0.85f, 1.00f, 0.45f), 0.10f, 0.95f, new Color(0.28f, 0.85f, 1.00f) * 0.9f, true),
            };

            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var dict = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var s in specs)
            {
                string matPath = $"{Root}/Materials/{s.name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null)
                {
                    m = new Material(sh);
                    AssetDatabase.CreateAsset(m, matPath);
                }
                else if (sh != null && m.shader != sh)
                {
                    m.shader = sh;
                }

                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", s.baseCol);
                if (m.HasProperty("_Color")) m.SetColor("_Color", s.baseCol);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", s.met);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.sm);

                bool hasEmission = s.emCol.maxColorComponent > 0.01f;
                if (hasEmission)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", s.emCol);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                }

                if (s.transp)
                {
                    if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                    if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                    if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
                    if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
                    m.SetOverrideTag("RenderType", "Opaque");
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = -1;
                }

                EditorUtility.SetDirty(m);
                dict[s.name] = m;
            }
            AssetDatabase.SaveAssets();
            return dict;
        }

        static void ConfigureVuforia()
        {
#if VUFORIA_ENGINE
            var cfg = VuforiaConfiguration.Instance;
            if (cfg == null) { Debug.LogError("[Setup] No se encontró VuforiaConfiguration."); return; }
            cfg.DeviceTracker.ARCoreRequirementSetting =
                VuforiaConfiguration.DeviceTrackerConfiguration.ARCoreRequirement.DONT_USE;
            cfg.Vuforia.MaxSimultaneousImageTargets = 3;
            if (string.IsNullOrEmpty(cfg.Vuforia.LicenseKey))
                Debug.LogWarning("[Setup] Falta la licencia Basic de Vuforia.");
            EditorUtility.SetDirty(cfg);
#endif
        }

        static void ConfigureRenderPipeline()
        {
            var mobileRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileRp != null)
            {
                mobileRp.renderScale = 1.0f;
                mobileRp.msaaSampleCount = 2;
                EditorUtility.SetDirty(mobileRp);
            }
        }

        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Grupo4_NRC30188";
            PlayerSettings.productName = "ANDES-SIM 36 Ordenes";
            PlayerSettings.SetApplicationIdentifier(android, "com.grupo4.andessim.ordenes36");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        static ScenarioData CreateScenarioData()
        {
            EnsureFolder(Root + "/Data");
            var data = AssetDatabase.LoadAssetAtPath<ScenarioData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ScenarioData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }
            data.PopulateDefault36Orders();
            EditorUtility.SetDirty(data);
            return data;
        }

        static GameObject CreateCardPrefab()
        {
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/Materials");

            var matEstado = GetUnlitMat("Ficha_Estado", Color.white);
            var matFondo = GetUnlitMat("Ficha_Fondo", new Color(0.067f, 0.094f, 0.153f));
            var matSubpanel = GetUnlitMat("Ficha_Subpanel", new Color(0.118f, 0.161f, 0.231f));
            var matCabBanco = GetUnlitMat("Ficha_Cabecera", new Color(0.094f, 0.145f, 0.235f));
            var matCabVuln = GetUnlitMat("Ficha_CabVuln", new Color(0.180f, 0.125f, 0.045f));
            var matCabDef = GetUnlitMat("Ficha_CabDef", new Color(0.045f, 0.175f, 0.135f));
            var matLinea = GetUnlitMat("Ficha_Linea", new Color(0.200f, 0.255f, 0.333f));
            var matHolo = GetHologramMat("Ficha_Holograma");

            var models = new OrderCard.DioramaModels
            {
                baseHolografica = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Base_Holografica_AR.fbx"),
                bancoAndinoNode = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/BancoAndino_Node.fbx"),
                corresponsalNyNode = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/CorresponsalNY_Node.fbx"),
                bancoPacificoNode = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/BancoPacifico_Node.fbx"),
                impresoraGpOcx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Impresora_GPOCX.fbx"),
                paqueteMt103 = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Paquete_MT103.fbx"),
                escudoSwift = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Escudo_SWIFT.fbx"),
                lupaForense = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/Lupa_Forense.fbx")
            };

            var root = new GameObject("Ficha_Orden");
            var card = root.AddComponent<OrderCard>();
            card.seguimientoSuaveEnY = true;
            var matSparkRed = GetUnlitMat("Spark_ErrorRed", new Color(0.937f, 0.267f, 0.267f, 1.00f));
            var matSparkGreen = GetUnlitMat("Spark_ShieldGreen", new Color(0.063f, 0.725f, 0.506f, 1.00f));
            card.BuildAestheticRig(matEstado, matFondo, matSubpanel, matCabBanco, matCabVuln, matCabDef, matLinea, matHolo, models, matSparkRed, matSparkGreen);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            root.SetActive(false);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Material GetUnlitMat(string name, Color c)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GetHologramMat(string name)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var sh = Shader.Find("AndesSim/HologramGrid") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (sh != null)
            {
                m.shader = sh;
            }

            var gridTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/Holo_Grid_Tex.png");
            if (gridTex != null && m.HasProperty("_MainTex"))
                m.SetTexture("_MainTex", gridTex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.078f, 0.722f, 0.651f, 0.24f));
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", new Color(0.220f, 0.741f, 0.973f, 1.00f));
            if (m.HasProperty("_Alpha")) m.SetFloat("_Alpha", 0.42f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ Escena Ordenes_AR
        static void BuildScene(ScenarioData data, GameObject cardPrefab)
        {
            Canvas.ForceUpdateCanvases();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameManager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.data = data;
            gm.mode = SimMode.Ataque;
            gm.phase = SimPhase.Ataque;

            // AudioManager
            BuildAudioManager();

            // ARCamera + PostProcessing + PhysicsRaycaster + Vuforia
            var camGo = new GameObject("ARCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.043f, 0.067f, 0.125f, 1f); // #0B1120 Deep Slate
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PhysicsRaycaster>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

#if VUFORIA_ENGINE
            camGo.AddComponent<VuforiaBehaviour>();
            camGo.AddComponent<DefaultInitializationErrorHandler>();
#endif

            // Global Volume con Bloom sutil para hologramas
            BuildGlobalVolume();

            // Luz direccional suave para modelos Blender
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(0.92f, 0.97f, 1f);
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            // 8 ImageTargets ORD-01..ORD-08 en grilla ordenada en Scene View
            for (int i = 1; i <= MarkerCount; i++)
            {
                string orderId = $"ORD-{i:00}";
                string markerPath = $"{Root}/Markers/Orden_{i:00}.png";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(markerPath);
                float aspect = tex ? (float)tex.height / tex.width : 0.706875f;

                var itGo = new GameObject($"ImageTarget_Orden_{i:00}");
                int col = (i - 1) % 4;
                int row = (i - 1) / 4;
                itGo.transform.position = new Vector3((col - 1.5f) * 0.34f, 0f, (0.5f - row) * 0.34f);

#if VUFORIA_ENGINE
                var itb = itGo.AddComponent<ImageTargetBehaviour>();
                var so = new SerializedObject(itb);
                SetProp(so, "mTrackableName", p => p.stringValue = orderId);
                SetProp(so, "mInitializedInEditor", p => p.boolValue = true);
                SetProp(so, "mImageTargetType", p => p.intValue = 3);
                SetProp(so, "mAspectRatio", p => p.floatValue = aspect);
                SetProp(so, "mWidth", p => p.floatValue = MarkerWidthMeters);
                SetProp(so, "mHeight", p => p.floatValue = MarkerWidthMeters * aspect);
                SetProp(so, "mRuntimeTexture", p => p.objectReferenceValue = tex);
                SetProp(so, "mMotionHint", p => p.intValue = 1);
                so.ApplyModifiedPropertiesWithoutUndo();

                var handler = itGo.AddComponent<DefaultObserverEventHandler>();
                handler.StatusFilter = DefaultObserverEventHandler.TrackingStatusFilter.Tracked_ExtendedTracked;
#endif
                var target = itGo.AddComponent<OrderTarget>();
                target.orderId = orderId;
                target.trackingLossGraceSeconds = 0.85f;
#if VUFORIA_ENGINE
                UnityEventTools.AddPersistentListener(handler.OnTargetFound, target.HandleTargetFound);
                UnityEventTools.AddPersistentListener(handler.OnTargetLost, target.HandleTargetLost);
#endif
                var ficha = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, itGo.transform);
                ficha.transform.localPosition = Vector3.zero;
                ficha.transform.localRotation = Quaternion.identity;
                target.ficha = ficha.GetComponent<OrderCard>();
            }

            BuildCompleteHud();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void BuildAudioManager()
        {
            var go = new GameObject("AudioManager");
            var am = go.AddComponent<AudioManager>();
            am.sfxScanLock = LoadClip("sfx_scan_lock");
            am.sfxUiClick = LoadClip("sfx_ui_click");
            am.sfxClassifyOk = LoadClip("sfx_classify_ok");
            am.sfxClassifyErr = LoadClip("sfx_classify_err");
            am.sfxTypoAlert = LoadClip("sfx_typo_alert");
            am.sfxSwiftSend = LoadClip("sfx_swift_send");
            am.sfxBreachAlarm = LoadClip("sfx_breach_alarm");
            am.sfxShieldBlock = LoadClip("sfx_shield_block");
            am.sfxPrinterJam = LoadClip("sfx_printer_jam");
            am.ambSocLoop = LoadClip("amb_soc_loop");
        }

        static AudioClip LoadClip(string baseName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{baseName}.wav");
        }

        static void BuildGlobalVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(false);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ UI Completa SOC
        static void BuildCompleteHud()
        {
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var uiMgr = canvasGo.AddComponent<UIManager>();
            var scanHud = canvasGo.AddComponent<ScanHUD>();

            // SafeArea container
            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = (RectTransform)safeGo.transform;
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            // ==================== 1. PANEL HUD EN VIVO ====================
            var hudPanel = CreateFullPanel("Panel_HUD", safeRt, new Color(0, 0, 0, 0), raycast: false);
            uiMgr.panelHud = hudPanel.gameObject;

            // Retícula central minimalista de escaneo AR
            var retContainer = CreateBox("Reticle_Container", hudPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 380), new Color(0, 0, 0, 0), raycast: false);
            uiMgr.reticleContainer = retContainer.gameObject;

            var retImgGo = CreateBox("Reticle_Image", retContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(250, 250), new Color(0.220f, 0.741f, 0.973f, 0.65f), raycast: false);
            var retImg = retImgGo.GetComponent<Image>();
            var retSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Textures/Reticle_SOC.png");
            if (retSprite != null) retImg.sprite = retSprite;
            uiMgr.reticleImage = retImg;

            uiMgr.txtReticleHint = CreateText("Txt_Reticle_Hint", retContainer,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 4), new Vector2(460, 44), 19, FontStyles.Normal, TextAlignmentOptions.Center, ColTextBody);
            uiMgr.txtReticleHint.text = "Apunta al marcador impreso (ORD-01 a ORD-08)";

            // Barra superior minimalista con guía de acción central
            var topBar = CreateBox("Barra_Superior", hudPanel, new Vector2(0.02f, 1f), new Vector2(0.98f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(0, 98), new Color(0.067f, 0.094f, 0.153f, 0.94f), raycast: true);
            CreateAccentBar("TopBar_Border", topBar, top: false, ColHairline, 2f);

            var statusRow = CreateBox("Status_Row", topBar, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(-28, 34), new Color(0, 0, 0, 0), raycast: false);

            uiMgr.txtFaseModo = CreateText("Txt_FaseModo", statusRow, new Vector2(0f, 0.5f), new Vector2(0.27f, 0.5f),
                new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0, 32), 20, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, ColTextPrimary);
            uiMgr.txtPasoDidactico = CreateText("Txt_PasoDidactico", statusRow, new Vector2(0.27f, 0.5f), new Vector2(0.73f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 32), 18, FontStyles.Normal, TextAlignmentOptions.Center, ColTextBody);
            uiMgr.txtContadorRiesgo = CreateText("Txt_Riesgo", statusRow, new Vector2(0.73f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0, 32), 20, FontStyles.Bold, TextAlignmentOptions.MidlineRight, ColTextPrimary);

            var btnRow = CreateBox("Buttons_Row", topBar, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(-24, 44), new Color(0, 0, 0, 0), raycast: false);
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            uiMgr.btnToggleModo = CreateLayoutButton("Btn_Modo", btnRow, ColPrimaryBtn, out uiMgr.txtBtnModo, "Pasar a DEFENSA", 17);
            uiMgr.btnTogglePin = CreateLayoutButton("Btn_Pin", btnRow, ColSlateBtn, out uiMgr.txtBtnPin, "Fijar AR", 17);
            uiMgr.btnToggleInventario = CreateLayoutButton("Btn_Inventario", btnRow, ColSlateBtn, out _, "Órdenes (36)", 17);
            scanHud.btnSimularEscaneo = CreateLayoutButton("Btn_Simulador", btnRow, ColSlateBtn, out scanHud.txtBtnSimular, "Simulador 3D", 17);
            uiMgr.btnFinalizar = CreateLayoutButton("Btn_Finalizar", btnRow, ColSlateBtn, out _, "Reporte Final", 17);
            uiMgr.btnToggleAudio = CreateLayoutButton("Btn_Audio", btnRow, ColSlateBtn, out uiMgr.txtBtnAudio, "Audio: ON", 17);
            uiMgr.btnVolverMenu = CreateLayoutButton("Btn_Menu", btnRow, ColSlateBtn, out _, "Menú", 17);

            // Toast minimalista inferior
            var toastBox = CreateBox("Toast_Box", hudPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(680, 48), ColSubSurface, raycast: false);
            CreateAccentBar("Toast_Accent", toastBox, top: true, ColSkyAccent, 2f);
            uiMgr.txtToast = CreateText("Txt_Toast", toastBox, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 18, FontStyles.Bold, TextAlignmentOptions.Center, ColTextPrimary);
            toastBox.gameObject.SetActive(false);

            // ==================== 2. PANEL INVENTARIO (RF-05) ====================
            var invScrim = CreateFullPanel("Panel_Inventario", safeRt, ColPanelObsidian, raycast: true);
            var invUI = invScrim.gameObject.AddComponent<InventoryUI>();
            invUI.panelRoot = invScrim.gameObject;
            uiMgr.inventoryUI = invUI;

            var invCard = CreateBox("Inv_Card", invScrim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260, 740), ColPanelDark, raycast: true);
            CreateAccentBar("Inv_TopAccent", invCard, top: true, ColSkyAccent, 3f);

            CreateText("Inv_Titulo", invCard, new Vector2(0.04f, 1f), new Vector2(0.76f, 1f),
                new Vector2(0f, 1f), new Vector2(0, -18), new Vector2(0, 44), 28, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, ColTextPrimary).text =
                "LOTE DE 36 ÓRDENES · US$ 951 MILLONES";

            invUI.btnCerrar = CreateButton("Btn_Cerrar_Inv", invCard, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-28, -18), new Vector2(140, 42), ColSlateBtn, out _, "Cerrar", 18);

            CreateBox("Inv_Divider", invCard, new Vector2(0.04f, 1f), new Vector2(0.96f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0, -74), new Vector2(0, 2), ColHairline, raycast: false);

            var boxProg = CreateBox("Card_Progreso", invCard, new Vector2(0.04f, 0.51f), new Vector2(0.45f, 0.86f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateAccentBar("Prog_Bar", boxProg, top: true, ColSkyAccent, 3f);
            invUI.txtResumenProgreso = CreateText("Inv_Progreso", boxProg, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.90f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextPrimary);

            var boxTot = CreateBox("Card_Totales36", invCard, new Vector2(0.47f, 0.51f), new Vector2(0.96f, 0.86f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateAccentBar("Tot_Bar", boxTot, top: true, ColEmerald, 3f);
            invUI.txtTotales36 = CreateText("Inv_Totales36", boxTot, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.90f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextPrimary);

            CreateText("Inv_SubSelector", invCard, new Vector2(0.04f, 0.41f), new Vector2(0.96f, 0.48f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 17, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, ColTextSoft).text =
                "TOCA UNA ORDEN PARA ABRIRLA EN EL SIMULADOR 3D (ORD-01 A ORD-08)";

            var invGrid = CreateBox("Inv_Grid_8", invCard, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.40f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0), raycast: false);
            var glg = invGrid.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(276, 86);
            glg.spacing = new Vector2(14, 14);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 8; i++)
            {
                invUI.botonesOrdenes[i] = CreateLayoutButton($"Btn_Sel_ORD_{i + 1:00}", invGrid, ColSlateBtn,
                    out invUI.etiquetasOrdenes[i], $"ORD-{i + 1:00}", 19);
            }
            invScrim.gameObject.SetActive(false);

            // ==================== 3. MENÚ PRINCIPAL MINIMALISTA ====================
            var menuPanel = CreateFullPanel("Panel_Menu", safeRt, ColPanelObsidian, raycast: true);
            uiMgr.panelMenu = menuPanel.gameObject;

            var menuCard = CreateBox("Menu_Card", menuPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 620), ColPanelDark, raycast: true);
            CreateAccentBar("Menu_TopAccent", menuCard, top: true, ColPrimaryBtn, 4f);

            CreateText("Menu_Kicker", menuCard, new Vector2(0.06f, 0.87f), new Vector2(0.94f, 0.94f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 16, FontStyles.Bold, TextAlignmentOptions.Center, ColSkyAccent).text =
                "ANDES-SIM · GRUPO 4 · NRC 30188 · ING. GUILLERMO PEÑA GARCÍA";

            CreateText("Menu_Title", menuCard, new Vector2(0.06f, 0.75f), new Vector2(0.94f, 0.87f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 46, FontStyles.Bold, TextAlignmentOptions.Center, ColTextPrimary).text =
                "Las 36 Órdenes SWIFT";

            CreateText("Menu_Sub", menuCard, new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.75f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 20, FontStyles.Normal, TextAlignmentOptions.Center, ColTextSoft).text =
                "BANCO ANDINO · US$ 951 millones en juego · Impresora gp.ocx saboteada";

            var stepsRow = CreateBox("Menu_Steps", menuCard, new Vector2(0.07f, 0.44f), new Vector2(0.93f, 0.63f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0), raycast: false);
            var stepLayout = stepsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            stepLayout.spacing = 14f;
            stepLayout.childControlWidth = true;
            stepLayout.childControlHeight = true;
            stepLayout.childForceExpandWidth = true;
            stepLayout.childForceExpandHeight = true;

            CreateStepCard("Step_1", stepsRow, ColSkyAccent, "<color=#38BDF8><b>1. ESCANEA</b></color>", "Revisa monto y destino de cada orden");
            CreateStepCard("Step_2", stepsRow, new Color(0.961f, 0.620f, 0.043f), "<color=#F59E0B><b>2. INVESTIGA</b></color>", "Audita las 3 fallas y el typo en ORD-05");
            CreateStepCard("Step_3", stepsRow, ColEmerald, "<color=#10B981><b>3. BLOQUEA</b></color>", "Activa 3 reglas y deja US$ 0 robados");

            uiMgr.btnIniciarAR = CreateButton("Btn_Iniciar_AR", menuCard, new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 62), ColPrimaryBtn, out _, "Iniciar con Cámara AR", 22);

            uiMgr.btnIniciarSimulador = CreateButton("Btn_Iniciar_Sim", menuCard, new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 52), ColSlateBtn, out _, "Simulador 3D (Sin Cámara)", 19);

            uiMgr.btnAbrirGuia = CreateButton("Btn_Guia", menuCard, new Vector2(0.365f, 0.09f), new Vector2(0.365f, 0.09f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(224, 44), ColSlateBtn, out _, "Guía Rápida", 17);

            uiMgr.btnAbrirCreditos = CreateButton("Btn_Creditos", menuCard, new Vector2(0.635f, 0.09f), new Vector2(0.635f, 0.09f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(224, 44), ColSlateBtn, out _, "Créditos y Ética", 17);

            // ==================== 4. PANEL GUÍA ====================
            var guiaCard = CreateModalCard("Panel_Guia", safeRt, new Vector2(860, 580), ColSkyAccent, "GUÍA RÁPIDA EN 3 PASOS", out var guiaPanel);
            uiMgr.panelGuia = guiaPanel.gameObject;

            var guiaBodyBox = CreateBox("Guia_BodyBox", guiaCard, new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.80f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateText("Guia_Body", guiaBodyBox, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 21, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextBody).text =
                "<color=#38BDF8><b>1. Marcadores físicos (opcional con cámara)</b></color>\n" +
                "Imprime <i>ANDES_SIM_Marcadores_ORD01_08.pdf</i> (en <i>Assets/Ordenes36/Markers/</i>) o usa el <b>Simulador 3D</b> desde PC.\n\n" +
                "<color=#F59E0B><b>2. Qué hacer sobre la ficha 3D</b></color>\n" +
                "• <b>Clasifica:</b> toca BLOQUEADA, PAGADA o DETENIDA debajo de cada orden.\n" +
                "• <b>Encuentra el typo:</b> abre Órdenes (36) -> <b>ORD-05</b> y pulsa <b>TYPO :59:</b>.\n" +
                "• <b>Audita y frena:</b> marca las 3 fallas (izq.) y activa los 3 controles (der.).\n\n" +
                "<color=#10B981><b>3. Cierre</b></color>\n" +
                "Pulsa <b>Reporte Final</b> arriba para ver cuánto dinero salvaste y la pista del cómplice.";

            uiMgr.btnCerrarGuia = CreateButton("Btn_Cerrar_Guia", guiaCard, new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 50), ColPrimaryBtn, out _, "Entendido", 20);
            guiaPanel.gameObject.SetActive(false);

            // ==================== 5. PANEL FINAL (EndScenario) ====================
            var finalCard = CreateModalCard("Panel_Final", safeRt, new Vector2(960, 680), ColEmerald, "REPORTE FINAL · LAS 36 ÓRDENES", out var finalPanel);
            uiMgr.panelFinal = finalPanel.gameObject;

            var finalBoxRes = CreateBox("Final_Box_Res", finalCard, new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.81f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateAccentBar("Final_Res_Bar", finalBoxRes, top: true, ColSkyAccent, 3f);
            uiMgr.txtFinalResumen = CreateText("Final_Resumen", finalBoxRes, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 21, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextPrimary);

            var finalBoxPista = CreateBox("Final_Box_Pista", finalCard, new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.40f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateAccentBar("Final_Pista_Bar", finalBoxPista, top: true, new Color(0.961f, 0.620f, 0.043f), 3f);
            uiMgr.txtFinalPistaComplice = CreateText("Final_Pista", finalBoxPista, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 19, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextBody);

            uiMgr.btnReiniciarFinal = CreateButton("Btn_Reiniciar_Final", finalCard, new Vector2(0.35f, 0.09f), new Vector2(0.35f, 0.09f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 52), ColPrimaryBtn, out _, "Reiniciar", 20);

            uiMgr.btnMenuDesdeFinal = CreateButton("Btn_Menu_Final", finalCard, new Vector2(0.65f, 0.09f), new Vector2(0.65f, 0.09f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260, 52), ColSlateBtn, out _, "Volver al Menú", 20);
            finalPanel.gameObject.SetActive(false);

            // ==================== 6. PANEL CRÉDITOS Y ÉTICA ====================
            var credCard = CreateModalCard("Panel_Creditos", safeRt, new Vector2(900, 640), ColSkyAccent, "CRÉDITOS Y CUMPLIMIENTO ÉTICO", out var credPanel);
            uiMgr.panelCreditos = credPanel.gameObject;

            var credBox = CreateBox("Cred_Box", credCard, new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.81f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateText("Cred_Body", credBox, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 19, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextBody).text =
                "<color=#38BDF8><b>Equipo · Universidad Continental</b></color>\n" +
                "• Curso: Desarrollo de Videojuegos · NRC <b>30188</b> · <b>Grupo 4</b>\n" +
                "• Docente: <b>Ing. Guillermo Peña García</b>\n\n" +
                "<color=#38BDF8><b>Tecnología, Assets y Licencias Libres</b></color>\n" +
                "• Unity 6 (6000.5.10f1) · Vuforia Engine 11.4.4 · Liberation Sans (SIL OFL)\n" +
                "• Modelos 3D (.fbx en Blender) y audio SOC (.wav) propios (CC-BY / MIT educativa)\n" +
                "• Asistencia técnica y de arquitectura: Gemini / Antigravity MCP\n\n" +
                "<color=#10B981><b>Ética y Legalidad</b></color>\n" +
                "Simulación exclusivamente educativa y defensiva (Leyes N.° 30096 y N.° 29733). " +
                "Entidades ficticias: <i>BANCO ANDINO</i>, <i>Banco Corresponsal Internacional</i> y <i>Banco Pacífico Insular</i>.";

            uiMgr.btnCerrarCreditos = CreateButton("Btn_Cerrar_Cred", credCard, new Vector2(0.5f, 0.095f), new Vector2(0.5f, 0.095f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 48), ColPrimaryBtn, out _, "Cerrar", 19);
            credPanel.gameObject.SetActive(false);

            // ==================== 7. ASISTENTE ROBOT 3D VOLADOR (ANDES-BOT + 7 FASES KILL CHAIN) ====================
            BuildTutorialDroneGuide(safeRt);
        }

        static void BuildTutorialDroneGuide(RectTransform safeRt)
        {
            var botGo = new GameObject("ANDES_BOT_Guide");
            var bot = botGo.AddComponent<TutorialDroneGuide>();
            bot.materialBase = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Ficha_Estado.mat");
            bot.clip01IntroBanco = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_01_intro_banco.wav");
            bot.clip02KillChain1a4 = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_02_killchain_1_4.wav");
            bot.clip03KillChain5a7 = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_03_killchain_5_7.wav");
            bot.clip04AtaqueClasificar = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_04_ataque_clasificar.wav");
            bot.clip05AnalisisTypo = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_05_analisis_typo.wav");
            bot.clip06DefensaSolucion = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_06_defensa_solucion.wav");
            bot.clip07VictoriaCierre = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/Tutorial/tut_07_victoria_cierre.wav");

            // Botón flotante discreto en esquina inferior derecha para ocultar/mostrar el Bot
            bot.btnToggleCollapse = CreateButton("Btn_Toggle_Bot", safeRt,
                new Vector2(0.985f, 0.015f), new Vector2(0.985f, 0.015f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(170, 42), ColSlateBtn, out bot.txtToggleCollapse, "Ocultar Bot", 15);

            // Tarjeta compacta inferior de diálogo del robot volador
            var botCard = CreateBox("Panel_Bot_Tutorial", safeRt,
                new Vector2(0.02f, 0.015f), new Vector2(0.88f, 0.015f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0, 142), new Color(0.043f, 0.075f, 0.135f, 0.94f), raycast: true);
            bot.panelBotCard = botCard.gameObject;

            var accentBar = CreateAccentBar("Bot_AccentBar", botCard, top: true, ColSkyAccent, 3.5f);
            bot.imgAccentBar = accentBar.GetComponent<Image>();

            bot.txtStepBadge = CreateText("Bot_Badge", botCard,
                new Vector2(0.018f, 0.72f), new Vector2(0.60f, 0.94f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, 16, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, ColSkyAccent);

            // Botonera compacta arriba a la derecha de la tarjeta del Bot
            bot.btnPrev = CreateButton("Bot_Btn_Prev", botCard,
                new Vector2(0.62f, 0.83f), new Vector2(0.69f, 0.83f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(0, 32), ColSlateBtn, out _, "< Ant", 14);
            bot.btnRepeat = CreateButton("Bot_Btn_Repeat", botCard,
                new Vector2(0.70f, 0.83f), new Vector2(0.79f, 0.83f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(0, 32), ColSlateBtn, out _, "Repetir", 14);
            bot.btnNext = CreateButton("Bot_Btn_Next", botCard,
                new Vector2(0.80f, 0.83f), new Vector2(0.88f, 0.83f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(0, 32), ColPrimaryBtn, out _, "Sig >", 14);
            bot.btnKillChain = CreateButton("Bot_Btn_KillChain", botCard,
                new Vector2(0.89f, 0.83f), new Vector2(0.985f, 0.83f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(0, 32), new Color(0.58f, 0.34f, 0.04f, 0.98f), out _, "7 Fases", 14);

            bot.txtSubtitle = CreateText("Bot_Subtitle", botCard,
                new Vector2(0.018f, 0.30f), new Vector2(0.982f, 0.68f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, 16, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, ColTextPrimary);

            bot.txtActionHint = CreateText("Bot_ActionHint", botCard,
                new Vector2(0.018f, 0.04f), new Vector2(0.982f, 0.28f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, 15, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, ColEmerald);

            // Panel Modal Interactivo: Las 7 Fases de la Cyber Kill Chain (Caso Banco Andino)
            var kcCard = CreateModalCard("Panel_KillChain_7Fases", safeRt, new Vector2(1060, 700),
                new Color(1f, 0.76f, 0.29f), "CYBER KILL CHAIN · LAS 7 FASES DEL ATAQUE AL BANCO", out var kcPanel);
            bot.panelKillChain = kcPanel.gameObject;

            var kcBox = CreateBox("KC_BodyBox", kcCard, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.82f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateText("KC_Body", kcBox, new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.96f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 18, FontStyles.Normal, TextAlignmentOptions.TopLeft, ColTextBody).text =
                "<color=#38BDF8><b>1. RECONOCIMIENTO (Investigar):</b></color> Identificaron correos y roles de empleados del banco.\n" +
                "<color=#38BDF8><b>2. ARMAMENTO (Preparar):</b></color> Prepararon un currículum falso con un enlace a malware.\n" +
                "<color=#F59E0B><b>3. ENTREGA (Enviar):</b></color> Ene. 2015: enviaron el falso CV a 16 correos internos del banco.\n" +
                "<color=#F59E0B><b>4. EXPLOTACIÓN (Ejecutar):</b></color> Al menos 3 computadoras descargaron y ejecutaron el archivo.\n" +
                "<color=#EF4444><b>5. INSTALACIÓN (Persistir):</b></color> Instalaron una puerta trasera que permaneció oculta todo 2015.\n" +
                "<color=#EF4444><b>6. COMANDO Y CONTROL (Controlar):</b></color> Movimiento lateral hasta la terminal SWIFT y parcheo de 2 bytes en la impresora <b>gp.ocx</b>.\n" +
                "<color=#EF4444><b>7. ACCIONES SOBRE EL OBJETIVO:</b></color> 4 feb. 2016: <b>36 órdenes SWIFT por US$ 951M</b> (US$ 81M robados, US$ 20M detenidos por el typo «Fandation»).\n\n" +
                "<color=#10B981><b>REGLA DE DEFENSA (Lockheed Martin):</b></color> El atacante necesita completar las 7 fases; <b>basta romper UNA</b> con nuestros 3 controles (Límites/Horario, Doble Firma MFA y Lista Blanca KYC) para detener el robo.";

            bot.btnCloseKillChain = CreateButton("Btn_Cerrar_KC", kcCard, new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 48), ColPrimaryBtn, out _, "Entendido", 19);
            kcPanel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Helpers UI & Editor
        static RectTransform CreateModalCard(string panelName, Transform parent, Vector2 size, Color accentCol, string title, out RectTransform panelOut)
        {
            panelOut = CreateFullPanel(panelName, parent, ColPanelObsidian, raycast: true);
            var card = CreateBox($"{panelName}_Card", panelOut, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, size, ColPanelDark, raycast: true);
            CreateAccentBar($"{panelName}_Accent", card, top: true, accentCol, 3f);
            CreateText($"{panelName}_Title", card, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.96f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 28, FontStyles.Bold, TextAlignmentOptions.Center, ColTextPrimary).text = title;
            CreateBox($"{panelName}_Divider", card, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.84f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 2), ColHairline, raycast: false);
            return card;
        }

        static void CreateStepCard(string name, Transform parent, Color accentCol, string stepTitle, string stepDesc)
        {
            var card = CreateBox(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, ColSubSurface, raycast: false);
            CreateAccentBar($"{name}_Bar", card, top: true, accentCol, 3f);
            CreateText($"{name}_Txt", card, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.88f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 17, FontStyles.Normal, TextAlignmentOptions.Center, ColTextBody).text =
                $"{stepTitle}\n<size=88%>{stepDesc}</size>";
        }

        static RectTransform CreateAccentBar(string name, Transform parent, bool top, Color color, float height)
        {
            float y = top ? 1f : 0f;
            return CreateBox(name, parent, new Vector2(0f, y), new Vector2(1f, y),
                new Vector2(0.5f, y), Vector2.zero, new Vector2(0, height), color, raycast: false);
        }

        static RectTransform CreateFullPanel(string name, Transform parent, Color bgColor, bool raycast)
        {
            return CreateBox(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, bgColor, raycast);
        }

        static RectTransform CreateBox(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                       Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = raycast;
            return rt;
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                          Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, float size, FontStyles style,
                                          TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.enableAutoSizing = true;
            t.fontSizeMin = size * 0.5f;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            t.raycastTarget = false;
            t.text = name;
            return t;
        }

        static Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                   Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor,
                                   out TMP_Text label, string text, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var bgImage = go.GetComponent<Image>();
            bgImage.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bgImage;

            label = CreateText("Text", go.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-16, -8), fontSize, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            label.text = text;
            return btn;
        }

        static Button CreateLayoutButton(string name, Transform parent, Color bgColor, out TMP_Text label, string text, float fontSize)
        {
            return CreateButton(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, bgColor, out label, text, fontSize);
        }

        static void SetProp(SerializedObject so, string name, System.Action<SerializedProperty> set)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogError($"[Setup] Propiedad Vuforia no encontrada: {name}"); return; }
            set(p);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
