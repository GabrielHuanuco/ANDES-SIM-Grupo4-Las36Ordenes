using UnityEngine;
using UnityEngine.EventSystems;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Permite tocar con el dedo en Android o hacer clic con el mouse sobre cualquier
    /// tarjeta, botón o nodo de la matriz 3D flotante usando PhysicsRaycaster + EventSystem.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Interactive3DCard : MonoBehaviour, IPointerClickHandler
    {
        public enum CardAction
        {
            SetPhaseAtaque,
            SetPhaseAnalisis,
            SetPhaseDefensa,
            ToggleItem0,
            ToggleItem1,
            ToggleItem2,
            ClassifyBloqueada,
            ClassifyPagada,
            ClassifyRetenida,
            InspectTypo,
            SelectMatrixOrder,
            StepCycle
        }

        public CardAction action;
        public OrderCard parentStage;
        public int orderIndex = -1;

        Vector3 _baseScale;
        float _pulseTimer;
        float _lastClickTime = -1f;

        void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Execute();
        }

        public void Execute()
        {
            // Evita doble disparo accidental en el mismo toque/frame
            if (Time.unscaledTime - _lastClickTime < 0.12f) return;
            _lastClickTime = Time.unscaledTime;

            _pulseTimer = 0.22f;
            AudioManager.I?.PlayClick();

            var gm = GameManager.I;
            if (gm == null) return;

            string activeId = (parentStage != null && parentStage.Data != null)
                ? parentStage.Data.id
                : gm.ActiveOrderId;

            switch (action)
            {
                case CardAction.SetPhaseAtaque:
                    gm.SetPhase(SimPhase.Ataque);
                    break;
                case CardAction.SetPhaseAnalisis:
                    gm.SetPhase(SimPhase.Analisis);
                    break;
                case CardAction.SetPhaseDefensa:
                    gm.SetPhase(SimPhase.Defensa);
                    break;
                case CardAction.ToggleItem0:
                    EnsureAnalysisOrDefense(gm);
                    if (gm.phase == SimPhase.Analisis) gm.ToggleVulnerability(GameManager.VULN_LIMITES);
                    else if (gm.phase == SimPhase.Defensa) gm.ToggleDefense(GameManager.DEF_LIMITES);
                    break;
                case CardAction.ToggleItem1:
                    EnsureAnalysisOrDefense(gm);
                    if (gm.phase == SimPhase.Analisis) gm.ToggleVulnerability(GameManager.VULN_DOBLE_FIRMA);
                    else if (gm.phase == SimPhase.Defensa) gm.ToggleDefense(GameManager.DEF_DOBLE_FIRMA);
                    break;
                case CardAction.ToggleItem2:
                    EnsureAnalysisOrDefense(gm);
                    if (gm.phase == SimPhase.Analisis) gm.ToggleVulnerability(GameManager.VULN_BENEFICIARIO);
                    else if (gm.phase == SimPhase.Defensa) gm.ToggleDefense(GameManager.DEF_LISTA_BLANCA);
                    break;
                case CardAction.ClassifyBloqueada:
                    HandleClassify(gm, activeId, PlayerClassification.Bloqueada);
                    break;
                case CardAction.ClassifyPagada:
                    HandleClassify(gm, activeId, PlayerClassification.Pagada);
                    break;
                case CardAction.ClassifyRetenida:
                    HandleClassify(gm, activeId, PlayerClassification.RetenidaODetenida);
                    break;
                case CardAction.InspectTypo:
                    if (parentStage != null) parentStage.TriggerTypoInspection();
                    break;
                case CardAction.SelectMatrixOrder:
                    if (orderIndex >= 0 && orderIndex < 36)
                    {
                        string ordId = $"ORD-{orderIndex + 1:00}";
                        gm.SetActiveOrder(ordId);
                        if (parentStage != null)
                        {
                            var ord = gm.GetOrder(ordId);
                            if (ord != null) parentStage.Bind(ord, gm.data != null ? gm.data.totalOrdenes : 36);
                        }
                    }
                    break;
                case CardAction.StepCycle:
                    if (parentStage != null) parentStage.AdvanceCycleStep();
                    break;
            }
        }

        static void EnsureAnalysisOrDefense(GameManager gm)
        {
            if (gm.phase != SimPhase.Analisis && gm.phase != SimPhase.Defensa)
                gm.SetPhase(SimPhase.Analisis);
        }

        static void HandleClassify(GameManager gm, string orderId, PlayerClassification guess)
        {
            bool ok = gm.ClassifyOrder(orderId, guess);
            AudioManager.I?.PlayClassifyResult(ok);
        }

        void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer -= Time.deltaTime;
                float s = 1f + 0.14f * Mathf.Sin(Mathf.Clamp01(_pulseTimer / 0.22f) * Mathf.PI);
                transform.localScale = _baseScale * s;
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
            }
        }
    }
}
