using System.Collections.Generic;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Motor de reglas transaccionales (RF-04): evalúa cada orden individual y el lote completo
    /// de las 36 órdenes según los controles activos en Modo Defensa.
    /// </summary>
    public static class RuleEngine
    {
        public struct BatchSummary
        {
            public int totalOrdenes;
            public int bloqueadas;
            public int pagadas;
            public int detenidas;
            public int noReenviadas;
            public int retenidas;
            public double montoTotalUSD;
            public double montoRobadoUSD;
            public double montoDetenidoFandationUSD;
            public double montoBloqueadoONoReenviadoUSD;
            public double montoRetenidoDefensaUSD;
        }

        public static OrderStatus EvaluateOrder(
            OrderData o,
            ScenarioData cfg,
            SimMode mode,
            IReadOnlyCollection<string> activeDefenses,
            out string motivoTecnico)
        {
            if (o == null)
            {
                motivoTecnico = string.Empty;
                return OrderStatus.Pagada;
            }

            if (mode == SimMode.Defensa && activeDefenses != null && activeDefenses.Count > 0)
            {
                var motivos = new List<string>();
                bool hasLimites = Contains(activeDefenses, GameManager.DEF_LIMITES);
                bool hasFirma = Contains(activeDefenses, GameManager.DEF_DOBLE_FIRMA);
                bool hasLista = Contains(activeDefenses, GameManager.DEF_LISTA_BLANCA);

                if (hasLimites)
                {
                    double max = cfg != null ? cfg.limiteMontoMaximoUSD : 5000000;
                    int hIni = cfg != null ? cfg.horaInicioLaboral : 8;
                    int hFin = cfg != null ? cfg.horaFinLaboral : 18;

                    if (o.montoUSD > max)
                        motivos.Add($"Monto ({o.MontoFormateado}) excede tope automático (US$ 5M)");
                    if (o.hora24 < hIni || o.hora24 >= hFin)
                        motivos.Add($"Emitida fuera de ventana operativa {hIni:00}–{hFin:00}h ({o.fechaHora})");
                }

                if (hasFirma && !o.tieneDobleFirma)
                {
                    motivos.Add("Falta Autorizador 2 con MFA (principio Maker-Checker / 4 ojos)");
                }

                if (hasLista)
                {
                    var typo = TypoDetector.AnalyzeBeneficiary(o.beneficiario, o.beneficiarioRealEsperado);
                    if (o.tieneTypo || typo.isCloseTypo)
                        motivos.Add($"Validador léxico: '{o.beneficiario}' diverge de '{typo.closestMatch}' (Levenshtein={typo.distance})");
                    else if (!o.beneficiarioEnListaBlanca)
                        motivos.Add($"Beneficiario '{o.beneficiario}' ausente en lista blanca KYC/AML");
                }

                if (motivos.Count > 0)
                {
                    motivoTecnico = "RETENIDA POR MOTOR DE REGLAS:\n• " + string.Join("\n• ", motivos);
                    return OrderStatus.Retenida;
                }
            }

            motivoTecnico = o.notaEstado;
            return o.estadoReal;
        }

        public static BatchSummary EvaluateBatch(
            ScenarioData cfg,
            SimMode mode,
            IReadOnlyCollection<string> activeDefenses)
        {
            var sum = new BatchSummary();
            if (cfg == null || cfg.ordenes == null) return sum;

            sum.totalOrdenes = cfg.ordenes.Count;
            foreach (var o in cfg.ordenes)
            {
                if (o == null) continue;
                sum.montoTotalUSD += o.montoUSD;

                var st = EvaluateOrder(o, cfg, mode, activeDefenses, out _);
                switch (st)
                {
                    case OrderStatus.Bloqueada:
                        sum.bloqueadas++;
                        sum.montoBloqueadoONoReenviadoUSD += o.montoUSD;
                        break;
                    case OrderStatus.Pagada:
                        sum.pagadas++;
                        sum.montoRobadoUSD += o.montoUSD;
                        break;
                    case OrderStatus.Detenida:
                        sum.detenidas++;
                        sum.montoDetenidoFandationUSD += o.montoUSD;
                        break;
                    case OrderStatus.NoReenviada:
                        sum.noReenviadas++;
                        sum.montoBloqueadoONoReenviadoUSD += o.montoUSD;
                        break;
                    case OrderStatus.Retenida:
                        sum.retenidas++;
                        sum.montoRetenidoDefensaUSD += o.montoUSD;
                        break;
                }
            }
            return sum;
        }

        static bool Contains(IReadOnlyCollection<string> set, string key)
        {
            foreach (var item in set)
                if (item == key) return true;
            return false;
        }
    }
}
