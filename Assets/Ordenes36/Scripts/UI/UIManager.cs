using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Orquestador de interfaz 2D SOC (contrato ANDES-SIM):
    /// Menú principal/briefing, retícula AR de escaneo, barra superior compacta,
    /// panel de guía/marcadores, pantalla final de resultados (EndScenario) y créditos.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager I;

        [Header("Paneles Principales")]
        public GameObject panelMenu;
        public GameObject panelHud;
        public GameObject panelGuia;
        public GameObject panelFinal;
        public GameObject panelCreditos;
        public InventoryUI inventoryUI;

        [Header("Retícula de Escaneo AR")]
        public GameObject reticleContainer;
        public Image reticleImage;
        public TMP_Text txtReticleHint;

        [Header("Barra Superior HUD")]
        public TMP_Text txtFaseModo;
        public TMP_Text txtPasoDidactico;
        public TMP_Text txtContadorRiesgo;
        public TMP_Text txtBtnModo;
        public TMP_Text txtBtnPin;
        public TMP_Text txtBtnAudio;
        public TMP_Text txtToast;

        [Header("Botones Menú Principal")]
        public Button btnIniciarAR;
        public Button btnIniciarSimulador;
        public Button btnAbrirGuia;
        public Button btnAbrirCreditos;

        [Header("Botones HUD")]
        public Button btnToggleModo;
        public Button btnTogglePin;
        public Button btnToggleInventario;
        public Button btnFinalizar;
        public Button btnToggleAudio;
        public Button btnVolverMenu;

        [Header("Botones Subpaneles")]
        public Button btnCerrarGuia;
        public Button btnCerrarCreditos;
        public Button btnReiniciarFinal;
        public Button btnMenuDesdeFinal;

        [Header("Textos Pantalla Final")]
        public TMP_Text txtFinalResumen;
        public TMP_Text txtFinalPistaComplice;

        Coroutine _toastRoutine;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
        }

        void OnEnable()
        {
            if (GameManager.I != null)
            {
                GameManager.I.OnStateChanged += RefreshHud;
                GameManager.I.OnScenarioEnded += ShowFinalScreen;
                GameManager.I.OnOrderClassified += HandleOrderClassified;
                GameManager.I.OnTypoSolved += HandleTypoSolved;
            }
        }

        void OnDisable()
        {
            if (GameManager.I != null)
            {
                GameManager.I.OnStateChanged -= RefreshHud;
                GameManager.I.OnScenarioEnded -= ShowFinalScreen;
                GameManager.I.OnOrderClassified -= HandleOrderClassified;
                GameManager.I.OnTypoSolved -= HandleTypoSolved;
            }
        }

        void Start()
        {
            WireButtons();
            if (GameManager.I != null)
            {
                GameManager.I.OnStateChanged -= RefreshHud;
                GameManager.I.OnStateChanged += RefreshHud;
                GameManager.I.OnScenarioEnded -= ShowFinalScreen;
                GameManager.I.OnScenarioEnded += ShowFinalScreen;
                GameManager.I.OnOrderClassified -= HandleOrderClassified;
                GameManager.I.OnOrderClassified += HandleOrderClassified;
                GameManager.I.OnTypoSolved -= HandleTypoSolved;
                GameManager.I.OnTypoSolved += HandleTypoSolved;
            }

            ShowMenu();
            RefreshHud();
        }

        void WireButtons()
        {
            if (btnIniciarAR) btnIniciarAR.onClick.AddListener(StartARMode);
            if (btnIniciarSimulador) btnIniciarSimulador.onClick.AddListener(StartSimulatorMode);
            if (btnAbrirGuia) btnAbrirGuia.onClick.AddListener(() => OpenSubPanel(panelGuia));
            if (btnAbrirCreditos) btnAbrirCreditos.onClick.AddListener(() => OpenSubPanel(panelCreditos));

            if (btnToggleModo) btnToggleModo.onClick.AddListener(ToggleSimMode);
            if (btnTogglePin) btnTogglePin.onClick.AddListener(TogglePinAR);
            if (btnToggleInventario) btnToggleInventario.onClick.AddListener(() => inventoryUI?.Toggle());
            if (btnFinalizar) btnFinalizar.onClick.AddListener(() => { AudioManager.I?.PlayClick(); GameManager.I?.EndScenario(); });
            if (btnToggleAudio) btnToggleAudio.onClick.AddListener(() => { AudioManager.I?.ToggleMute(); RefreshHud(); });
            if (btnVolverMenu) btnVolverMenu.onClick.AddListener(() => { AudioManager.I?.PlayClick(); ShowMenu(); });

            if (btnCerrarGuia) btnCerrarGuia.onClick.AddListener(() => CloseSubPanel(panelGuia));
            if (btnCerrarCreditos) btnCerrarCreditos.onClick.AddListener(() => CloseSubPanel(panelCreditos));
            if (btnReiniciarFinal) btnReiniciarFinal.onClick.AddListener(RestartFromFinal);
            if (btnMenuDesdeFinal) btnMenuDesdeFinal.onClick.AddListener(() => { AudioManager.I?.PlayClick(); ShowMenu(); });
        }

        public void ShowMenu()
        {
            SetActiveAll(menu: true, hud: false, guia: false, finalP: false, creditos: false);
            inventoryUI?.SetOpen(false);
        }

        public void StartARMode()
        {
            AudioManager.I?.PlayClick();
            if (GameManager.I != null)
            {
                GameManager.I.IsSimulatorWithoutCamera = false;
                GameManager.I.SetArPinned(false);
            }
            var hud = FindAnyObjectByType<ScanHUD>();
            hud?.ExitSimulator();

            SetActiveAll(menu: false, hud: true, guia: false, finalP: false, creditos: false);
            ShowToast("Apunta la cámara al marcador impreso ORD-01..08.");
            RefreshHud();
        }

        public void StartSimulatorMode()
        {
            AudioManager.I?.PlayClick();
            if (GameManager.I != null)
                GameManager.I.IsSimulatorWithoutCamera = true;

            SetActiveAll(menu: false, hud: true, guia: false, finalP: false, creditos: false);
            var hud = FindAnyObjectByType<ScanHUD>();
            hud?.ShowOrderInSimulator(GameManager.I != null ? GameManager.I.ActiveOrderId : "ORD-01");
            ShowToast("Simulador listo. Clasifica la orden o abre Órdenes (36).");
            RefreshHud();
        }

        void OpenSubPanel(GameObject p)
        {
            AudioManager.I?.PlayClick();
            if (p) p.SetActive(true);
        }

        void CloseSubPanel(GameObject p)
        {
            AudioManager.I?.PlayClick();
            if (p) p.SetActive(false);
        }

        void ToggleSimMode()
        {
            AudioManager.I?.PlayClick();
            var gm = GameManager.I;
            if (gm == null) return;
            var next = gm.mode == SimMode.Ataque ? SimMode.Defensa : SimMode.Ataque;
            gm.SetMode(next);
            ShowToast(next == SimMode.Defensa
                ? "Defensa activa: escudo bloqueando las 36 órdenes SWIFT."
                : "Modo Ataque 2016: observando el incidente sin defensas.");
        }

        void TogglePinAR()
        {
            AudioManager.I?.PlayClick();
            var gm = GameManager.I;
            if (gm == null) return;
            gm.TogglePinAR();

            var target = OrderTarget.LastActiveTarget ?? FindAnyObjectByType<OrderTarget>();
            if (target != null && !gm.IsSimulatorWithoutCamera)
                target.SetFloatingMode(gm.IsArPinned, Camera.main, gm.ActiveOrderId);

            ShowToast(gm.IsArPinned
                ? "Holograma fijado en pantalla."
                : "Holograma devuelto al marcador.");
            RefreshHud();
        }

        void HandleOrderClassified(string orderId, PlayerClassification guess, bool ok)
        {
            ShowToast(ok
                ? $"[OK] {orderId} clasificada."
                : $"[X] {orderId} no coincide. Revisa monto y destino.");
        }

        void HandleTypoSolved()
        {
            ShowToast("Typo hallado: «SHALIKA FANDATION» (distancia 2) retuvo US$ 20M.");
        }

        public void ShowFinalScreen()
        {
            var gm = GameManager.I;
            if (gm == null || gm.data == null) return;

            var atk = RuleEngine.EvaluateBatch(gm.data, SimMode.Ataque, System.Array.Empty<string>());
            var def = RuleEngine.EvaluateBatch(gm.data, SimMode.Defensa, gm.Defensas);

            string atkLoss = "US$ " + atk.montoRobadoUSD.ToString("N0", CultureInfo.InvariantCulture);
            string defLoss = "US$ " + def.montoRobadoUSD.ToString("N0", CultureInfo.InvariantCulture);
            string saved = "US$ " + def.montoRetenidoDefensaUSD.ToString("N0", CultureInfo.InvariantCulture);

            if (txtFinalResumen != null)
            {
                txtFinalResumen.text =
                    $"<color=#94A3B8><b>IMPACTO: SIN DEFENSAS vs. CON REGLAS</b></color>\n" +
                    $"• <color=#EF4444><b>Sin defensas (2016):</b></color> {atk.pagadas} pagadas ({atkLoss} robados) · {atk.bloqueadas} bloq. · {atk.detenidas} Fandation · {atk.noReenviadas} sin reenvío.\n" +
                    $"• <color=#10B981><b>Con defensas ({gm.Defensas.Count}/3):</b></color> <b>{def.retenidas}/36</b> retenidas · Robo: <b>{defLoss}</b> · Protegido: <b>{saved}</b>.\n\n" +
                    $"<color=#94A3B8><b>DESEMPEÑO</b></color>\n" +
                    $"• Órdenes revisadas: <b>{gm.ScannedMarkerOrdersCount}/8</b>   ·   Aciertos: <b>{gm.CorrectClassificationsCount}/8</b>   ·   Typo ORD-05: <b>{(gm.TypoFandationSolved ? "<color=#10B981>OK</color>" : "<color=#F59E0B>Pendiente</color>")}</b>";
            }

            if (txtFinalPistaComplice != null)
            {
                txtFinalPistaComplice.text =
                    "<color=#F59E0B><b>PISTA · CÓMPLICE INTERNO:</b></color>\n" +
                    "Todas salieron de noche (<b>20:36–03:59 h</b>) con un solo usuario (<b>Operador 1</b>) e impresora <b>gp.ocx</b> apagada.\n" +
                    "Sospechosos a evaluar: <i>Ing. S. Torres (TI), Lic. H. Benavides (Pagos), C. Mendoza (SWIFT) y R. Aliaga (Externo)</i>.";
            }

            SetActiveAll(menu: false, hud: true, guia: false, finalP: true, creditos: false);
            inventoryUI?.SetOpen(false);
        }

        void RestartFromFinal()
        {
            AudioManager.I?.PlayClick();
            GameManager.I?.ResetSimulation();
            if (GameManager.I != null && GameManager.I.IsSimulatorWithoutCamera)
                StartSimulatorMode();
            else
                StartARMode();
        }

        void SetActiveAll(bool menu, bool hud, bool guia, bool finalP, bool creditos)
        {
            if (panelMenu) panelMenu.SetActive(menu);
            if (panelHud) panelHud.SetActive(hud);
            if (panelGuia) panelGuia.SetActive(guia);
            if (panelFinal) panelFinal.SetActive(finalP);
            if (panelCreditos) panelCreditos.SetActive(creditos);
        }

        public void ShowToast(string msg, float duration = 3.2f)
        {
            if (txtToast == null || string.IsNullOrEmpty(msg)) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(msg, duration));
        }

        IEnumerator ToastRoutine(string msg, float duration)
        {
            txtToast.transform.parent.gameObject.SetActive(true);
            txtToast.text = msg;
            yield return new WaitForSeconds(duration);
            txtToast.transform.parent.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        public void RefreshHud()
        {
            var gm = GameManager.I;
            if (gm == null) return;

            var s = gm.GetBatchSummary();
            if (txtFaseModo != null)
            {
                string modeColor = gm.mode == SimMode.Defensa ? "#10B981" : "#EF4444";
                txtFaseModo.text = $"<color={modeColor}><b>{gm.mode.ToString().ToUpperInvariant()}</b></color>  <color=#94A3B8>·</color>  {gm.ActiveOrderId} ({gm.ScannedMarkerOrdersCount}/8)";
            }

            if (txtPasoDidactico != null)
            {
                if (gm.mode == SimMode.Defensa)
                {
                    txtPasoDidactico.text = gm.Defensas.Count >= 3
                        ? "<color=#10B981>Escudo activo:</color> 36/36 órdenes retenidas. Pulsa <b>Reporte Final</b> para cerrar."
                        : $"<color=#10B981>Activa las {3 - gm.Defensas.Count} reglas</color> de la derecha en el tablero 3D.";
                }
                else if (gm.phase == SimPhase.Analisis)
                {
                    txtPasoDidactico.text = gm.TypoFandationSolved
                        ? "<color=#38BDF8>Siguiente:</color> Toca <b>Pasar a DEFENSA</b> para frenar el robo."
                        : "<color=#F59E0B>Audita:</color> Toca las 3 fallas (izq.) y pulsa <b>TYPO :59:</b> en ORD-05.";
                }
                else if (gm.GetPlayerClassification(gm.ActiveOrderId) == PlayerClassification.SinClasificar)
                {
                    txtPasoDidactico.text = $"<color=#38BDF8>Paso actual:</color> Clasifica <b>{gm.ActiveOrderId}</b> abajo en la ficha 3D.";
                }
                else if (!gm.TypoFandationSolved)
                {
                    txtPasoDidactico.text = "<color=#F59E0B>Investiga:</color> Abre <b>Órdenes (36)</b> -> selecciona <b>ORD-05</b> y detecta el typo.";
                }
                else
                {
                    txtPasoDidactico.text = "<color=#38BDF8>Siguiente:</color> Pulsa <b>Pasar a DEFENSA</b> para proteger los US$ 951M.";
                }
            }

            if (txtContadorRiesgo != null)
            {
                string riskStr = "US$ " + s.montoRobadoUSD.ToString("N0", CultureInfo.InvariantCulture);
                txtContadorRiesgo.text = gm.mode == SimMode.Defensa && s.montoRobadoUSD <= 0
                    ? "<color=#10B981><b>US$ 0</b> EN RIESGO</color>"
                    : $"<color=#EF4444><b>{riskStr}</b> ROBADOS</color>";
            }

            if (txtBtnModo != null)
                txtBtnModo.text = gm.mode == SimMode.Defensa ? "Ver ATAQUE" : "Pasar a DEFENSA";

            if (btnToggleModo != null && btnToggleModo.targetGraphic is Image modoBg)
            {
                modoBg.color = gm.mode == SimMode.Defensa
                    ? new Color(0.024f, 0.373f, 0.275f, 0.96f)  // Emerald muted
                    : new Color(0.145f, 0.388f, 0.922f, 0.96f); // Cobalt CTA
            }

            if (txtBtnPin != null)
                txtBtnPin.text = gm.IsArPinned ? "Soltar AR" : "Fijar AR";

            if (txtBtnAudio != null)
                txtBtnAudio.text = (AudioManager.I != null && AudioManager.I.IsMuted) ? "Audio: OFF" : "Audio: ON";

            inventoryUI?.Refresh();
        }

        void Update()
        {
            if (reticleContainer == null || panelHud == null || !panelHud.activeSelf) return;

            bool sim = GameManager.I != null && GameManager.I.IsSimulatorWithoutCamera;
            bool pinned = GameManager.I != null && GameManager.I.IsArPinned;
            bool tracked = OrderTarget.TrackedCount > 0;
            bool showReticle = !sim && !pinned && !tracked;

            if (reticleContainer.activeSelf != showReticle)
                reticleContainer.SetActive(showReticle);

            if (showReticle && reticleImage != null)
            {
                float pulse = 1f + 0.045f * Mathf.Sin(Time.time * 3.2f);
                reticleImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }
    }
}
