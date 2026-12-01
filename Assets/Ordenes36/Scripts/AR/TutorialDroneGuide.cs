using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Asistente Robot 3D Volador («ANDES-BOT») con voz tutorial en español para ANDES-SIM Escenario 4:
    /// - Flota en 3D frente a la cámara AR / Simulador con visor LED, ojos que parpadean, barra vocal animada por audio,
    ///   anillo giroscópico y flecha direccional indicando qué tarjetas/botones presionar.
    /// - Explica qué ocurrió en el Banco Andino (feb. 2016), recorre las 7 fases de la Cyber Kill Chain
    ///   (Lockheed Martin) aplicadas al caso y guía paso a paso cómo resolverlo (Ataque -> Análisis/Typo -> Defensa).
    /// </summary>
    public class TutorialDroneGuide : MonoBehaviour
    {
        public static TutorialDroneGuide I;

        [Serializable]
        public struct TutorialStep
        {
            public string badge;
            public string subtitle;
            public string actionHint;
            public AudioClip voiceClip;
            public Color accentColor;
            public Vector3 screenOffset; // Posición relativa frente a la cámara (x, y, z)
            public Vector3 pointerLocalEuler; // Dirección a donde apunta la flecha del robot
        }

        [Header("Clips de Voz Tutorial (generados en Audio/Tutorial)")]
        public AudioClip clip01IntroBanco;
        public AudioClip clip02KillChain1a4;
        public AudioClip clip03KillChain5a7;
        public AudioClip clip04AtaqueClasificar;
        public AudioClip clip05AnalisisTypo;
        public AudioClip clip06DefensaSolucion;
        public AudioClip clip07VictoriaCierre;

        [Header("Material Base URP (asignado por Ordenes36Setup)")]
        public Material materialBase;

        [Header("UI Subtítulos y Controles del Bot")]
        public GameObject panelBotCard;
        public GameObject panelKillChain;
        public TMP_Text txtStepBadge;
        public TMP_Text txtSubtitle;
        public TMP_Text txtActionHint;
        public Image imgAccentBar;
        public Button btnPrev;
        public Button btnRepeat;
        public Button btnNext;
        public Button btnKillChain;
        public Button btnToggleCollapse;
        public TMP_Text txtToggleCollapse;
        public Button btnCloseKillChain;

        // Referencias del Robot 3D
        Transform _droneRoot;
        Transform _droneVisual;
        Transform _haloRing;
        Transform _wingL;
        Transform _wingR;
        Transform _eyeL;
        Transform _eyeR;
        Transform _voiceBar;
        Transform _pointerArrow;
        Renderer _bandRenderer;
        Renderer _beaconRenderer;
        Renderer _eyeLRenderer;
        Renderer _eyeRRenderer;
        Renderer _voiceBarRenderer;
        Renderer _haloRenderer;
        Renderer _pointerRenderer;

        AudioSource _voiceSource;
        MaterialPropertyBlock _mpb;
        TutorialStep[] _steps;
        int _currentStep = 0;
        bool _collapsed = false;
        bool _autoAdvancedToAttack = false;
        bool _autoAdvancedToAnalysis = false;
        bool _autoAdvancedToDefense = false;
        bool _autoAdvancedToVictory = false;
        float _blinkTimer = 2.5f;
        float _celebrateSpin = 0f;
        Vector3 _currentOffset;
        readonly float[] _audioSamples = new float[64];

        static readonly Color ColCyan    = new Color(0.220f, 0.741f, 0.973f);
        static readonly Color ColRed     = new Color(1.000f, 0.294f, 0.259f);
        static readonly Color ColAmber   = new Color(1.000f, 0.761f, 0.290f);
        static readonly Color ColEmerald = new Color(0.220f, 0.949f, 0.541f);
        static readonly Color ColObsidian = new Color(0.055f, 0.086f, 0.141f);
        static readonly Color ColSteel   = new Color(0.140f, 0.200f, 0.290f);

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;

            _mpb = new MaterialPropertyBlock();
            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.volume = 0.95f;

            BuildSteps();
            BuildDrone3D();
            _currentOffset = _steps[0].screenOffset;
        }

        void OnEnable()
        {
            SubscribeEvents();
        }

        void OnDisable()
        {
            UnsubscribeEvents();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Start()
        {
            WireUiButtons();
            SubscribeEvents();
            if (panelKillChain != null) panelKillChain.SetActive(false);
            GoToStep(0, playAudio: true);
        }

        void SubscribeEvents()
        {
            UnsubscribeEvents();
            OrderTarget.OnOrderFound += HandleOrderFound;
            if (GameManager.I != null)
            {
                GameManager.I.OnPhaseChanged += HandlePhaseChanged;
                GameManager.I.OnOrderClassified += HandleOrderClassified;
                GameManager.I.OnDefenseApplied += HandleDefenseApplied;
                GameManager.I.OnStateChanged += HandleStateChanged;
            }
        }

        void UnsubscribeEvents()
        {
            OrderTarget.OnOrderFound -= HandleOrderFound;
            if (GameManager.I != null)
            {
                GameManager.I.OnPhaseChanged -= HandlePhaseChanged;
                GameManager.I.OnOrderClassified -= HandleOrderClassified;
                GameManager.I.OnDefenseApplied -= HandleDefenseApplied;
                GameManager.I.OnStateChanged -= HandleStateChanged;
            }
        }

        void WireUiButtons()
        {
            if (btnPrev) btnPrev.onClick.AddListener(PrevStep);
            if (btnRepeat) btnRepeat.onClick.AddListener(RepeatCurrentStep);
            if (btnNext) btnNext.onClick.AddListener(NextStep);
            if (btnKillChain) btnKillChain.onClick.AddListener(ToggleKillChainPanel);
            if (btnToggleCollapse) btnToggleCollapse.onClick.AddListener(ToggleCollapse);
            if (btnCloseKillChain) btnCloseKillChain.onClick.AddListener(() => { AudioManager.I?.PlayClick(); if (panelKillChain) panelKillChain.SetActive(false); });
        }

        void BuildSteps()
        {
            _steps = new[]
            {
                new TutorialStep
                {
                    badge = "PASO 1/7 · HISTORIA DEL BANCO ANDINO (FEB. 2016)",
                    subtitle = "Hola, soy ANDES-BOT. En feb. 2016 atacantes infiltraron la mesa SWIFT del Banco Andino e intentaron robar US$ 951M con 36 órdenes falsas (US$ 81M robados y US$ 20M frenados por un error ortográfico).",
                    actionHint = "QUÉ PRESIONAR: Pulsa «Iniciar AR» (enfoca ORD-01..08) o «Simulador 3D», o toca «Sig ▶» para ver las 7 Fases.",
                    voiceClip = clip01IntroBanco,
                    accentColor = ColCyan,
                    screenOffset = new Vector3(0.24f, 0.13f, 0.62f),
                    pointerLocalEuler = new Vector3(0f, 0f, -135f)
                },
                new TutorialStep
                {
                    badge = "PASO 2/7 · CYBER KILL CHAIN (FASES 1 A 4)",
                    subtitle = "1. Reconocimiento (correos del personal) · 2. Armamento (falso CV con malware) · 3. Entrega (ene. 2015: correos a 16 empleados) · 4. Explotación (3 PCs descargan el archivo).",
                    actionHint = "TIP: Pulsa «7 Fases» para ver el mapa completo de la Cyber Kill Chain o «Sig ▶» para las fases 5 a 7.",
                    voiceClip = clip02KillChain1a4,
                    accentColor = ColCyan,
                    screenOffset = new Vector3(0.24f, 0.13f, 0.62f),
                    pointerLocalEuler = new Vector3(0f, 0f, -90f)
                },
                new TutorialStep
                {
                    badge = "PASO 3/7 · CYBER KILL CHAIN (FASES 5 A 7)",
                    subtitle = "5. Instalación (puerta trasera oculta 1 año) · 6. Comando y Control (llegada a SWIFT y parcheo de 2 bytes en impresora gp.ocx) · 7. Acciones (36 órdenes por US$ 951M). ¡Basta romper 1 fase para frenar el robo!",
                    actionHint = "QUÉ PRESIONAR: Entra a la escena (AR o Simulador 3D) o toca «Sig ▶» para empezar la misión.",
                    voiceClip = clip03KillChain5a7,
                    accentColor = ColRed,
                    screenOffset = new Vector3(0.24f, 0.13f, 0.62f),
                    pointerLocalEuler = new Vector3(0f, 0f, -135f)
                },
                new TutorialStep
                {
                    badge = "PASO 4/7 · FASE 1: ATAQUE Y CLASIFICACIÓN",
                    subtitle = "Mira el paquete MT103 viajando por el arco SWIFT y la impresora gp.ocx echando chispas. Ahora clasifica la orden actual según su monto y destino.",
                    actionHint = "QUÉ PRESIONAR: Toca [BLOQUEADA], [PAGADA] o [DETENIDA] debajo de la tarjeta 3D central.",
                    voiceClip = clip04AtaqueClasificar,
                    accentColor = ColRed,
                    screenOffset = new Vector3(0.26f, 0.14f, 0.64f),
                    pointerLocalEuler = new Vector3(0f, 0f, 145f)
                },
                new TutorialStep
                {
                    badge = "PASO 5/7 · FASE 2: ANÁLISIS TÉCNICO Y TYPO :59:",
                    subtitle = "Audita las 3 vulnerabilidades que permitieron el fraude y revisa el error ortográfico «SHALIKA FANDATION» en la Orden 05 (distancia Levenshtein = 2).",
                    actionHint = "QUÉ PRESIONAR: Toca [2 · ANÁLISIS], las 3 tarjetas ÁMBAR izquierdas, y en Órdenes (36) -> ORD-05 -> [TYPO :59:].",
                    voiceClip = clip05AnalisisTypo,
                    accentColor = ColAmber,
                    screenOffset = new Vector3(-0.26f, 0.14f, 0.64f),
                    pointerLocalEuler = new Vector3(0f, 0f, -110f)
                },
                new TutorialStep
                {
                    badge = "PASO 6/7 · FASE 3: DEFENSA Y SOLUCIÓN",
                    subtitle = "¡Hora de romper la cadena de ataque! Activa los 3 controles pre-transmisión del motor de reglas SWIFT para levantar el escudo láser verde.",
                    actionHint = "QUÉ PRESIONAR: Toca [3 · DEFENSA] y presiona las 3 tarjetas VERDES derechas (Límites, Doble Firma MFA y Lista Blanca).",
                    voiceClip = clip06DefensaSolucion,
                    accentColor = ColEmerald,
                    screenOffset = new Vector3(0.26f, 0.14f, 0.64f),
                    pointerLocalEuler = new Vector3(0f, 0f, -70f)
                },
                new TutorialStep
                {
                    badge = "PASO 7/7 · ¡MISIÓN CUMPLIDA! 36 ÓRDENES RETENIDAS",
                    subtitle = "¡Rompiste la Kill Chain! El escudo láser rebota el paquete MT103 dentro del Banco Andino: 36 de 36 órdenes retenidas y US$ 0 robados.",
                    actionHint = "QUÉ PRESIONAR: Toca «Reporte Final» en la barra superior para ver tu puntaje y la pista del cómplice interno.",
                    voiceClip = clip07VictoriaCierre,
                    accentColor = ColEmerald,
                    screenOffset = new Vector3(0.24f, 0.14f, 0.62f),
                    pointerLocalEuler = new Vector3(0f, 0f, 90f)
                }
            };
        }

        // ------------------------------------------------------------------ Robot 3D Volador Procedural
        void BuildDrone3D()
        {
            if (materialBase == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit")
                      ?? Shader.Find("Unlit/Color")
                      ?? Shader.Find("Sprites/Default");
                materialBase = new Material(sh);
            }

            _droneRoot = new GameObject("ANDES_BOT_Drone3D").transform;
            _droneRoot.SetParent(transform, false);

            _droneVisual = new GameObject("Visual").transform;
            _droneVisual.SetParent(_droneRoot, false);
            _droneVisual.localScale = Vector3.one * 0.042f; // Tamaño ergonómico flotando a 62cm de la cámara

            // Chasis principal (esfera estilizada)
            var body = MakePart(PrimitiveType.Sphere, "Chassis", _droneVisual, Vector3.zero, new Vector3(1.15f, 0.96f, 1.05f));
            SetColor(body, ColObsidian);

            // Banda ecuatorial brillante
            var band = MakePart(PrimitiveType.Cylinder, "NeonBand", _droneVisual, Vector3.zero, new Vector3(1.19f, 0.07f, 1.12f));
            _bandRenderer = band;

            // Visor oscuro frontal
            var visor = MakePart(PrimitiveType.Cube, "Visor", _droneVisual, new Vector3(0f, 0.06f, 0.44f), new Vector3(0.76f, 0.42f, 0.20f));
            SetColor(visor, new Color(0.015f, 0.030f, 0.055f));

            // Ojos LED expresivos
            _eyeLRenderer = MakePart(PrimitiveType.Cube, "Eye_L", _droneVisual, new Vector3(-0.18f, 0.12f, 0.56f), new Vector3(0.16f, 0.14f, 0.04f));
            _eyeL = _eyeLRenderer.transform;

            _eyeRRenderer = MakePart(PrimitiveType.Cube, "Eye_R", _droneVisual, new Vector3(0.18f, 0.12f, 0.56f), new Vector3(0.16f, 0.14f, 0.04f));
            _eyeR = _eyeRRenderer.transform;

            // Barra de onda vocal (pulsa al ritmo de la voz)
            _voiceBarRenderer = MakePart(PrimitiveType.Cube, "Voice_Bar", _droneVisual, new Vector3(0f, -0.05f, 0.56f), new Vector3(0.36f, 0.05f, 0.04f));
            _voiceBar = _voiceBarRenderer.transform;

            // Antena superior + baliza neón
            var mast = MakePart(PrimitiveType.Cylinder, "Antenna_Mast", _droneVisual, new Vector3(0f, 0.62f, 0f), new Vector3(0.06f, 0.22f, 0.06f));
            SetColor(mast, ColSteel);
            _beaconRenderer = MakePart(PrimitiveType.Sphere, "Antenna_Beacon", _droneVisual, new Vector3(0f, 0.86f, 0f), new Vector3(0.18f, 0.18f, 0.18f));

            // Alas / Propulsores laterales
            _wingL = new GameObject("Wing_L").transform;
            _wingL.SetParent(_droneVisual, false);
            _wingL.localPosition = new Vector3(-0.78f, -0.04f, 0f);
            SetColor(MakePart(PrimitiveType.Cube, "PodL", _wingL, Vector3.zero, new Vector3(0.30f, 0.14f, 0.48f)), ColSteel);
            SetColor(MakePart(PrimitiveType.Cylinder, "JetL", _wingL, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.08f, 0.18f)), ColCyan);

            _wingR = new GameObject("Wing_R").transform;
            _wingR.SetParent(_droneVisual, false);
            _wingR.localPosition = new Vector3(0.78f, -0.04f, 0f);
            SetColor(MakePart(PrimitiveType.Cube, "PodR", _wingR, Vector3.zero, new Vector3(0.30f, 0.14f, 0.48f)), ColSteel);
            SetColor(MakePart(PrimitiveType.Cylinder, "JetR", _wingR, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.08f, 0.18f)), ColCyan);

            // Anillo giroscópico holográfico alrededor del dron
            _haloRing = new GameObject("Halo_Ring").transform;
            _haloRing.SetParent(_droneVisual, false);
            _haloRing.localRotation = Quaternion.Euler(22f, 0f, 12f);
            _haloRenderer = MakePart(PrimitiveType.Cylinder, "RingMesh", _haloRing, Vector3.zero, new Vector3(1.68f, 0.025f, 1.68f));

            // Flecha 3D indicadora (señala qué presionar)
            _pointerArrow = new GameObject("Pointer_Arrow").transform;
            _pointerArrow.SetParent(_droneVisual, false);
            _pointerArrow.localPosition = new Vector3(0f, -0.95f, 0.1f);
            _pointerRenderer = MakePart(PrimitiveType.Cube, "ArrowShaft", _pointerArrow, Vector3.zero, new Vector3(0.12f, 0.42f, 0.12f));
            var tip = MakePart(PrimitiveType.Cube, "ArrowTip", _pointerArrow, new Vector3(0f, 0.24f, 0f), new Vector3(0.26f, 0.26f, 0.12f));
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            SetColor(tip, ColAmber);
        }

        Renderer MakePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = materialBase;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        // ------------------------------------------------------------------ Control del Tutorial
        public void GoToStep(int index, bool playAudio = true)
        {
            if (_steps == null || _steps.Length == 0) return;
            _currentStep = Mathf.Clamp(index, 0, _steps.Length - 1);
            var st = _steps[_currentStep];

            if (txtStepBadge) txtStepBadge.text = $"● ANDES-BOT · {st.badge}";
            if (txtSubtitle) txtSubtitle.text = st.subtitle;
            if (txtActionHint) txtActionHint.text = st.actionHint;
            if (imgAccentBar) imgAccentBar.color = st.accentColor;

            ApplyDroneColor(st.accentColor);

            if (playAudio && st.voiceClip != null && _voiceSource != null)
            {
                _voiceSource.Stop();
                _voiceSource.clip = st.voiceClip;
                bool muted = AudioManager.I != null && AudioManager.I.IsMuted;
                _voiceSource.mute = muted;
                _voiceSource.Play();
            }
        }

        public void NextStep()
        {
            AudioManager.I?.PlayClick();
            GoToStep((_currentStep + 1) % _steps.Length, playAudio: true);
        }

        public void PrevStep()
        {
            AudioManager.I?.PlayClick();
            int prev = _currentStep - 1;
            if (prev < 0) prev = _steps.Length - 1;
            GoToStep(prev, playAudio: true);
        }

        public void RepeatCurrentStep()
        {
            AudioManager.I?.PlayClick();
            GoToStep(_currentStep, playAudio: true);
        }

        public void ToggleKillChainPanel()
        {
            AudioManager.I?.PlayClick();
            if (panelKillChain == null) return;
            bool next = !panelKillChain.activeSelf;
            panelKillChain.SetActive(next);
            if (next && _currentStep != 1 && _currentStep != 2)
                GoToStep(1, playAudio: true);
        }

        public void ToggleCollapse()
        {
            AudioManager.I?.PlayClick();
            _collapsed = !_collapsed;
            if (panelBotCard) panelBotCard.SetActive(!_collapsed);
            if (_droneRoot) _droneRoot.gameObject.SetActive(!_collapsed);
            if (txtToggleCollapse) txtToggleCollapse.text = _collapsed ? "🤖 Mostrar Guía Bot" : "Ocultar Bot";
            if (_collapsed && _voiceSource != null) _voiceSource.Stop();
        }

        // ------------------------------------------------------------------ Reacción Automática a Eventos AR
        void HandleOrderFound(OrderTarget target, OrderData data)
        {
            if (!_autoAdvancedToAttack && _currentStep < 3)
            {
                _autoAdvancedToAttack = true;
                GoToStep(3, playAudio: true);
            }
        }

        void HandleOrderClassified(string orderId, PlayerClassification guess, bool correct)
        {
            if (correct && !_autoAdvancedToAnalysis && _currentStep == 3)
            {
                _autoAdvancedToAnalysis = true;
                GoToStep(4, playAudio: true);
            }
        }

        void HandlePhaseChanged(SimPhase phase)
        {
            if (phase == SimPhase.Analisis && !_autoAdvancedToAnalysis)
            {
                _autoAdvancedToAnalysis = true;
                GoToStep(4, playAudio: true);
            }
            else if (phase == SimPhase.Defensa && !_autoAdvancedToDefense)
            {
                _autoAdvancedToDefense = true;
                GoToStep(5, playAudio: true);
            }
        }

        void HandleDefenseApplied(string defenseId)
        {
            var gm = GameManager.I;
            if (gm != null && gm.Defensas.Count >= 3 && !_autoAdvancedToVictory)
            {
                _autoAdvancedToVictory = true;
                _celebrateSpin = 360f;
                GoToStep(6, playAudio: true);
            }
        }

        void HandleStateChanged()
        {
            var gm = GameManager.I;
            if (gm != null && gm.IsSimulatorWithoutCamera && !_autoAdvancedToAttack && _currentStep == 0)
            {
                _autoAdvancedToAttack = true;
                GoToStep(3, playAudio: true);
            }
        }

        // ------------------------------------------------------------------ Animación 3D en Vivo
        void Update()
        {
            if (_voiceSource != null && AudioManager.I != null)
                _voiceSource.mute = AudioManager.I.IsMuted;

            if (_droneRoot == null || !_droneRoot.gameObject.activeSelf) return;

            var cam = Camera.main;
            if (cam == null) return;

            var st = _steps[_currentStep];
            _currentOffset = Vector3.Lerp(_currentOffset, st.screenOffset, Time.deltaTime * 3.2f);

            // Flotado orgánico frente a la cámara (siempre visible en AR y Simulador)
            float t = Time.time;
            float bobY = Mathf.Sin(t * 2.4f) * 0.011f;
            float swayX = Mathf.Cos(t * 1.3f) * 0.007f;

            Vector3 targetWorldPos = cam.transform.position
                + cam.transform.right * (_currentOffset.x + swayX)
                + cam.transform.up * (_currentOffset.y + bobY)
                + cam.transform.forward * _currentOffset.z;

            _droneRoot.position = Vector3.Lerp(_droneRoot.position, targetWorldPos, Time.deltaTime * 6.5f);

            // Mirar ligeramente hacia el usuario con inclinación amigable
            Vector3 lookDir = (cam.transform.position - _droneRoot.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(lookDir, cam.transform.up);
            if (_celebrateSpin > 0f)
            {
                float stepSpin = Mathf.Min(_celebrateSpin, Time.deltaTime * 540f);
                _celebrateSpin -= stepSpin;
                targetRot *= Quaternion.Euler(0f, _celebrateSpin, 0f);
            }
            _droneRoot.rotation = Quaternion.Slerp(_droneRoot.rotation, targetRot, Time.deltaTime * 6f);

            // Rotación del anillo holográfico y leve aleteo de propulsores
            if (_haloRing) _haloRing.Rotate(Vector3.up, Time.deltaTime * 95f, Space.Self);
            float wingTilt = Mathf.Sin(t * 4.5f) * 8f;
            if (_wingL) _wingL.localRotation = Quaternion.Euler(wingTilt, 0f, 0f);
            if (_wingR) _wingR.localRotation = Quaternion.Euler(-wingTilt, 0f, 0f);

            // Parpadeo de ojos LED
            _blinkTimer -= Time.deltaTime;
            float eyeScaleY = 0.14f;
            if (_blinkTimer <= 0f)
            {
                eyeScaleY = 0.02f;
                if (_blinkTimer <= -0.12f)
                    _blinkTimer = UnityEngine.Random.Range(2.4f, 4.8f);
            }
            if (_eyeL) _eyeL.localScale = new Vector3(0.16f, eyeScaleY, 0.04f);
            if (_eyeR) _eyeR.localScale = new Vector3(0.16f, eyeScaleY, 0.04f);

            // Barra vocal animada con la amplitud real del audio de voz
            float voiceLevel = 0.05f;
            if (_voiceSource != null && _voiceSource.isPlaying && !_voiceSource.mute)
            {
                _voiceSource.GetOutputData(_audioSamples, 0);
                float sum = 0f;
                for (int i = 0; i < _audioSamples.Length; i++)
                    sum += Mathf.Abs(_audioSamples[i]);
                voiceLevel = Mathf.Clamp(0.05f + (sum / _audioSamples.Length) * 1.4f, 0.05f, 0.22f);
            }
            if (_voiceBar) _voiceBar.localScale = new Vector3(0.36f, voiceLevel, 0.04f);

            // Flecha indicadora pulsante hacia la acción sugerida
            if (_pointerArrow)
            {
                _pointerArrow.localRotation = Quaternion.Slerp(
                    _pointerArrow.localRotation,
                    Quaternion.Euler(st.pointerLocalEuler),
                    Time.deltaTime * 5f);
                float pScale = 0.90f + 0.18f * (0.5f + 0.5f * Mathf.Sin(t * 6f));
                _pointerArrow.localScale = Vector3.one * pScale;
            }
        }

        void ApplyDroneColor(Color c)
        {
            SetColor(_bandRenderer, c);
            SetColor(_beaconRenderer, c);
            SetColor(_eyeLRenderer, c);
            SetColor(_eyeRRenderer, c);
            SetColor(_voiceBarRenderer, c);
            SetColor(_haloRenderer, c * 0.75f);
            SetColor(_pointerRenderer, c);
        }

        void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_Color", c);
            r.SetPropertyBlock(_mpb);
        }
    }
}
