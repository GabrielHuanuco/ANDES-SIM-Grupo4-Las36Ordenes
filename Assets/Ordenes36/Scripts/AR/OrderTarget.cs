using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if VUFORIA_ENGINE
using Vuforia;
#endif

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Componente en cada ImageTarget (ORD-01..ORD-08).
    /// Al detectarse el marcador con Vuforia, carga sus datos desde ScenarioData,
    /// reproduce feedback sonoro + barrido láser y muestra la ficha/diorama 3D con tolerancia
    /// a pérdida momentánea de tracking y soporte para Fijar AR (Pin).
    /// </summary>
#if VUFORIA_ENGINE
    [RequireComponent(typeof(ObserverBehaviour))]
#endif
    public class OrderTarget : MonoBehaviour
    {
        [Tooltip("Id de la orden en ScenarioData (ORD-01..ORD-08).")]
        public string orderId = "ORD-01";
        public OrderCard ficha;
        [Tooltip("Segundos de gracia antes de ocultar el holograma si tiembla la cámara.")]
        public float trackingLossGraceSeconds = 0.85f;

        public static event System.Action<OrderTarget, OrderData> OnOrderFound;
        public static event System.Action<OrderTarget> OnOrderLost;

        static readonly HashSet<OrderTarget> s_TrackedTargets = new HashSet<OrderTarget>();
        public static int TrackedCount => s_TrackedTargets.Count;
        public static OrderTarget LastActiveTarget { get; private set; }

#if VUFORIA_ENGINE
        ObserverBehaviour _observer;
#endif
        OrderData _data;
        Coroutine _lostDelay;
        bool _isVisible;
        Vector3 _originalLocalPos;
        Quaternion _originalLocalRot;
        bool _pinnedToCamera;

        public OrderData Data => _data;
        public bool IsVisible => _isVisible;

        void Awake()
        {
            if (ficha != null)
            {
                _originalLocalPos = ficha.transform.localPosition;
                _originalLocalRot = ficha.transform.localRotation;
            }
        }

        void Start()
        {
#if VUFORIA_ENGINE
            _observer = GetComponent<ObserverBehaviour>();
            if (string.IsNullOrEmpty(orderId) && _observer) orderId = _observer.TargetName;
#endif
            var gm = GameManager.I;
            _data = gm != null ? gm.GetOrder(orderId) : null;
            if (_data == null)
            {
                Debug.LogWarning($"[OrderTarget] No hay datos para '{orderId}' en ScenarioData.");
                return;
            }

            if (ficha != null)
            {
                int total = gm != null && gm.data != null ? gm.data.totalOrdenes : 36;
                ficha.Bind(_data, total);
            }
        }

        void OnDisable()
        {
            s_TrackedTargets.Remove(this);
        }

        /// <summary>Conectado a DefaultObserverEventHandler.OnTargetFound.</summary>
        public void HandleTargetFound()
        {
            if (_lostDelay != null)
            {
                StopCoroutine(_lostDelay);
                _lostDelay = null;
            }

            s_TrackedTargets.Add(this);
            LastActiveTarget = this;

            if (GameManager.I != null)
            {
                GameManager.I.RegisterEvidence(orderId);
                GameManager.I.SetActiveOrder(orderId);
            }

            if (!_isVisible)
            {
                AudioManager.I?.PlayScanLock();
            }

            _isVisible = true;
            if (ficha != null)
            {
                ForceEnableRenderers(ficha.gameObject);
                ficha.Show(playLaserScan: true);
            }

            OnOrderFound?.Invoke(this, _data);
        }

        /// <summary>Conectado a DefaultObserverEventHandler.OnTargetLost.</summary>
        public void HandleTargetLost()
        {
            s_TrackedTargets.Remove(this);
            if (_pinnedToCamera || (GameManager.I != null && GameManager.I.IsArPinned && LastActiveTarget == this))
                return;

            if (_lostDelay != null) StopCoroutine(_lostDelay);
            if (gameObject.activeInHierarchy)
                _lostDelay = StartCoroutine(HideAfterGrace());
            else
                HideNow();
        }

        IEnumerator HideAfterGrace()
        {
            yield return new WaitForSeconds(trackingLossGraceSeconds);
            _lostDelay = null;
            if (!s_TrackedTargets.Contains(this) && !_pinnedToCamera)
                HideNow();
        }

        public void HideNow()
        {
            _isVisible = false;
            if (ficha != null) ficha.Hide();
            OnOrderLost?.Invoke(this);
        }

        /// <summary>
        /// Muestra/fija la ficha frente a la cámara (para botón "Fijar AR" o Modo Simulador sin cámara).
        /// </summary>
        public void SetFloatingMode(bool floating, Camera cam, string overrideOrderId = null)
        {
            _pinnedToCamera = floating;
            if (ficha == null) return;

            if (floating)
            {
                if (!string.IsNullOrEmpty(overrideOrderId))
                    BindOrder(overrideOrderId);

                Transform camT = cam != null ? cam.transform : null;
                transform.position = camT != null ? camT.position + camT.forward * 0.68f - camT.up * 0.115f : new Vector3(0f, -0.115f, 0.68f);
                if (camT != null)
                {
                    Vector3 flatForward = new Vector3(camT.forward.x, 0f, camT.forward.z);
                    if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
                    transform.rotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
                }
                else
                {
                    transform.rotation = Quaternion.identity;
                }

                ficha.transform.localPosition = Vector3.zero;
                ficha.transform.localRotation = Quaternion.identity;
                HandleTargetFound();
            }
            else
            {
                ficha.transform.localPosition = _originalLocalPos;
                ficha.transform.localRotation = _originalLocalRot;
                if (!s_TrackedTargets.Contains(this))
                    HideNow();
            }
        }

        public void BindOrder(string newOrderId)
        {
            var gm = GameManager.I;
            var ord = gm != null ? gm.GetOrder(newOrderId) : null;
            if (ord == null) return;
            orderId = newOrderId;
            _data = ord;
            if (ficha != null)
                ficha.Bind(ord, gm.data != null ? gm.data.totalOrdenes : 36);
        }

        static void ForceEnableRenderers(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
            foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                c.enabled = true;
        }
    }
}
