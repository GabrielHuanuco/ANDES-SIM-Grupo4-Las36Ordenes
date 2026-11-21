using System;
using System.Collections.Generic;
using UnityEngine;

namespace AndesSim.Ordenes36
{
    public enum SimMode { Ataque, Defensa }

    /// <summary>
    /// Contrato mínimo común a los 11 escenarios de ANDES-SIM + estado completo del Escenario 4:
    /// 1. ATAQUE (Revivir 2016) -> 2. ANÁLISIS (Auditoría MT103 + Typo) -> 3. DEFENSA (Contramedidas).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;                 // instancia única

        public ScenarioData data;                    // textos, fechas, cifras del escenario
        public SimMode mode = SimMode.Ataque;
        public SimPhase phase = SimPhase.Ataque;

        // IDs de vulnerabilidades (Análisis) y controles (Defensa)
        public const string VULN_LIMITES = "VULN_SIN_LIMITES";
        public const string VULN_DOBLE_FIRMA = "VULN_SIN_DOBLE_FIRMA";
        public const string VULN_BENEFICIARIO = "VULN_BENEFICIARIO_NUEVO";

        public const string DEF_LIMITES = "DEF_LIMITES_MONTO_HORARIO";
        public const string DEF_DOBLE_FIRMA = "DEF_DOBLE_APROBACION";
        public const string DEF_LISTA_BLANCA = "DEF_LISTA_BENEFICIARIOS";

        public event Action<string> OnEvidenceRegistered;
        public event Action<string> OnDefenseApplied;
        public event Action<SimPhase> OnPhaseChanged;
        public event Action<string> OnActiveOrderChanged;
        public event Action<string, PlayerClassification, bool> OnOrderClassified;
        public event Action OnTypoSolved;
        public event Action<bool> OnPinChanged;
        public event Action OnStateChanged;
        public event Action OnScenarioEnded;

        readonly HashSet<string> _evidencias = new HashSet<string>();
        readonly HashSet<string> _vulnerabilidadesAnalizadas = new HashSet<string>();
        readonly HashSet<string> _defensas = new HashSet<string>();
        readonly Dictionary<string, PlayerClassification> _clasificaciones = new Dictionary<string, PlayerClassification>();
        readonly HashSet<string> _clasificacionesCorrectas = new HashSet<string>();

        public string ActiveOrderId { get; private set; } = "ORD-01";
        public bool IsArPinned { get; private set; }
        public bool TypoFandationSolved { get; private set; }
        public bool IsSimulatorWithoutCamera { get; set; }

        public IReadOnlyCollection<string> Evidencias => _evidencias;
        public IReadOnlyCollection<string> VulnerabilidadesAnalizadas => _vulnerabilidadesAnalizadas;
        public IReadOnlyCollection<string> Defensas => _defensas;
        public int ScannedMarkerOrdersCount
        {
            get
            {
                int count = 0;
                if (data == null) return 0;
                foreach (var o in data.ordenes)
                    if (o != null && o.tieneMarcadorFisico && _evidencias.Contains(o.id)) count++;
                return count;
            }
        }
        public int ClassifiedOrdersCount => _clasificaciones.Count;
        public int CorrectClassificationsCount => _clasificacionesCorrectas.Count;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void SetPhase(SimPhase nuevaFase)
        {
            phase = nuevaFase;
            if (nuevaFase == SimPhase.Defensa && _defensas.Count == 0)
            {
                // Activa el primer control o mantiene modo Defensa listo para aplicar contramedidas
                mode = SimMode.Defensa;
            }
            else
            {
                mode = (nuevaFase == SimPhase.Defensa && _defensas.Count > 0) ? SimMode.Defensa : SimMode.Ataque;
            }

            Debug.Log($"[GameManager] Fase cambiada a: {phase} (Modo: {mode})");
            OnPhaseChanged?.Invoke(phase);
            OnStateChanged?.Invoke();
        }

        public void SetMode(SimMode nuevoModo)
        {
            mode = nuevoModo;
            if (nuevoModo == SimMode.Defensa)
            {
                phase = SimPhase.Defensa;
                if (_defensas.Count == 0)
                {
                    ApplyDefense(DEF_LIMITES);
                    ApplyDefense(DEF_DOBLE_FIRMA);
                    ApplyDefense(DEF_LISTA_BLANCA);
                    return;
                }
            }
            else if (phase == SimPhase.Defensa)
            {
                phase = SimPhase.Ataque;
            }

            OnPhaseChanged?.Invoke(phase);
            OnStateChanged?.Invoke();
        }

        public void SetActiveOrder(string orderId)
        {
            if (string.IsNullOrEmpty(orderId) || ActiveOrderId == orderId) return;
            ActiveOrderId = orderId;
            OnActiveOrderChanged?.Invoke(orderId);
            OnStateChanged?.Invoke();
        }

