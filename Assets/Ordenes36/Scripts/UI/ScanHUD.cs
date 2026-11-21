using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Controla el modo Simulador 3D sin cámara (útil en Unity Editor o si no se tienen
    /// los marcadores impresos a mano) y conecta con los targets AR reales (ORD-01..08).
    /// </summary>
    public class ScanHUD : MonoBehaviour
    {
        public Button btnSimularEscaneo;
        public TMP_Text txtBtnSimular;

        bool _simulandoSinCamara;
        OrderTarget _targetSimulador;

        void Start()
        {
            if (btnSimularEscaneo != null)
                btnSimularEscaneo.onClick.AddListener(ToggleSimulacionOrden);
            RefreshUI();
        }

        public void ShowOrderInSimulator(string orderId)
        {
            if (_targetSimulador == null)
                _targetSimulador = FindAnyObjectByType<OrderTarget>();
            if (_targetSimulador == null) return;

            // Apagar cualquier otro target que pudiera estar simulado
            foreach (var t in FindObjectsByType<OrderTarget>())
            {
                if (t != _targetSimulador)
                    t.SetFloatingMode(false, Camera.main);
            }

            _simulandoSinCamara = true;
            if (GameManager.I != null)
                GameManager.I.IsSimulatorWithoutCamera = true;

            _targetSimulador.SetFloatingMode(true, Camera.main, orderId);
            RefreshUI();
        }

        public void ExitSimulator()
        {
            _simulandoSinCamara = false;
            if (_targetSimulador != null)
                _targetSimulador.SetFloatingMode(false, Camera.main);
            RefreshUI();
        }

        void ToggleSimulacionOrden()
        {
            AudioManager.I?.PlayClick();
            if (_simulandoSinCamara)
            {
                ExitSimulator();
                if (GameManager.I != null)
                    GameManager.I.IsSimulatorWithoutCamera = false;
            }
            else
            {
                string id = GameManager.I != null ? GameManager.I.ActiveOrderId : "ORD-01";
                ShowOrderInSimulator(id);
            }
        }

        public void RefreshUI()
        {
            if (txtBtnSimular != null)
                txtBtnSimular.text = _simulandoSinCamara ? "Ocultar Simulador" : "Simulador 3D";
        }
    }
}
