using System.Collections.Generic;
using UnityEngine;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Textos, fechas y cifras del escenario 4 «Las 36 órdenes» (contrato común ANDES-SIM).
    /// Contiene el lote completo de las 36 órdenes (US$ 951,000,000), usando únicamente
    /// entidades ficticias: BANCO ANDINO, Banco Corresponsal Internacional y Banco Pacífico Insular.
    /// </summary>
    [CreateAssetMenu(fileName = "ScenarioData_Ordenes36", menuName = "ANDES-SIM/Scenario Data")]
    public class ScenarioData : ScriptableObject
    {
        public int numeroEscenario = 4;
        public string titulo = "Las 36 órdenes";
        public string fecha = "4 y 5 feb 2016";
        [TextArea(3, 6)]
        public string historia =
            "Las 36 órdenes viajan al Banco Corresponsal Internacional. Treinta y cinco son rechazadas por formato " +
            "y reenviadas corregidas esa noche (una nunca se reenvía). Al final se bloquean 30 y pasan 5: " +
            "cuatro a Manila (Banco Pacífico Insular, US$ 81M) y una, por US$ 20M, a «SHALIKA FANDATION».";

        public int totalOrdenes = 36;
        public double montoTotalUSD = 951000000;

        [Header("Umbrales de Seguridad (Motor de Reglas)")]
        public double limiteMontoMaximoUSD = 5000000;
        public int horaInicioLaboral = 8;
        public int horaFinLaboral = 18;

        [Tooltip("Lista completa de las 36 órdenes (ORD-01 a ORD-08 tienen marcador físico impreso).")]
        public List<OrderData> ordenes = new List<OrderData>();

        public OrderData GetOrder(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var o in ordenes)
                if (o != null && o.id == id) return o;
            return null;
        }

        public List<OrderData> GetMarkerOrders()
        {
            var list = new List<OrderData>();
            foreach (var o in ordenes)
                if (o != null && o.tieneMarcadorFisico) list.Add(o);
            return list;
        }

        /// <summary>
        /// Puebla el lote completo de 36 órdenes verificadas para Escenario 4:
        /// - 4 Pagadas (Manila, Banco Pacífico Insular): US$ 81,000,000 (ORD-01..04)
        /// - 1 Detenida («SHALIKA FANDATION», Sri Lanka): US$ 20,000,000 (ORD-05)
        /// - 1 No Reenviada (formato incompleto): US$ 15,000,000 (ORD-08)
        /// - 30 Bloqueadas (alerta «JUPITER»): US$ 835,000,000 (ORD-06, ORD-07, ORD-09..36)
        /// Total exacto = 36 órdenes · US$ 951,000,000.
        /// </summary>
        public void PopulateDefault36Orders()
        {
            ordenes.Clear();
            limiteMontoMaximoUSD = 5000000;
            horaInicioLaboral = 8;
            horaFinLaboral = 18;
            totalOrdenes = 36;
            montoTotalUSD = 951000000;

            // ORD-01..04: 4 órdenes pagadas a Manila -> Banco Pacífico Insular (US$ 81M)
            ordenes.Add(MakeOrder(1, "BAND160204001", "04 feb 2016 · 20:58", 20, 30000000,
                "R. VILLANUEVA", "PROVEEDOR REGISTRADO BANCO ANDINO", "1180-0042-7731",
                "Banco Pacífico Insular · Ag. Las Palmeras", "Makati, Manila",
                OrderStatus.Pagada, true, true, false, "",
                "ATAQUE 2016: Liberada y pagada en Manila (US$ 30M).\nSin doble firma ni límite nocturno."));

            ordenes.Add(MakeOrder(2, "BAND160204002", "04 feb 2016 · 21:14", 21, 25000000,
                "M. SANTOS", "PROVEEDOR REGISTRADO BANCO ANDINO", "1180-0042-8104",
                "Banco Pacífico Insular · Ag. Las Palmeras", "Makati, Manila",
                OrderStatus.Pagada, true, true, false, "",
                "ATAQUE 2016: Pagada en Manila (US$ 25M).\nCuenta dormida abierta 9 meses antes."));

            ordenes.Add(MakeOrder(3, "BAND160204003", "04 feb 2016 · 21:31", 21, 14000000,
                "K. DELGADO", "CONSORCIO INFRAESTRUCTURA SUR", "1180-0042-9021",
                "Banco Pacífico Insular · Ag. Las Palmeras", "Makati, Manila",
                OrderStatus.Pagada, true, true, false, "",
                "ATAQUE 2016: Pagada en Manila (US$ 14M).\nReenviada corregida sin validación KYC."));

            ordenes.Add(MakeOrder(4, "BAND160204004", "04 feb 2016 · 21:49", 21, 12000000,
                "A. QUISPE", "CONSORCIO INFRAESTRUCTURA SUR", "1180-0042-9455",
                "Banco Pacífico Insular · Ag. Las Palmeras", "Makati, Manila",
                OrderStatus.Pagada, true, true, false, "",
                "ATAQUE 2016: Cuarta orden pagada en Manila (US$ 12M).\nCompleta US$ 81M acreditados al fraude."));

            // ORD-05: 1 orden detenida por el banco intermediario («SHALIKA FANDATION», US$ 20M)
            var ord05 = MakeOrder(5, "BAND160204005", "04 feb 2016 · 22:05", 22, 20000000,
                "SHALIKA FANDATION", "SHALIKA FOUNDATION", "3091-7720-0194",
                "Banco Ceilán Insular · Intermediario", "Colombo, Sri Lanka",
                OrderStatus.Detenida, true, true, true, "",
                "DETENIDA POR TYPO («FANDATION»): La analista Nadia Perera\ndetectó el error en :59: y salvó US$ 20M.");
            ord05.detalleTypo =
                "Campo :59: dice 'SHALIKA FANDATION' en lugar de 'SHALIKA FOUNDATION' (distancia Levenshtein = 2).\n" +
                "Sumado a un monto inusual (US$ 20M) para una ONG local, disparó revisión manual y detuvo el pago.";
            ordenes.Add(ord05);

            // ORD-06 y ORD-07: bloqueadas con marcador físico por alerta «JUPITER»
            ordenes.Add(MakeOrder(6, "BAND160204006", "04 feb 2016 · 22:18", 22, 28000000,
                "P. NAVARRO", "PROVEEDOR REGISTRADO BANCO ANDINO", "1180-0043-1120",
                "Calle Jupiter · Banco Pacífico Insular", "Makati, Manila",
                OrderStatus.Bloqueada, true, true, false, "JUPITER",
                "BLOQUEADA EN CORRESPONSAL NY: La palabra «Jupiter» en :57A:\nactivó el filtro de sanciones internacionales."));

            ordenes.Add(MakeOrder(7, "BAND160204007", "04 feb 2016 · 22:42", 22, 32000000,
                "E. RAMOS", "PROVEEDOR REGISTRADO BANCO ANDINO", "1180-0043-4418",
                "Calle Jupiter · Banco Pacífico Insular", "Makati, Manila",
                OrderStatus.Bloqueada, true, true, false, "JUPITER",
                "BLOQUEADA EN CORRESPONSAL NY: Retenida tras reenvío\ncorregido por coincidencia «JUPITER»."));

            // ORD-08: 1 orden rechazada por formato y nunca reenviada (US$ 15M)
            ordenes.Add(MakeOrder(8, "BAND160205008", "05 feb 2016 · 01:15", 1, 15000000,
                "D. CORTEZ", "PROVEEDOR REGISTRADO BANCO ANDINO", "1180-0043-5501",
                "Ag. Las Palmeras (campo :57A: incompleto)", "Makati, Manila",
                OrderStatus.NoReenviada, true, false, false, "FORMATO",
                "NO REENVIADA: Rechazada por formato SWIFT MT103 inválido\ny nunca reenviada esa madrugada."));

            // ORD-09..36: 28 órdenes bloqueadas restantes sumando US$ 775,000,000
            // 19 x $28M ($532M) + 9 x $27M ($243M) = $775M -> Total 30 Bloqueadas = $835M -> Gran Total = $951M
            string[] nombresFicticios = {
                "L. PAREDES", "V. SALAZAR", "J. MONTES", "F. CORNEJO",
                "S. VALVERDE", "G. ESPINOZA", "N. HERRERA", "T. MENDEZ",
                "C. CARDENAS", "B. LOZANO", "H. FUENTES", "I. ROMERO",
                "O. CABRERA", "U. CHAVEZ", "W. ZAMORA", "Y. BENITEZ",
                "D. PALACIOS", "E. VARGAS", "R. CARRASCO", "M. AGUILAR",
                "A. CONTRERAS", "K. SOLIS", "P. BAUTISTA", "J. MIRANDA",
                "L. GALVEZ", "S. ORTIZ", "V. TORRES", "F. QUINTANA"
            };

            for (int idx = 0; idx < 28; idx++)
            {
                int num = 9 + idx;
                double monto = idx < 19 ? 28000000 : 27000000;
                int hora = idx < 14 ? 23 : (idx < 22 ? 0 : 2);
                string fecha = idx < 14 ? $"04 feb 2016 · 23:{10 + idx:00}" : $"05 feb 2016 · {hora:00}:{(10 + idx) % 60:00}";
                ordenes.Add(MakeOrder(
                    num,
                    $"BAND16020{(idx < 14 ? 4 : 5)}{num:000}",
                    fecha,
                    hora,
                    monto,
                    nombresFicticios[idx],
                    "PROVEEDOR REGISTRADO BANCO ANDINO",
                    $"1180-0044-{1000 + num * 17:0000}",
                    "Calle Jupiter · Banco Pacífico Insular",
                    "Makati, Manila",
                    OrderStatus.Bloqueada,
                    false,
                    true,
                    false,
                    "JUPITER",
                    "BLOQUEADA EN CORRESPONSAL NY: Congelada por alerta de sanciones «JUPITER»."
                ));
            }
        }

        static OrderData MakeOrder(
            int num, string refSwift, string fechaHora, int hora24, double monto,
            string benef, string benefEsperado, string cuenta, string destino, string pais,
            OrderStatus estado, bool marcadorFisico, bool reenviada, bool typo, string alerta, string nota)
        {
            return new OrderData
            {
                id = $"ORD-{num:00}",
                numero = num,
                referenciaSwift = refSwift,
                fechaHora = fechaHora,
                hora24 = hora24,
                montoUSD = monto,
                beneficiario = benef,
                beneficiarioRealEsperado = benefEsperado,
                cuentaBeneficiario = cuenta,
                destino = destino,
                pais = pais,
                beneficiarioEnListaBlanca = false,
                tieneDobleFirma = false,
                tieneTypo = typo,
                tieneMarcadorFisico = marcadorFisico,
                tuvoRechazoFormatoInicial = reenviada,
                alertaSanciones = alerta,
                estadoReal = estado,
                notaEstado = nota,
                vulnerabilidad1 = "Campo :32A: sin límite por monto (> US$ 5M) ni corte nocturno (08–18 h).",
                vulnerabilidad2 = "Aprobada con 1 sola credencial de Operador 1 (sin control Maker-Checker / 4 ojos).",
                vulnerabilidad3 = "Campo :59: hacia beneficiario nuevo sin lista blanca KYC ni validación léxica."
            };
        }
    }
}