        public void SetArPinned(bool pinned)
        {
            if (IsArPinned == pinned) return;
            IsArPinned = pinned;
            OnPinChanged?.Invoke(pinned);
            OnStateChanged?.Invoke();
        }

        public void TogglePinAR() => SetArPinned(!IsArPinned);

        /// <summary>Al encontrar una pista (escanear una orden o auditar una vulnerabilidad).</summary>
        public void RegisterEvidence(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _evidencias.Add(id);
            if (id.StartsWith("ORD-"))
                ActiveOrderId = id;

            OnEvidenceRegistered?.Invoke(id);
            OnStateChanged?.Invoke();
        }

        /// <summary>Registra la clasificación realizada por el jugador para una orden escaneada (RF-02).</summary>
        public bool ClassifyOrder(string orderId, PlayerClassification guess)
        {
            var o = GetOrder(orderId);
            if (o == null) return false;

            RegisterEvidence(orderId);
            _clasificaciones[orderId] = guess;
            bool ok = (guess == o.ClasificacionEsperada());
            if (ok) _clasificacionesCorrectas.Add(orderId);
            else _clasificacionesCorrectas.Remove(orderId);

            OnOrderClassified?.Invoke(orderId, guess, ok);
            OnStateChanged?.Invoke();
            return ok;
        }

        public PlayerClassification GetPlayerClassification(string orderId)
        {
            return _clasificaciones.TryGetValue(orderId ?? string.Empty, out var c)
                ? c
                : PlayerClassification.SinClasificar;
        }

        /// <summary>Marca como resuelta la detección forense de «SHALIKA FANDATION» (RF-03).</summary>
        public void SolveFandationTypo()
        {
            if (!TypoFandationSolved)
            {
                TypoFandationSolved = true;
                RegisterEvidence("TYPO_SHALIKA_FANDATION");
                OnTypoSolved?.Invoke();
                OnStateChanged?.Invoke();
            }
        }

        /// <summary>Marca o desmarca una vulnerabilidad técnica auditada en la fase de Análisis.</summary>
        public void ToggleVulnerability(string vulnId)
        {
            if (string.IsNullOrEmpty(vulnId)) return;
            if (!_vulnerabilidadesAnalizadas.Add(vulnId))
                _vulnerabilidadesAnalizadas.Remove(vulnId);
            else
                RegisterEvidence(vulnId);

            OnStateChanged?.Invoke();
        }

        public bool IsVulnerabilityAnalyzed(string vulnId) => _vulnerabilidadesAnalizadas.Contains(vulnId);

        /// <summary>Contrato mínimo: activa una contramedida en el modo defensa.</summary>
        public void ApplyDefense(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _defensas.Add(id);
            mode = SimMode.Defensa;
            phase = SimPhase.Defensa;
            OnDefenseApplied?.Invoke(id);
            OnStateChanged?.Invoke();
        }

        /// <summary>Activa o desactiva un control técnico de defensa desde la interfaz interactiva.</summary>
        public void ToggleDefense(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_defensas.Contains(id))
            {
                _defensas.Remove(id);
                if (_defensas.Count == 0 && phase != SimPhase.Defensa)
                    mode = SimMode.Ataque;
                OnStateChanged?.Invoke();
            }
            else
            {
                ApplyDefense(id);
            }
        }

        public bool IsDefenseActive(string id) => _defensas.Contains(id);

        /// <summary>Evalúa qué estado tendría la orden según el modo y los controles de defensa activos.</summary>
        public OrderStatus EvaluateOrderStatus(OrderData o, out string motivoTecnico)
        {
            return RuleEngine.EvaluateOrder(o, data, mode, _defensas, out motivoTecnico);
        }

        public RuleEngine.BatchSummary GetBatchSummary()
        {
            return RuleEngine.EvaluateBatch(data, mode, _defensas);
        }

        public void ResetSimulation()
        {
            _evidencias.Clear();
            _vulnerabilidadesAnalizadas.Clear();
            _defensas.Clear();
            _clasificaciones.Clear();
            _clasificacionesCorrectas.Clear();
            TypoFandationSolved = false;
            ActiveOrderId = "ORD-01";
            mode = SimMode.Ataque;
            phase = SimPhase.Ataque;
            OnPhaseChanged?.Invoke(phase);
            OnStateChanged?.Invoke();
        }

        /// <summary>Muestra el resultado del modo actual (contrato mínimo ANDES-SIM).</summary>
        public void EndScenario()
        {
            Debug.Log($"[GameManager] Fin del escenario en modo {mode}. Evidencias: {_evidencias.Count}, defensas: {_defensas.Count}");
            OnScenarioEnded?.Invoke();
        }

        public OrderData GetOrder(string id) => data != null ? data.GetOrder(id) : null;
    }
}
