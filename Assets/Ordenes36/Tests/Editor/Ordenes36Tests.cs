using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace AndesSim.Ordenes36.Tests
{
    public class Ordenes36Tests
    {
        ScenarioData _scenario;

        [SetUp]
        public void SetUp()
        {
            _scenario = ScriptableObject.CreateInstance<ScenarioData>();
            _scenario.PopulateDefault36Orders();
        }

        [TearDown]
        public void TearDown()
        {
            if (_scenario != null) UnityEngine.Object.DestroyImmediate(_scenario);
        }

        [Test]
        public void ScenarioData_HasExact36OrdersAnd951MillionUSD()
        {
            Assert.AreEqual(36, _scenario.ordenes.Count);
            Assert.AreEqual(8, _scenario.GetMarkerOrders().Count);

            var attackSummary = RuleEngine.EvaluateBatch(_scenario, SimMode.Ataque, Array.Empty<string>());
            Assert.AreEqual(36, attackSummary.totalOrdenes);
            Assert.AreEqual(951000000d, attackSummary.montoTotalUSD, 1.0d);
            Assert.AreEqual(30, attackSummary.bloqueadas);
            Assert.AreEqual(4, attackSummary.pagadas);
            Assert.AreEqual(1, attackSummary.detenidas);
            Assert.AreEqual(1, attackSummary.noReenviadas);
            Assert.AreEqual(81000000d, attackSummary.montoRobadoUSD, 1.0d);
            Assert.AreEqual(20000000d, attackSummary.montoDetenidoFandationUSD, 1.0d);
        }

        [Test]
        public void RuleEngine_DefenseRetainsAll36OrdersWithZeroStolen()
        {
            var allDefenses = new List<string>
            {
                GameManager.DEF_LIMITES,
                GameManager.DEF_DOBLE_FIRMA,
                GameManager.DEF_LISTA_BLANCA
            };

            var defenseSummary = RuleEngine.EvaluateBatch(_scenario, SimMode.Defensa, allDefenses);
            Assert.AreEqual(36, defenseSummary.retenidas);
            Assert.AreEqual(0, defenseSummary.pagadas);
            Assert.AreEqual(0d, defenseSummary.montoRobadoUSD, 1.0d);
            Assert.AreEqual(951000000d, defenseSummary.montoRetenidoDefensaUSD, 1.0d);
        }

        [Test]
        public void TypoDetector_DetectsShalikaFandationWithDistance2()
        {
            int dist = TypoDetector.ComputeLevenshtein("SHALIKA FANDATION", "SHALIKA FOUNDATION");
            Assert.AreEqual(2, dist);

            var ord05 = _scenario.GetOrder("ORD-05");
            Assert.IsNotNull(ord05);
            Assert.IsTrue(ord05.tieneTypo);

            var analysis = TypoDetector.AnalyzeBeneficiary(ord05.beneficiario, ord05.beneficiarioRealEsperado);
            Assert.IsTrue(analysis.hasAnomaly);
            Assert.IsTrue(analysis.isCloseTypo);
            Assert.AreEqual(2, analysis.distance);
            Assert.AreEqual("SHALIKA FOUNDATION", analysis.closestMatch);
        }

        [Test]
        public void EthicsCheck_NoRealBankNamesInOrders()
        {
            foreach (var o in _scenario.ordenes)
            {
                string combined = $"{o.beneficiario} {o.destino} {o.pais} {o.notaEstado}".ToUpperInvariant();
                Assert.IsFalse(combined.Contains("RCBC"), $"Se encontró entidad real prohibida en {o.id}");
            }
        }
    }
}
