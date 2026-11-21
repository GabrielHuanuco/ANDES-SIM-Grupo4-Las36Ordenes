using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Panel_Inventario requerido en el documento técnico (RF-05 / AC-02):
    /// suma totales en tiempo real (bloqueadas, pagadas, detenidas, no reenviadas, retenidas)
    /// y permite saltar entre las 8 órdenes con marcador desde el simulador.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        public GameObject panelRoot;
        public TMP_Text txtResumenProgreso;
        public TMP_Text txtTotales36;
        public Button[] botonesOrdenes = new Button[8];
        public TMP_Text[] etiquetasOrdenes = new TMP_Text[8];
        public Button btnCerrar;

        void OnEnable()
        {
            if (GameManager.I != null)
                GameManager.I.OnStateChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (GameManager.I != null)
                GameManager.I.OnStateChanged -= Refresh;
        }

        void Start()
        {
            if (btnCerrar != null)
                btnCerrar.onClick.AddListener(() => SetOpen(false));

            for (int i = 0; i < botonesOrdenes.Length; i++)
            {
                if (botonesOrdenes[i] == null) continue;
                int idx = i;
                botonesOrdenes[i].onClick.AddListener(() => SelectOrder($"ORD-{idx + 1:00}"));
            }
            Refresh();
        }

        public void SetOpen(bool open)
        {
            AudioManager.I?.PlayClick();
            if (panelRoot != null) panelRoot.SetActive(open);
            if (open) Refresh();
        }

        public void Toggle()
        {
            if (panelRoot == null) return;
            SetOpen(!panelRoot.activeSelf);
        }

        void SelectOrder(string orderId)
        {
            AudioManager.I?.PlayClick();
            var gm = GameManager.I;
            if (gm == null) return;
            gm.SetActiveOrder(orderId);

            var hud = FindAnyObjectByType<ScanHUD>();
            if (hud != null)
                hud.ShowOrderInSimulator(orderId);
            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.I;
            if (gm == null || gm.data == null) return;

            var s = gm.GetBatchSummary();
            string fandTag = gm.TypoFandationSolved
                ? "<color=#10B981><b>Detectado [OK]</b></color>"
                : "<color=#F59E0B>Pendiente (ORD-05)</color>";

            if (txtResumenProgreso != null)
            {
                txtResumenProgreso.text =
                    $"<color=#94A3B8><b>TU PROGRESO</b></color>\n\n" +
                    $"• Escaneadas: <color=#38BDF8><b>{gm.ScannedMarkerOrdersCount}/8</b></color> marcadores\n" +
                    $"• Clasificadas: <color=#10B981><b>{gm.ClassifiedOrdersCount}/8</b></color> ({gm.CorrectClassificationsCount} ok)\n" +
                    $"• Typo ORD-05: {fandTag}\n" +
                    $"• Reglas activas: <color=#10B981><b>{gm.Defensas.Count}/3</b></color>";
            }

            if (txtTotales36 != null)
            {
                string robadoFmt = "US$ " + s.montoRobadoUSD.ToString("N0", CultureInfo.InvariantCulture);
                string salvadoDefFmt = "US$ " + s.montoRetenidoDefensaUSD.ToString("N0", CultureInfo.InvariantCulture);
                string modeTag = gm.mode == SimMode.Defensa ? "<color=#10B981>DEFENSA ACTIVA</color>" : "<color=#EF4444>ATAQUE 2016</color>";
                txtTotales36.text =
                    $"<color=#94A3B8><b>BALANCE DEL LOTE (36 ÓRDENES · US$ 951M)</b></color> · <b>{modeTag}</b>\n\n" +
                    $"• <color=#38BDF8>Bloqueadas (JUPITER):</color> <b>{s.bloqueadas}</b>\n" +
                    $"• <color=#EF4444>Pagadas a Manila:</color> <b>{s.pagadas}</b> ({robadoFmt})\n" +
                    $"• <color=#F59E0B>Detenida («Fandation»):</color> <b>{s.detenidas}</b> · Sin reenvío: <b>{s.noReenviadas}</b>\n" +
                    $"• <color=#10B981>Retenidas en escudo:</color> <b>{s.retenidas}/36</b> ({salvadoDefFmt})";
            }

            for (int i = 0; i < etiquetasOrdenes.Length; i++)
            {
                if (etiquetasOrdenes[i] == null) continue;
                string ordId = $"ORD-{i + 1:00}";
                var ord = gm.GetOrder(ordId);
                if (ord == null) continue;

                bool isSel = gm.ActiveOrderId == ordId;
                var cls = gm.GetPlayerClassification(ordId);
                string okCol = isSel ? "#D1FAE5" : "#10B981";
                string errCol = isSel ? "#FECACA" : "#EF4444";
                string unkCol = isSel ? "#E2E8F0" : "#94A3B8";
                string clsBadge = cls == PlayerClassification.SinClasificar
                    ? $"<color={unkCol}>[?]</color>"
                    : (cls == ord.ClasificacionEsperada() ? $"<color={okCol}>[OK]</color>" : $"<color={errCol}>[X]</color>");
                etiquetasOrdenes[i].text = $"<b>{ordId}</b> · ${(ord.montoUSD / 1000000):0}M {clsBadge}";
                if (botonesOrdenes[i] != null && botonesOrdenes[i].targetGraphic is Image bg)
                    bg.color = isSel ? new Color(0.145f, 0.388f, 0.922f, 0.95f) : new Color(0.118f, 0.161f, 0.231f, 0.98f);
            }
        }
    }
}
