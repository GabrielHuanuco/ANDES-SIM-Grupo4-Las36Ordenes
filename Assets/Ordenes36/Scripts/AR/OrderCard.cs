using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Diorama Holográfico AR + Tablero de Tarjetas 3D para ANDES-SIM Escenario 4 («Las 36 órdenes»).
    /// - Anclado espacialmente sobre el marcador físico (base Blender + nodos 3D + impresora gp.ocx + arco SWIFT + escudo).
    /// - Consola de tarjetas inclinada ergonómicamente con seguimiento suave en eje Y para lectura cómoda en móvil.
    /// - Incluye clasificación interactiva (RF-02), inspector léxico Levenshtein (RF-03), motor de reglas (RF-04)
    ///   y matriz 6x6 interactiva de las 36 órdenes (US$ 951M).
    /// - Cumple Regla Ética #3: usa exclusivamente BANCO ANDINO, Banco Corresponsal Internacional y Banco Pacífico Insular.
    /// </summary>
    public class OrderCard : MonoBehaviour
    {
        [Serializable]
        public struct DioramaModels
        {
            public GameObject baseHolografica;
            public GameObject bancoAndinoNode;
            public GameObject corresponsalNyNode;
            public GameObject bancoPacificoNode;
            public GameObject impresoraGpOcx;
            public GameObject paqueteMt103;
            public GameObject escudoSwift;
            public GameObject lupaForense;
        }

        [Header("Materiales Base (URP)")]
        public Material materialBase;
        public Material materialHolograma;

        [Header("Modelos 3D de Blender")]
        public DioramaModels modelos;

        [Header("Efectos de Escaneo y Diorama Espacial")]
        public LaserScanEffect laserScan;
        public Transform tableroConsola;
        public Transform nodoAndino;
        public Transform nodoCorresponsal;
        public Transform nodoPacifico;
        public Transform radarJupiter;
        public Transform impresora3D;
        public ParticleSystem fxImpresoraChispas;
        public Transform paqueteViajero;
        public Renderer paqueteRenderer;
        public TrailRenderer paqueteTrail;
        public LineRenderer arcoSwift;
        public Transform escudoBarrera;
        public Renderer escudoRenderer;
        public ParticleSystem fxEscudoBloqueo;
        public Transform lupaForense3D;

        [Header("Tarjeta Central (Orden SWIFT MT103)")]
        public TMP_Text titulo;
        public TMP_Text referencia;
        public TMP_Text monto;
        public TMP_Text beneficiario;
        public TMP_Text destino;
        public TMP_Text estado;
        public TMP_Text nota;
        public Renderer marco;
        public Renderer insigniaEstado;
        public Renderer franjaSuperiorCentral;

        [Header("Botones 3D de Clasificación (RF-02) e Inspección Typo (RF-03)")]
        public Renderer[] fondosClasificar = new Renderer[3];
        public Renderer[] marcosClasificar = new Renderer[3];
        public TMP_Text[] textosClasificar = new TMP_Text[3];
        public Renderer fondoBtnTypo;
        public Renderer marcoBtnTypo;
        public TMP_Text textoBtnTypo;

        [Header("Pestañas 3D Superiores (Ciclo)")]
        public Renderer tab3DAtaque;
        public Renderer tab3DAnalisis;
        public Renderer tab3DDefensa;
        public Renderer fondoTabAtaque;
        public Renderer fondoTabAnalisis;
        public Renderer fondoTabDefensa;

        [Header("Tarjeta 3D de Explicación Técnica del Ciclo")]
        public Renderer marcoExplicacion3D;
        public Renderer cabExplicacion3D;
        public TMP_Text tituloExplicacion3D;
        public TMP_Text cuerpoExplicacion3D;

        [Header("Tarjetas 3D Izquierdas (Análisis: 3 Vulnerabilidades)")]
        public Renderer[] marcosVuln = new Renderer[3];
        public Renderer[] acentosVuln = new Renderer[3];
        public Renderer[] fondosVuln = new Renderer[3];
        public TMP_Text[] textosVuln = new TMP_Text[3];

        [Header("Tarjetas 3D Derechas (Defensa: 3 Controles)")]
        public Renderer[] marcosDef = new Renderer[3];
        public Renderer[] acentosDef = new Renderer[3];
        public Renderer[] fondosDef = new Renderer[3];
        public TMP_Text[] textosDef = new TMP_Text[3];

        [Header("Tarjeta 3D Inferior: Resumen SWIFT + Matriz Interactiva 6x6")]
        public Renderer marcoFlujo3D;
        public TMP_Text tituloFlujo;
        public TMP_Text explicacionFlujo;
        public Renderer[] cuadros36 = new Renderer[36];

        [Header("Animación y Orientación AR")]
        public bool seguimientoSuaveEnY = true;
        public float inclinacionConsolaDeg = -22f;
        public float duracionAparicion = 0.42f;
        public float duracionDesaparicion = 0.20f;
        public float amplitudFlotado = 0.0025f;
        public float velocidadFlotado = 1.8f;

        Vector3 _escalaBase;
        Vector3 _posConsolaBase;
        Coroutine _anim;
        bool _visible;
        bool _typoHighlightActive;
        MaterialPropertyBlock _mpb;
        Color _colorEstado = Color.white;
        OrderData _data;
        int _totalOrdenes = 36;
        float _recorridoT;
        float _lastDeflectSfxTime = -5f;
        float _lastBreachSfxTime = -5f;
        bool _prevDefensaActiva;

        // Paleta Cyber-Slate minimalista de bajo cansancio visual
        static readonly Color ColFondoOscuro      = new Color(0.043f, 0.067f, 0.125f); // #0B1120
        static readonly Color ColFondoTarjeta     = new Color(0.067f, 0.094f, 0.153f); // #111827
        static readonly Color ColFondoSubpanel    = new Color(0.118f, 0.161f, 0.231f); // #1E293B
        static readonly Color ColCabBanco         = new Color(0.094f, 0.145f, 0.235f);
        static readonly Color ColCabVuln          = new Color(0.180f, 0.125f, 0.045f);
        static readonly Color ColCabDef           = new Color(0.045f, 0.175f, 0.135f);
        static readonly Color ColRojo             = new Color(0.937f, 0.267f, 0.267f); // #EF4444
        static readonly Color ColRojoFondoActivo  = new Color(0.240f, 0.055f, 0.065f);
        static readonly Color ColAmbar            = new Color(0.961f, 0.620f, 0.043f); // #F59E0B
        static readonly Color ColAmbarFondoActivo = new Color(0.200f, 0.125f, 0.025f);
        static readonly Color ColVerde            = new Color(0.063f, 0.725f, 0.506f); // #10B981
        static readonly Color ColVerdeFondoActivo = new Color(0.024f, 0.195f, 0.145f);
        static readonly Color ColCian             = new Color(0.220f, 0.741f, 0.973f); // #38BDF8
        static readonly Color ColOro              = new Color(0.984f, 0.749f, 0.141f); // #FBBF24
        static readonly Color ColGris             = new Color(0.580f, 0.639f, 0.722f); // #94A3B8
        static readonly Color ColBordeInactivo    = new Color(0.200f, 0.255f, 0.333f); // #334155

        public bool Visible => _visible;
        public OrderData Data => _data;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            EnsureValidMaterialsAndHierarchy();

            _escalaBase = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            if (tableroConsola != null) _posConsolaBase = tableroConsola.localPosition;
            transform.localScale = Vector3.zero;
        }

        void OnEnable()
        {
            if (GameManager.I != null)
                GameManager.I.OnStateChanged += RefreshVisuals;
        }

        void OnDisable()
        {
            if (GameManager.I != null)
                GameManager.I.OnStateChanged -= RefreshVisuals;
        }

        public void Bind(OrderData o, int totalOrdenes)
        {
            _data = o;
            _totalOrdenes = totalOrdenes;
            _typoHighlightActive = o != null && o.tieneTypo && GameManager.I != null && GameManager.I.TypoFandationSolved;
            if (GameManager.I != null)
            {
                GameManager.I.OnStateChanged -= RefreshVisuals;
                GameManager.I.OnStateChanged += RefreshVisuals;
            }
            RefreshVisuals();
        }

        public void EnsureValidMaterialsAndHierarchy()
        {
            if (materialBase == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit")
                      ?? Shader.Find("Unlit/Color")
                      ?? Shader.Find("Sprites/Default");
                materialBase = new Material(sh);
            }

            if (materialHolograma == null)
            {
                var hsh = Shader.Find("AndesSim/HologramGrid") ?? materialBase.shader;
                materialHolograma = new Material(hsh);
            }

            if (tab3DAtaque == null || paqueteViajero == null || marcoExplicacion3D == null)
            {
                BuildAestheticRig(
                    materialBase,
                    CreateColoredMat(materialBase, ColFondoTarjeta),
                    CreateColoredMat(materialBase, ColFondoSubpanel),
                    CreateColoredMat(materialBase, ColCabBanco),
                    CreateColoredMat(materialBase, ColCabVuln),
                    CreateColoredMat(materialBase, ColCabDef),
                    CreateColoredMat(materialBase, ColBordeInactivo),
                    materialHolograma,
                    modelos
                );
            }
            else
            {
                foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.GetComponent<TMP_Text>() != null) continue;
                    if (mr.sharedMaterial == null)
                        mr.sharedMaterial = materialBase;
                }
            }
        }

        static Material CreateColoredMat(Material template, Color c)
        {
            var m = new Material(template);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            return m;
        }

        /// <summary>
        /// Construye el diorama 3D completo (modelos Blender + base holográfica + arco SWIFT + consola de tarjetas).
        /// </summary>
        public void BuildAestheticRig(
            Material matEstado,
            Material matFondo,
            Material matSubpanel,
            Material matCabBanco,
            Material matCabVuln,
            Material matCabDef,
            Material matLinea,
            Material matHolo,
            DioramaModels modelAssets,
            Material matSparkRed = null,
            Material matSparkGreen = null)
        {
            materialBase = matEstado;
            materialHolograma = matHolo != null ? matHolo : matEstado;
            modelos = modelAssets;

            // Limpia hijos previos para reconstrucción reproducible
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            BuildDioramaLayer(matEstado, materialHolograma, matSparkRed, matSparkGreen);
            BuildCardConsoleLayer(matEstado, matFondo, matSubpanel, matCabBanco, matCabVuln, matCabDef, matLinea);
        }

        void BuildDioramaLayer(Material matEstado, Material matHolo, Material matSparkRed, Material matSparkGreen)
        {
            var diorama = new GameObject("Diorama_3D").transform;
            diorama.SetParent(transform, false);

            // 1. Base holográfica de Blender enmarcando el marcador físico (20 x 14.1 cm)
            if (modelos.baseHolografica != null)
            {
                var baseGo = InstantiateModel(modelos.baseHolografica, "Base_Holografica_AR", diorama,
                    new Vector3(0f, 0.001f, 0f), Quaternion.Euler(0f, 180f, 0f));
                baseGo.transform.localScale = Vector3.one * 1.08f;
            }

            // Rejilla holográfica sutil sobre el papel
            var gridPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            gridPlane.name = "Plano_Grid_Holografico";
            DestroyImmediate(gridPlane.GetComponent<Collider>());
            gridPlane.transform.SetParent(diorama, false);
            gridPlane.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            gridPlane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            gridPlane.transform.localScale = new Vector3(0.195f, 0.136f, 1f);
            var gr = gridPlane.GetComponent<MeshRenderer>();
            gr.sharedMaterial = matHolo;
            gr.shadowCastingMode = ShadowCastingMode.Off;
            gr.receiveShadows = false;

            // Efecto de barrido láser al detectar el marcador
            var scanGo = new GameObject("Laser_Scan_Controller");
            scanGo.transform.SetParent(diorama, false);
            laserScan = scanGo.AddComponent<LaserScanEffect>();
            laserScan.Initialize(matHolo);

            // 2. Tres edificios/nodos Blender en el puente trasero del marco AR (z = +0.073 m)
            float zBridge = 0.073f;
            float yDock = 0.015f;
            nodoAndino = PlaceNodeModel(modelos.bancoAndinoNode, "Nodo_BancoAndino", diorama,
                new Vector3(-0.048f, yDock, zBridge), "BANCO ANDINO");
            nodoCorresponsal = PlaceNodeModel(modelos.corresponsalNyNode, "Nodo_CorresponsalNY", diorama,
                new Vector3(0.000f, yDock, zBridge), "CORRESPONSAL INTL");
            nodoPacifico = PlaceNodeModel(modelos.bancoPacificoNode, "Nodo_BancoPacifico", diorama,
                new Vector3(0.048f, yDock, zBridge), "PACÍFICO INSULAR");

            if (nodoCorresponsal != null)
                radarJupiter = FindChildRecursive(nodoCorresponsal, "Radar_Ring_Jupiter");

            // 3. Impresora gp.ocx en el puerto izquierdo delantero
            if (modelos.impresoraGpOcx != null)
            {
                var imp = InstantiateModel(modelos.impresoraGpOcx, "Impresora_GPOCX", diorama,
                    new Vector3(-0.120f, 0.012f, -0.043f), Quaternion.Euler(0f, 160f, 0f));
                impresora3D = imp.transform;
                fxImpresoraChispas = CreateSparkSystem("FX_Impresora_Error", impresora3D, new Vector3(0f, 0.025f, 0f), ColRojo, 8, matSparkRed);
            }

            // 4. Arco 3D curvo SWIFT entre los 3 nodos
            var arcGo = new GameObject("Arco_Ruta_SWIFT");
            arcGo.transform.SetParent(diorama, false);
            arcoSwift = arcGo.AddComponent<LineRenderer>();
            arcoSwift.useWorldSpace = false;
            arcoSwift.startWidth = 0.0028f;
            arcoSwift.endWidth = 0.0028f;
            arcoSwift.positionCount = 25;
            arcoSwift.sharedMaterial = matEstado;
            arcoSwift.shadowCastingMode = ShadowCastingMode.Off;
            arcoSwift.receiveShadows = false;
            for (int i = 0; i < 25; i++)
            {
                float u = i / 24f;
                arcoSwift.SetPosition(i, SampleSwiftArc(u));
            }

            // 5. Paquete MT103 viajero con TrailRenderer
            GameObject pktGo;
            if (modelos.paqueteMt103 != null)
            {
                pktGo = InstantiateModel(modelos.paqueteMt103, "Paquete_MT103_Viajero", diorama,
                    SampleSwiftArc(0f), Quaternion.identity);
                paqueteRenderer = pktGo.GetComponentInChildren<Renderer>();
            }
            else
            {
                pktGo = MakeBox("Paquete_MT103_Viajero", diorama, SampleSwiftArc(0f), new Vector3(0.018f, 0.008f, 0.012f), matEstado, false);
                paqueteRenderer = pktGo.GetComponent<Renderer>();
            }
            paqueteViajero = pktGo.transform;
            paqueteTrail = pktGo.AddComponent<TrailRenderer>();
            paqueteTrail.time = 0.45f;
            paqueteTrail.startWidth = 0.005f;
            paqueteTrail.endWidth = 0.0005f;
            paqueteTrail.sharedMaterial = matHolo;
            paqueteTrail.shadowCastingMode = ShadowCastingMode.Off;

            // 6. Escudo SWIFT (Modo Defensa) + partículas de rebote
            GameObject escGo;
            if (modelos.escudoSwift != null)
            {
                escGo = InstantiateModel(modelos.escudoSwift, "Escudo_Barrera_Defensa", diorama,
                    new Vector3(-0.024f, 0.032f, zBridge), Quaternion.Euler(0f, 90f, 0f));
                escudoRenderer = escGo.GetComponentInChildren<Renderer>();
            }
            else
            {
                escGo = MakeBox("Escudo_Barrera_Defensa", diorama, new Vector3(-0.024f, 0.045f, zBridge), new Vector3(0.005f, 0.045f, 0.035f), matHolo, false);
                escudoRenderer = escGo.GetComponent<Renderer>();
            }
            escudoBarrera = escGo.transform;
            fxEscudoBloqueo = CreateSparkSystem("FX_Escudo_Bloqueo", escudoBarrera, new Vector3(0f, 0.025f, -0.005f), ColVerde, 14, matSparkGreen);
            escGo.SetActive(false);

            // 7. Lupa Forense 3D para inspección de «SHALIKA FANDATION»
            if (modelos.lupaForense != null)
            {
                var lupaGo = InstantiateModel(modelos.lupaForense, "Lupa_Forense_3D", diorama,
                    new Vector3(0.068f, 0.172f, 0.018f), Quaternion.Euler(-15f, -20f, 0f));
                lupaForense3D = lupaGo.transform;
                lupaGo.SetActive(false);
            }
        }

        void BuildCardConsoleLayer(
            Material matEstado, Material matFondo, Material matSubpanel,
            Material matCabBanco, Material matCabVuln, Material matCabDef, Material matLinea)
        {
            // Consola holográfica inclinada ergonómicamente sobre la mesa (ancho ~29 cm, 1 mm = 0.00054 m)
            var consolaRoot = new GameObject("Tablero_Consola_3D").transform;
            consolaRoot.SetParent(transform, false);
            consolaRoot.localPosition = new Vector3(0f, 0.172f, 0.030f);
            consolaRoot.localRotation = Quaternion.Euler(inclinacionConsolaDeg, 0f, 0f);
            tableroConsola = consolaRoot;

            var mm = new GameObject("Contenido_mm").transform;
            mm.SetParent(consolaRoot, false);
            mm.localScale = Vector3.one * 0.00054f;

            var font = TMP_Settings.defaultFontAsset;
            var gris = ColGris;

            // 1. Pestañas 3D Superiores (Flujo Didáctico)
            var tabs3D = new GameObject("Tabs_3D_Ciclo").transform;
            tabs3D.SetParent(mm, false);
            tabs3D.localPosition = new Vector3(0, 146, 0);

            Make3DTab("Tab3D_Ataque", tabs3D, new Vector3(-182, 0, 0), new Vector3(170, 24, 3),
                matEstado, matFondo, font, "1 · QUÉ PASÓ (ATAQUE)",
                Interactive3DCard.CardAction.SetPhaseAtaque, out tab3DAtaque, out fondoTabAtaque);

            Make3DTab("Tab3D_Analisis", tabs3D, new Vector3(0, 0, 0), new Vector3(170, 24, 3),
                matEstado, matFondo, font, "2 · POR QUÉ FALLÓ",
                Interactive3DCard.CardAction.SetPhaseAnalisis, out tab3DAnalisis, out fondoTabAnalisis);

            Make3DTab("Tab3D_Defensa", tabs3D, new Vector3(182, 0, 0), new Vector3(170, 24, 3),
                matEstado, matFondo, font, "3 · CÓMO FRENARLO",
                Interactive3DCard.CardAction.SetPhaseDefensa, out tab3DDefensa, out fondoTabDefensa);

            // 2. Tarjeta 3D Superior: Explicación Didáctica
            var expCard = new GameObject("Tarjeta_3D_Explicacion").transform;
            expCard.SetParent(mm, false);
            expCard.localPosition = new Vector3(0, 102, 0);

            marcoExplicacion3D = MakeBox("Marco_Exp", expCard, new Vector3(0, 0, 1.4f), new Vector3(538, 42, 2), matEstado, false).GetComponent<Renderer>();
            var fondoExp = MakeBox("Fondo_Exp", expCard, Vector3.zero, new Vector3(534, 39, 3), matFondo, true);
            AttachInteractive(fondoExp, Interactive3DCard.CardAction.StepCycle);

            cabExplicacion3D = MakeBox("Franja_Exp", expCard, new Vector3(0, 12.5f, -1.7f), new Vector3(534, 14, 1), matCabBanco, false).GetComponent<Renderer>();
            tituloExplicacion3D = MakeText("Titulo_Exp", expCard, font, new Vector2(0, 12.5f), new Vector2(516, 12), 34, TextAlignmentOptions.MidlineLeft, Color.white, true);
            cuerpoExplicacion3D = MakeText("Cuerpo_Exp", expCard, font, new Vector2(0, -6.5f), new Vector2(516, 22), 28, TextAlignmentOptions.MidlineLeft, new Color(0.88f, 0.92f, 0.96f), false);

            // 3. Tarjeta 3D Central (Orden SWIFT MT103 + Clasificación RF-02 + Typo RF-03)
            var centerCard = new GameObject("Tarjeta_Central_Orden").transform;
            centerCard.SetParent(mm, false);
            centerCard.localPosition = new Vector3(0, 8, 0);

            marco = MakeBox("Marco", centerCard, new Vector3(0, 0, 1.5f), new Vector3(204, 134, 2), matEstado, false).GetComponent<Renderer>();
            var fondoCentral = MakeBox("Fondo", centerCard, Vector3.zero, new Vector3(198, 128, 3), matFondo, true);
            AttachInteractive(fondoCentral, Interactive3DCard.CardAction.StepCycle);

            franjaSuperiorCentral = MakeBox("Cabecera", centerCard, new Vector3(0, 52, -1.7f), new Vector3(198, 22, 1), matCabBanco, false).GetComponent<Renderer>();
            MakeBox("Chip_Monto", centerCard, new Vector3(0, 23, -1.6f), new Vector3(186, 17, 0.8f), matSubpanel, false);
            MakeBox("Chip_Benef", centerCard, new Vector3(0, 4, -1.6f), new Vector3(186, 17, 0.8f), matSubpanel, false);
            MakeBox("Chip_Dest", centerCard, new Vector3(0, -15, -1.6f), new Vector3(186, 17, 0.8f), matSubpanel, false);

            insigniaEstado = MakeBox("Insignia_Estado", centerCard, new Vector3(-52, -35, -1.8f), new Vector3(82, 15, 1.2f), matEstado, false).GetComponent<Renderer>();

            titulo = MakeText("Titulo", centerCard, font, new Vector2(-2, 52), new Vector2(186, 18), 54, TextAlignmentOptions.MidlineLeft, Color.white, true);
            MakeText("Banco", centerCard, font, new Vector2(-2, 52), new Vector2(186, 18), 36, TextAlignmentOptions.MidlineRight, ColCian, true).text = "BANCO ANDINO";
            referencia = MakeText("Referencia", centerCard, font, new Vector2(0, 36), new Vector2(186, 9), 34, TextAlignmentOptions.MidlineLeft, gris, false);

            MakeText("L_Monto", centerCard, font, new Vector2(-62, 23), new Vector2(56, 12), 34, TextAlignmentOptions.MidlineLeft, ColCian, true).text = "MONTO (:32A:)";
            monto = MakeText("Monto", centerCard, font, new Vector2(28, 23), new Vector2(122, 15), 72, TextAlignmentOptions.MidlineLeft, ColOro, true);

            MakeText("L_Benef", centerCard, font, new Vector2(-62, 4), new Vector2(56, 12), 34, TextAlignmentOptions.MidlineLeft, ColCian, true).text = "BENEF. (:59:)";
            beneficiario = MakeText("Beneficiario", centerCard, font, new Vector2(28, 4), new Vector2(122, 16), 44, TextAlignmentOptions.MidlineLeft, Color.white, true);

            MakeText("L_Dest", centerCard, font, new Vector2(-62, -15), new Vector2(56, 12), 34, TextAlignmentOptions.MidlineLeft, ColCian, true).text = "DESTINO (:57A:)";
            destino = MakeText("Destino", centerCard, font, new Vector2(28, -15), new Vector2(122, 16), 42, TextAlignmentOptions.MidlineLeft, Color.white, true);

            estado = MakeText("Estado", centerCard, font, new Vector2(-52, -35), new Vector2(78, 13), 40, TextAlignmentOptions.Center, ColFondoOscuro, true);
            estado.transform.localPosition += new Vector3(0, 0, -0.6f);
            nota = MakeText("Nota", centerCard, font, new Vector2(44, -35), new Vector2(96, 15), 30, TextAlignmentOptions.MidlineLeft, gris, false);

            // Fila de clasificación interactiva (RF-02) + botón Auditar Typo :59: (RF-03)
            fondosClasificar = new Renderer[3];
            marcosClasificar = new Renderer[3];
            textosClasificar = new TMP_Text[3];
            var clsActions = new[] {
                Interactive3DCard.CardAction.ClassifyBloqueada,
                Interactive3DCard.CardAction.ClassifyPagada,
                Interactive3DCard.CardAction.ClassifyRetenida
            };
            string[] clsLabels = { "BLOQUEADA", "PAGADA", "DETENIDA" };
            for (int c = 0; c < 3; c++)
            {
                float bx = -64f + c * 44f;
                MakeMiniButton($"Btn_Cls_{c}", centerCard, new Vector3(bx, -53, -1.6f), new Vector3(41, 13, 2.5f),
                    matEstado, matSubpanel, font, clsLabels[c], clsActions[c],
                    out marcosClasificar[c], out fondosClasificar[c], out textosClasificar[c]);
            }

            MakeMiniButton("Btn_Auditar_Typo", centerCard, new Vector3(68, -53, -1.6f), new Vector3(48, 13, 2.5f),
                matEstado, matCabVuln, font, "TYPO :59:", Interactive3DCard.CardAction.InspectTypo,
                out marcoBtnTypo, out fondoBtnTypo, out textoBtnTypo);

            // 4. Columna Izquierda (3 Fallas MT103)
            var leftCol = new GameObject("Columna_Izquierda_Analisis").transform;
            leftCol.SetParent(mm, false);
            leftCol.localPosition = new Vector3(-190, 8, 0);

            MakeBox("Marco_Cab_Analisis", leftCol, new Vector3(0, 58, 0.8f), new Vector3(164, 16.5f, 2), matLinea, false);
            MakeBox("Cab_Analisis", leftCol, new Vector3(0, 58, 0), new Vector3(162, 15, 3), matCabVuln, false);
            MakeText("Txt_Cab_Analisis", leftCol, font, new Vector2(0, 58), new Vector2(154, 13), 34,
                TextAlignmentOptions.Center, ColAmbar, true).text = "POR QUÉ FALLÓ (TOCAR)";

            var accionesItems = new[] {
                Interactive3DCard.CardAction.ToggleItem0,
                Interactive3DCard.CardAction.ToggleItem1,
                Interactive3DCard.CardAction.ToggleItem2
            };
            marcosVuln = new Renderer[3]; acentosVuln = new Renderer[3]; fondosVuln = new Renderer[3]; textosVuln = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                MakeSideCard($"Tarjeta_Vuln_{i + 1}", leftCol, new Vector3(0, 26f - i * 40f, 0), new Vector3(162, 34, 3),
                    matLinea, matFondo, font, accionesItems[i],
                    out marcosVuln[i], out acentosVuln[i], out fondosVuln[i], out textosVuln[i]);
            }

            // 5. Columna Derecha (3 Reglas Defensa)
            var rightCol = new GameObject("Columna_Derecha_Defensa").transform;
            rightCol.SetParent(mm, false);
            rightCol.localPosition = new Vector3(190, 8, 0);

            MakeBox("Marco_Cab_Defensa", rightCol, new Vector3(0, 58, 0.8f), new Vector3(164, 16.5f, 2), matLinea, false);
            MakeBox("Cab_Defensa", rightCol, new Vector3(0, 58, 0), new Vector3(162, 15, 3), matCabDef, false);
            MakeText("Txt_Cab_Defensa", rightCol, font, new Vector2(0, 58), new Vector2(154, 13), 34,
                TextAlignmentOptions.Center, ColVerde, true).text = "CÓMO FRENARLO (TOCAR)";

            marcosDef = new Renderer[3]; acentosDef = new Renderer[3]; fondosDef = new Renderer[3]; textosDef = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                MakeSideCard($"Tarjeta_Def_{i + 1}", rightCol, new Vector3(0, 26f - i * 40f, 0), new Vector3(162, 34, 3),
                    matLinea, matFondo, font, accionesItems[i],
                    out marcosDef[i], out acentosDef[i], out fondosDef[i], out textosDef[i]);
            }

            // 6. Tarjeta Inferior: Resumen + Matriz Interactiva 6x6 (36 órdenes)
            var bottomCard = new GameObject("Tarjeta_Inferior_Simulacion").transform;
            bottomCard.SetParent(mm, false);
            bottomCard.localPosition = new Vector3(0, -96, 0);

            marcoFlujo3D = MakeBox("Marco_Flujo", bottomCard, new Vector3(0, 0, 1.5f), new Vector3(537, 53, 2), matLinea, false).GetComponent<Renderer>();
            var fondoFlujo = MakeBox("Fondo_Flujo", bottomCard, Vector3.zero, new Vector3(534, 50, 3), matFondo, true);
            AttachInteractive(fondoFlujo, Interactive3DCard.CardAction.StepCycle);

            MakeBox("Panel_Info_Flujo", bottomCard, new Vector3(-76, 0, -1.6f), new Vector3(366, 38, 0.8f), matSubpanel, false);
            tituloFlujo = MakeText("Titulo_Flujo", bottomCard, font, new Vector2(-76, 11), new Vector2(354, 15), 32, TextAlignmentOptions.MidlineLeft, Color.white, true);
            explicacionFlujo = MakeText("Explicacion_Flujo", bottomCard, font, new Vector2(-76, -10), new Vector2(354, 17), 27, TextAlignmentOptions.MidlineLeft, gris, false);

            var gridRoot = new GameObject("Matriz_36_Ordenes").transform;
            gridRoot.SetParent(bottomCard, false);
            gridRoot.localPosition = new Vector3(195, -1, -2.0f);

            MakeBox("Fondo_Matriz", gridRoot, new Vector3(0, -1, 0.5f), new Vector3(124, 42, 0.8f), matSubpanel, false);
            MakeText("Lbl_36", gridRoot, font, new Vector2(0, 17.5f), new Vector2(122, 7), 23, TextAlignmentOptions.Center, ColGris, true).text = "36 ÓRDENES (TOCAR)";

            cuadros36 = new Renderer[36];
            int k = 0;
            for (int r = 0; r < 6; r++)
            {
                for (int c = 0; c < 6; c++)
                {
                    float gx = (c - 2.5f) * 17.0f;
                    float gy = (2.5f - r) * 5.2f - 2.2f;
                    var sq = MakeBox($"OrdSq_{k + 1:00}", gridRoot, new Vector3(gx, gy, 0), new Vector3(14.0f, 3.8f, 1.8f), matEstado, true);
                    var hitSq = AttachInteractive(sq, Interactive3DCard.CardAction.SelectMatrixOrder);
                    hitSq.orderIndex = k;
                    cuadros36[k] = sq.GetComponent<Renderer>();
                    k++;
                }
            }
        }

        Transform PlaceNodeModel(GameObject prefab, string nodeName, Transform parent, Vector3 pos, string label)
        {
            Transform nodeT;
            if (prefab != null)
            {
                var go = InstantiateModel(prefab, nodeName, parent, pos, Quaternion.identity);
                nodeT = go.transform;
            }
            else
            {
                var fallback = MakeBox(nodeName, parent, pos + Vector3.up * 0.02f, new Vector3(0.024f, 0.04f, 0.024f), materialBase, false);
                nodeT = fallback.transform;
            }

            var lblGo = new GameObject($"Lbl_{nodeName}", typeof(RectTransform));
            lblGo.transform.SetParent(nodeT, false);
            var tmp = lblGo.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset) tmp.font = TMP_Settings.defaultFontAsset;
            var rt = (RectTransform)lblGo.transform;
            rt.sizeDelta = new Vector2(0.044f, 0.014f);
            rt.localPosition = new Vector3(0f, 0.010f, -0.024f);
            rt.localRotation = Quaternion.Euler(38f, 0f, 0f);
            tmp.fontSize = 0.022f;
            tmp.enableAutoSizing = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = label;
            return nodeT;
        }

        static GameObject InstantiateModel(GameObject asset, string name, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var go = Instantiate(asset, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        static ParticleSystem CreateSparkSystem(string name, Transform parent, Vector3 localPos, Color col, int maxParticles, Material matAsset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 0.055f;
            main.startSize = 0.0045f;
            main.startColor = col;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 14f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.006f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (matAsset != null)
            {
                psr.sharedMaterial = matAsset;
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh != null)
                {
                    var mat = new Material(sh);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
                    psr.sharedMaterial = mat;
                }
            }
            return ps;
        }

        Interactive3DCard AttachInteractive(GameObject target, Interactive3DCard.CardAction action)
        {
            var hit = target.AddComponent<Interactive3DCard>();
            hit.parentStage = this;
            hit.action = action;
            return hit;
        }

        void Make3DTab(string name, Transform parent, Vector3 pos, Vector3 size,
                       Material matMarco, Material matFondo, TMP_FontAsset font, string label,
                       Interactive3DCard.CardAction action, out Renderer marcoOut, out Renderer fondoOut)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = pos;

            marcoOut = MakeBox("Marco", root, new Vector3(0, 0, 1.0f), size + new Vector3(3.5f, 3.5f, 0), matMarco, false).GetComponent<Renderer>();
            var fondo = MakeBox("Fondo", root, Vector3.zero, size, matFondo, true);
            fondoOut = fondo.GetComponent<Renderer>();
            AttachInteractive(fondo, action);

            MakeText("Label", root, font, Vector2.zero, new Vector2(size.x - 10, size.y - 4), 36,
                TextAlignmentOptions.Center, Color.white, true).text = label;
        }

        void MakeMiniButton(string name, Transform parent, Vector3 pos, Vector3 size,
                            Material matMarco, Material matFondo, TMP_FontAsset font, string label,
                            Interactive3DCard.CardAction action, out Renderer marcoOut, out Renderer fondoOut, out TMP_Text textOut)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = pos;

            marcoOut = MakeBox("Marco", root, new Vector3(0, 0, 0.8f), size + new Vector3(2.2f, 2.2f, 0), matMarco, false).GetComponent<Renderer>();
            var fondo = MakeBox("Fondo", root, Vector3.zero, size, matFondo, true);
            fondoOut = fondo.GetComponent<Renderer>();
            AttachInteractive(fondo, action);

            textOut = MakeText("Label", root, font, Vector2.zero, new Vector2(size.x - 4, size.y - 2), 24,
                TextAlignmentOptions.Center, Color.white, true);
            textOut.text = label;
        }

        void MakeSideCard(string name, Transform parent, Vector3 pos, Vector3 size,
                          Material matMarco, Material matFondo, TMP_FontAsset font,
                          Interactive3DCard.CardAction action,
                          out Renderer marcoRenderer, out Renderer acentoRenderer, out Renderer fondoRenderer, out TMP_Text bodyText)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = pos;

            marcoRenderer = MakeBox("Marco", root, new Vector3(0, 0, 1.2f), size + new Vector3(3.5f, 3.5f, 0), matMarco, false).GetComponent<Renderer>();
            var fondo = MakeBox("Fondo", root, Vector3.zero, size, matFondo, true);
            fondoRenderer = fondo.GetComponent<Renderer>();
            AttachInteractive(fondo, action);

            acentoRenderer = MakeBox("Barra_Acento", root, new Vector3(-size.x * 0.5f + 3f, 0, -1.7f), new Vector3(4.5f, size.y - 2f, 1f), matMarco, false).GetComponent<Renderer>();
            bodyText = MakeText("Texto", root, font, new Vector2(3f, 0), new Vector2(size.x - 16, size.y - 5), 30,
                TextAlignmentOptions.MidlineLeft, Color.white, false);
        }

        static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!keepCollider) DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size,
                                 float fontSize, TextAlignmentOptions align, Color color, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            if (font) t.font = font;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localPosition = new Vector3(pos.x, pos.y, -2.2f);
            t.fontSize = fontSize;
            t.enableAutoSizing = true;
            t.fontSizeMin = fontSize * 0.45f;
            t.fontSizeMax = fontSize;
            t.alignment = align;
            t.color = color;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            t.text = name;
            return t;
        }

        static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        public void TriggerTypoInspection()
        {
            if (_data == null) return;
            _typoHighlightActive = true;
            if (_data.tieneTypo)
            {
                GameManager.I?.SolveFandationTypo();
                AudioManager.I?.PlayTypoAlert();
            }
            RefreshVisuals();
        }

        public void AdvanceCycleStep()
        {
            var gm = GameManager.I;
            if (gm == null) return;

            if (gm.phase == SimPhase.Ataque)
            {
                gm.SetPhase(SimPhase.Analisis);
            }
            else if (gm.phase == SimPhase.Analisis)
            {
                if (!gm.IsVulnerabilityAnalyzed(GameManager.VULN_LIMITES)) gm.ToggleVulnerability(GameManager.VULN_LIMITES);
                else if (!gm.IsVulnerabilityAnalyzed(GameManager.VULN_DOBLE_FIRMA)) gm.ToggleVulnerability(GameManager.VULN_DOBLE_FIRMA);
                else if (!gm.IsVulnerabilityAnalyzed(GameManager.VULN_BENEFICIARIO)) gm.ToggleVulnerability(GameManager.VULN_BENEFICIARIO);
                else gm.SetPhase(SimPhase.Defensa);
            }
            else
            {
                if (!gm.IsDefenseActive(GameManager.DEF_LIMITES)) gm.ToggleDefense(GameManager.DEF_LIMITES);
                else if (!gm.IsDefenseActive(GameManager.DEF_DOBLE_FIRMA)) gm.ToggleDefense(GameManager.DEF_DOBLE_FIRMA);
                else if (!gm.IsDefenseActive(GameManager.DEF_LISTA_BLANCA)) gm.ToggleDefense(GameManager.DEF_LISTA_BLANCA);
                else
                {
                    gm.ToggleDefense(GameManager.DEF_LIMITES);
                    gm.ToggleDefense(GameManager.DEF_DOBLE_FIRMA);
                    gm.ToggleDefense(GameManager.DEF_LISTA_BLANCA);
                    gm.SetPhase(SimPhase.Ataque);
                }
            }
        }

        public void RefreshVisuals()
        {
            if (_data == null) return;
            var gm = GameManager.I;
            var phase = gm != null ? gm.phase : SimPhase.Ataque;
            bool defensaActiva = gm != null && gm.mode == SimMode.Defensa && gm.Defensas.Count > 0;

            if (defensaActiva && !_prevDefensaActiva && _visible)
                AudioManager.I?.PlayShieldBlock();
            _prevDefensaActiva = defensaActiva;

            bool v1 = gm != null && gm.IsVulnerabilityAnalyzed(GameManager.VULN_LIMITES);
            bool v2 = gm != null && gm.IsVulnerabilityAnalyzed(GameManager.VULN_DOBLE_FIRMA);
            bool v3 = gm != null && gm.IsVulnerabilityAnalyzed(GameManager.VULN_BENEFICIARIO);

            bool c1 = gm != null && gm.IsDefenseActive(GameManager.DEF_LIMITES);
            bool c2 = gm != null && gm.IsDefenseActive(GameManager.DEF_DOBLE_FIRMA);
            bool c3 = gm != null && gm.IsDefenseActive(GameManager.DEF_LISTA_BLANCA);

            // 1. Pestañas superiores
            SetColor(tab3DAtaque, phase == SimPhase.Ataque ? ColRojo : ColBordeInactivo);
            SetColor(fondoTabAtaque, phase == SimPhase.Ataque ? ColRojoFondoActivo : ColFondoOscuro);
            SetColor(tab3DAnalisis, phase == SimPhase.Analisis ? ColAmbar : ColBordeInactivo);
            SetColor(fondoTabAnalisis, phase == SimPhase.Analisis ? ColAmbarFondoActivo : ColFondoOscuro);
            SetColor(tab3DDefensa, phase == SimPhase.Defensa ? ColVerde : ColBordeInactivo);
            SetColor(fondoTabDefensa, phase == SimPhase.Defensa ? ColVerdeFondoActivo : ColFondoOscuro);

            // 2. Explicación técnica contextual + TypoDetector
            var typoRes = TypoDetector.AnalyzeBeneficiary(_data.beneficiario, _data.beneficiarioRealEsperado);
            if (_typoHighlightActive && (_data.tieneTypo || typoRes.hasAnomaly))
            {
                SetColor(marcoExplicacion3D, ColAmbar);
                SetColor(cabExplicacion3D, ColAmbarFondoActivo);
                if (tituloExplicacion3D)
                    tituloExplicacion3D.text = "<color=#F59E0B>● TYPO DETECTADO EN CAMPO :59:</color>";
                if (cuerpoExplicacion3D)
                    cuerpoExplicacion3D.text = $"{typoRes.explanation}";
            }
            else if (phase == SimPhase.Ataque)
            {
                SetColor(marcoExplicacion3D, ColBordeInactivo);
                SetColor(cabExplicacion3D, ColRojoFondoActivo);
                if (tituloExplicacion3D)
                    tituloExplicacion3D.text = "<color=#EF4444>● QUÉ PASÓ (2016) · 36 ÓRDENES POR US$ 951M</color>";
                if (cuerpoExplicacion3D)
                    cuerpoExplicacion3D.text =
                        "Atacantes apagaron la impresora (<color=#F59E0B>gp.ocx</color>) para ocultar los giros.\n" +
                        "<b>Tu acción:</b> lee la orden abajo y clasifícala (Bloqueada / Pagada / Detenida).";
            }
            else if (phase == SimPhase.Analisis)
            {
                int nV = (v1 ? 1 : 0) + (v2 ? 1 : 0) + (v3 ? 1 : 0);
                SetColor(marcoExplicacion3D, ColAmbar);
                SetColor(cabExplicacion3D, ColAmbarFondoActivo);
                if (tituloExplicacion3D)
                    tituloExplicacion3D.text = $"<color=#F59E0B>● POR QUÉ FALLÓ · AUDITORÍA ({nV}/3 BRECHAS)</color>";
                if (cuerpoExplicacion3D)
                    cuerpoExplicacion3D.text =
                        "Fallaron límites nocturnos, doble firma y filtro ortográfico KYC.\n" +
                        "<b>Tu acción:</b> toca las 3 fallas (izq.) y pulsa <b>TYPO :59:</b> en ORD-05.";
            }
            else
            {
                int nC = (c1 ? 1 : 0) + (c2 ? 1 : 0) + (c3 ? 1 : 0);
                SetColor(marcoExplicacion3D, defensaActiva ? ColVerde : ColBordeInactivo);
                SetColor(cabExplicacion3D, defensaActiva ? ColVerdeFondoActivo : ColAmbarFondoActivo);
                if (tituloExplicacion3D)
                    tituloExplicacion3D.text = $"<color=#10B981>● CÓMO FRENARLO · DEFENSA ({nC}/3 REGLAS)</color>";
                if (cuerpoExplicacion3D)
                    cuerpoExplicacion3D.text =
                        "Reglas automáticas antes de enviar la orden a SWIFT.\n" +
                        "<b>Resultado:</b> activa las 3 tarjetas (der.) y retén el 100% (US$ 0 robados).";
            }

            // 3. Tarjeta Central MT103
            SetColor(franjaSuperiorCentral, ColCabBanco);
            if (titulo)
            {
                string tagFase = phase == SimPhase.Ataque ? "<color=#EF4444>ATAQUE</color>"
                               : phase == SimPhase.Analisis ? "<color=#F59E0B>ANÁLISIS</color>"
                               : "<color=#10B981>DEFENSA</color>";
                titulo.text = $"ORDEN {_data.numero:00}/{_totalOrdenes}  <size=75%>{tagFase}</size>";
            }

            if (referencia) referencia.text = $"MT103 · {_data.referenciaSwift} · {_data.fechaHora}";

            if (monto)
            {
                if (phase == SimPhase.Analisis && v1)
                    monto.text = $"<color=#EF4444>{_data.MontoFormateado} (!SIN TOPE)</color>";
                else if (defensaActiva && c1)
                    monto.text = $"<color=#10B981>{_data.MontoFormateado} (RETENIDA)</color>";
                else
                    monto.text = _data.MontoFormateado;
            }

            if (beneficiario)
            {
                string benTxt = (_typoHighlightActive || (phase == SimPhase.Analisis && v3))
                    ? typoRes.highlightedDiff
                    : _data.beneficiario;
                beneficiario.text = $"{benTxt}\n<size=70%><color=#94A3B8>Cta. {_data.cuentaBeneficiario}</color></size>";
            }

            if (destino)
            {
                string firmaTag = (phase == SimPhase.Analisis && v2) ? " <color=#EF4444>[1 FIRMA]</color>" : "";
                destino.text = $"{_data.destino}{firmaTag}\n<size=70%><color=#94A3B8>{_data.pais}</color></size>";
            }

            string motivo = _data.notaEstado;
            OrderStatus st = _data.estadoReal;
            if (gm != null)
                st = gm.EvaluateOrderStatus(_data, out motivo);
            var playerGuess = gm != null ? gm.GetPlayerClassification(_data.id) : PlayerClassification.SinClasificar;
            bool yaClasificada = playerGuess != PlayerClassification.SinClasificar;

            if (phase == SimPhase.Analisis)
            {
                int nVuln = gm != null ? gm.VulnerabilidadesAnalizadas.Count : 0;
                if (estado) estado.text = $"AUDITORÍA {nVuln}/3";
                if (nota) nota.text = _data.tieneTypo ? "Revisa :59: tocando [TYPO :59:]" : "Toca las 3 fallas a la izquierda.";
                _colorEstado = ColAmbar;
            }
            else if (phase == SimPhase.Ataque && !yaClasificada)
            {
                // En Ataque, sin spoiler (RF-02)
                if (estado) estado.text = "CLASIFICAR";
                if (nota) nota.text = "Lee monto y destino y elige abajo:\nBLOQUEADA, PAGADA o DETENIDA.";
                _colorEstado = ColCian;
            }
            else
            {
                if (estado) estado.text = OrderData.EstadoTexto(st);
                if (nota) nota.text = motivo;
                _colorEstado = OrderData.EstadoColor(st);
            }

            SetColor(marco, _colorEstado);
            SetColor(insigniaEstado, _colorEstado);

            // Actualizar botones de clasificación (RF-02) y Typo (RF-03)
            PlayerClassification[] expectedMap = { PlayerClassification.Bloqueada, PlayerClassification.Pagada, PlayerClassification.RetenidaODetenida };
            string[] baseLbls = { "BLOQUEADA", "PAGADA", "DETENIDA" };
            for (int c = 0; c < 3; c++)
            {
                bool isChosen = playerGuess == expectedMap[c];
                bool isCorrectChoice = isChosen && (playerGuess == _data.ClasificacionEsperada());
                Color btnBorder = !isChosen ? ColBordeInactivo : (isCorrectChoice ? ColVerde : ColRojo);
                Color btnBg = !isChosen ? ColFondoSubpanel : (isCorrectChoice ? ColVerdeFondoActivo : ColRojoFondoActivo);

                if (c < marcosClasificar.Length) SetColor(marcosClasificar[c], btnBorder);
                if (c < fondosClasificar.Length) SetColor(fondosClasificar[c], btnBg);
                if (c < textosClasificar.Length && textosClasificar[c] != null)
                    textosClasificar[c].text = isChosen ? (isCorrectChoice ? $"{baseLbls[c]} [OK]" : $"{baseLbls[c]} [X]") : baseLbls[c];
            }

            if (marcoBtnTypo != null) SetColor(marcoBtnTypo, _data.tieneTypo ? ColAmbar : ColBordeInactivo);
            if (fondoBtnTypo != null) SetColor(fondoBtnTypo, _typoHighlightActive ? ColAmbarFondoActivo : ColFondoSubpanel);
            if (textoBtnTypo != null) textoBtnTypo.text = (_typoHighlightActive && _data.tieneTypo) ? "TYPO OK" : "TYPO :59:";

            if (lupaForense3D != null)
                lupaForense3D.gameObject.SetActive(_visible && (_typoHighlightActive || (_data.tieneTypo && phase == SimPhase.Analisis)));

            // 4. Tarjetas laterales concisas de Análisis y Defensa
            UpdateSideCard(0, marcosVuln, acentosVuln, fondosVuln, textosVuln, v1, phase == SimPhase.Analisis,
                ColAmbar, new Color(0.55f, 0.38f, 0.10f), ColAmbarFondoActivo, "[AUDITADA]",
                "1. Sin tope ni horario", "Acepta > US$ 5M de noche.");
            UpdateSideCard(1, marcosVuln, acentosVuln, fondosVuln, textosVuln, v2, phase == SimPhase.Analisis,
                ColAmbar, new Color(0.55f, 0.38f, 0.10f), ColAmbarFondoActivo, "[AUDITADA]",
                "2. Una sola firma", "Sin validación doble (4 ojos).");
            UpdateSideCard(2, marcosVuln, acentosVuln, fondosVuln, textosVuln, v3, phase == SimPhase.Analisis,
                ColAmbar, new Color(0.55f, 0.38f, 0.10f), ColAmbarFondoActivo, "[AUDITADA]",
                "3. Campo :59: sin KYC", "Permite typos («FANDATION»).");

            UpdateSideCard(0, marcosDef, acentosDef, fondosDef, textosDef, c1, phase == SimPhase.Defensa,
                ColVerde, new Color(0.10f, 0.48f, 0.36f), ColVerdeFondoActivo, "[ACTIVA]",
                "1. Límite $5M · 08–18h", "Frena giros nocturnos/altos.");
            UpdateSideCard(1, marcosDef, acentosDef, fondosDef, textosDef, c2, phase == SimPhase.Defensa,
                ColVerde, new Color(0.10f, 0.48f, 0.36f), ColVerdeFondoActivo, "[ACTIVA]",
                "2. Doble firma + MFA", "Exige Operador + Autorizador.");
            UpdateSideCard(2, marcosDef, acentosDef, fondosDef, textosDef, c3, phase == SimPhase.Defensa,
                ColVerde, new Color(0.10f, 0.48f, 0.36f), ColVerdeFondoActivo, "[ACTIVA]",
                "3. Lista blanca + Léxico", "Bloquea typos automáticamente.");

            // 5. Diorama físico + Matriz 6x6 interactiva
            if (escudoBarrera != null) escudoBarrera.gameObject.SetActive(defensaActiva);
            if (escudoRenderer != null) SetColor(escudoRenderer, ColVerde);
            if (arcoSwift != null) SetColor(arcoSwift, defensaActiva ? ColVerde : _colorEstado);
            if (marcoFlujo3D != null) SetColor(marcoFlujo3D, defensaActiva ? ColVerde : ColBordeInactivo);

            if (fxImpresoraChispas != null)
            {
                if (!defensaActiva && _visible) { if (!fxImpresoraChispas.isPlaying) fxImpresoraChispas.Play(); }
                else if (fxImpresoraChispas.isPlaying) fxImpresoraChispas.Stop();
            }

            if (gm != null && gm.data != null)
            {
                var summary = gm.GetBatchSummary();
                if (tituloFlujo != null)
                {
                    tituloFlujo.text = defensaActiva
                        ? $"<color=#10B981>● ESCUDO ACTIVO:</color> {summary.retenidas}/36 retenidas · <b>US$ 0 ROBADOS</b>"
                        : $"<color=#EF4444>● LOTE 2016:</color> <color=#38BDF8>{summary.bloqueadas} bloq.</color> · <color=#EF4444>{summary.pagadas} pagadas ($81M)</color> · <color=#F59E0B>{summary.detenidas} typo ($20M)</color> · {summary.noReenviadas} s/reenv.";
                }

                if (explicacionFlujo != null)
                {
                    explicacionFlujo.text = defensaActiva
                        ? "El filtro detiene el mensaje MT103 antes de salir de BANCO ANDINO."
                        : "Toca un cuadro 6×6 para cambiar de orden · Impresora gp.ocx apagada.";
                }

                for (int i = 0; i < cuadros36.Length; i++)
                {
                    if (!cuadros36[i]) continue;
                    Color cellCol = ColGris;
                    if (i < gm.data.ordenes.Count)
                    {
                        var oItem = gm.data.ordenes[i];
                        var evalSt = gm.EvaluateOrderStatus(oItem, out _);
                        cellCol = OrderData.EstadoColor(evalSt);
                        if (_data != null && oItem.id == _data.id)
                            cellCol = Color.Lerp(cellCol, Color.white, 0.45f);
                    }
                    SetColor(cuadros36[i], cellCol);
                }
            }
        }

        void UpdateSideCard(
            int idx, Renderer[] marcos, Renderer[] acentos, Renderer[] fondos, TMP_Text[] textos,
            bool active, bool highlightedPhase, Color colAccent, Color colAccentDim, Color colBgActive,
            string doneBadge, string title, string subtitle)
        {
            if (idx < marcos.Length && marcos[idx])
                SetColor(marcos[idx], active ? colAccent : ColBordeInactivo);
            if (idx < acentos.Length && acentos[idx])
                SetColor(acentos[idx], active ? colAccent : (highlightedPhase ? colAccentDim : ColBordeInactivo));
            if (idx < fondos.Length && fondos[idx])
                SetColor(fondos[idx], active ? colBgActive : ColFondoTarjeta);
            if (idx < textos.Length && textos[idx])
            {
                string tag = active ? $"<color=#{ColorUtility.ToHtmlStringRGB(colAccent)}>{doneBadge}</color>" : "<color=#94A3B8>[TOCAR]</color>";
                textos[idx].text = $"<color=#F8FAFC><b>{title}</b></color> {tag}\n<color=#CBD5E1>{subtitle}</color>";
            }
        }

        void SetColor(Renderer r, Color c)
        {
            if (!r) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_Color", c);
            r.SetPropertyBlock(_mpb);
        }

        public void Show(bool playLaserScan = false)
        {
            bool wasHidden = !_visible;
            _visible = true;
            RefreshVisuals();
            if (wasHidden)
            {
                Play(AnimarEscala(transform.localScale, _escalaBase, duracionAparicion, true));
                if (playLaserScan && laserScan != null)
                    laserScan.PlaySweep();
                if (GameManager.I != null && GameManager.I.mode == SimMode.Ataque && AudioManager.I != null)
                {
                    if (Time.unscaledTime - _lastBreachSfxTime > 3.0f)
                    {
                        _lastBreachSfxTime = Time.unscaledTime;
                        AudioManager.I.PlayPrinterJam();
                    }
                }
            }
        }

        public void Hide()
        {
            _visible = false;
            if (fxImpresoraChispas != null && fxImpresoraChispas.isPlaying)
                fxImpresoraChispas.Stop();
            Play(AnimarEscala(transform.localScale, Vector3.zero, duracionDesaparicion, false));
        }

        void Play(IEnumerator rutina)
        {
            if (!isActiveAndEnabled) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(rutina);
        }

        IEnumerator AnimarEscala(Vector3 desde, Vector3 hasta, float duracion, bool rebote)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duracion);
                float k = rebote ? EaseOutBack(Mathf.Clamp01(t)) : Mathf.Clamp01(t) * Mathf.Clamp01(t);
                transform.localScale = Vector3.LerpUnclamped(desde, hasta, k);
                yield return null;
            }
            transform.localScale = hasta;
            _anim = null;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        static Vector3 SampleSwiftArc(float u)
        {
            // Curva parabólica desde Banco Andino (-0.048) -> NY (0) -> Pacífico (+0.048)
            float x = Mathf.Lerp(-0.048f, 0.048f, u);
            float y = 0.056f + Mathf.Sin(u * Mathf.PI) * 0.042f;
            float z = 0.073f;
            return new Vector3(x, y, z);
        }

        void LateUpdate()
        {
            if (!_visible) return;

            // 1. La base/diorama queda anclado al papel; la consola solo gira suavemente en Y hacia la cámara
            if (tableroConsola != null)
            {
                float s = Mathf.Sin(Time.time * velocidadFlotado);
                tableroConsola.localPosition = _posConsolaBase + Vector3.up * (s * amplitudFlotado);

                if (seguimientoSuaveEnY && Camera.main != null)
                {
                    Vector3 toCam = Camera.main.transform.position - tableroConsola.position;
                    Vector3 flatDir = Vector3.ProjectOnPlane(-toCam, transform.up);
                    if (flatDir.sqrMagnitude > 0.001f)
                    {
                        Quaternion yawWorld = Quaternion.LookRotation(flatDir.normalized, transform.up);
                        Quaternion localYaw = Quaternion.Inverse(transform.rotation) * yawWorld;
                        float yawY = localYaw.eulerAngles.y;
                        Quaternion targetRot = Quaternion.Euler(inclinacionConsolaDeg, yawY, 0f);
                        tableroConsola.localRotation = Quaternion.Slerp(tableroConsola.localRotation, targetRot, Time.deltaTime * 6f);
                    }
                }
            }

            // 2. Giro suave del anillo radar «JUPITER»
            if (radarJupiter != null)
                radarJupiter.Rotate(0f, 0f, 55f * Time.deltaTime, Space.Self);

            // 3. Flotado de la Lupa Forense sobre ORD-05
            if (lupaForense3D != null && lupaForense3D.gameObject.activeSelf)
                lupaForense3D.localPosition = new Vector3(0.068f, 0.172f + Mathf.Sin(Time.time * 3f) * 0.004f, 0.018f);

            // 4. Pulso de insignia de estado
            if (insigniaEstado != null)
            {
                float p = 0.80f + 0.20f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
                SetColor(insigniaEstado, _colorEstado * p + new Color(0, 0, 0, 1));
            }

            // 5. Viaje 3D del paquete MT103 por el arco SWIFT + impacto en Escudo Defensa
            var gm = GameManager.I;
            bool defensaActiva = gm != null && gm.mode == SimMode.Defensa && gm.Defensas.Count > 0;
            float prevT = _recorridoT;
            _recorridoT = (_recorridoT + Time.deltaTime * 0.45f) % 1f;

            if (paqueteViajero != null)
            {
                float u;
                Color pktColor;
                if (defensaActiva)
                {
                    // Rebota en u = 0.24 contra Escudo_SWIFT (-0.026 m)
                    float ping = Mathf.PingPong(_recorridoT * 2f, 1f);
                    u = Mathf.Lerp(0.02f, 0.24f, ping);
                    pktColor = ColVerde;

                    if (ping > 0.94f && Time.unscaledTime - _lastDeflectSfxTime > 1.8f)
                    {
                        _lastDeflectSfxTime = Time.unscaledTime;
                        if (fxEscudoBloqueo != null) fxEscudoBloqueo.Emit(12);
                        AudioManager.I?.PlayShieldBlock();
                    }
                }
                else
                {
                    // En Ataque: si es bloqueada/detenida se detiene en Corresponsal (u = 0.50); si es pagada llega hasta u = 1.0
                    var st = gm != null ? gm.EvaluateOrderStatus(_data, out _) : _data.estadoReal;
                    float maxU = st == OrderStatus.Pagada ? 1.0f : (st == OrderStatus.NoReenviada ? 0.10f : 0.50f);
                    u = _recorridoT * maxU;
                    pktColor = OrderData.EstadoColor(st);

                    if (_recorridoT < prevT)
                    {
                        if (st == OrderStatus.Pagada && Time.unscaledTime - _lastBreachSfxTime > 3.5f)
                        {
                            _lastBreachSfxTime = Time.unscaledTime;
                            AudioManager.I?.PlayBreachAlarm();
                        }
                        else if (paqueteTrail != null)
                        {
                            paqueteTrail.Clear();
                        }
                    }
                }

                Vector3 pos = SampleSwiftArc(u);
                Vector3 nextPos = SampleSwiftArc(Mathf.Min(1f, u + 0.02f));
                paqueteViajero.localPosition = pos;
                Vector3 tangent = (nextPos - pos);
                if (tangent.sqrMagnitude > 1e-6f)
                    paqueteViajero.localRotation = Quaternion.LookRotation(tangent.normalized) * Quaternion.Euler(0f, -90f, 0f);

                if (paqueteRenderer != null) SetColor(paqueteRenderer, pktColor);
            }
        }
    }
}
