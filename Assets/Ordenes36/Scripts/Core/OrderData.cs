using System;
using System.Globalization;
using UnityEngine;

namespace AndesSim.Ordenes36
{
    /// <summary>Estado final real de una orden SWIFT (caso adaptado al BANCO ANDINO).</summary>
    public enum OrderStatus
    {
        Bloqueada,      // detenida por el Banco Corresponsal Internacional (alerta JUPITER)
        Pagada,         // liberada y acreditada al beneficiario (ataque exitoso)
        Retenida,       // retenida por un control transaccional (modo defensa)
        Detenida,       // detenida por el banco intermediario (caso «Fandation»)
        NoReenviada     // rechazada por formato y nunca reenviada
    }

    /// <summary>Cubeta de clasificación simplificada que utiliza el jugador en RF-02.</summary>
    public enum PlayerClassification
    {
        SinClasificar,
        Bloqueada,
        Pagada,
        RetenidaODetenida
    }

    /// <summary>Fase del ciclo pedagógico de ciberseguridad (Revivir -> Analizar -> Defender).</summary>
    public enum SimPhase
    {
        Ataque,         // 1. REVIVIR: cómo sucedió el ataque en 2016
        Analisis,       // 2. ANALIZAR: vulnerabilidades técnicas aprovechadas por Lazarus
        Defensa         // 3. DEFENDER: contramedidas técnicas que detienen la orden
    }

    /// <summary>Datos de una de las 36 órdenes. Se guarda dentro de <see cref="ScenarioData"/>.</summary>
    [Serializable]
    public class OrderData
    {
        [Tooltip("Identificador único; debe coincidir con el nombre del Image Target (ej. ORD-01).")]
        public string id = "ORD-01";
        [Tooltip("Número de la orden dentro de las 36.")]
        public int numero = 1;
        public string referenciaSwift = "BAND160204001";
        public string fechaHora = "04 feb 2016 · 20:58";
        public int hora24 = 20;
        public double montoUSD = 30000000;
        public string beneficiario = "";
        public string beneficiarioRealEsperado = "";
        public string cuentaBeneficiario = "";
        public string destino = "";
        public string pais = "";
        public bool beneficiarioEnListaBlanca = false;
        public bool tieneDobleFirma = false;
        public bool tieneTypo = false;
        public bool tieneMarcadorFisico = false;
        public bool tuvoRechazoFormatoInicial = true;
        public string alertaSanciones = "";

        public OrderStatus estadoReal = OrderStatus.Pagada;
        [TextArea(2, 4)] public string notaEstado = "";

        [Header("Explicaciones técnicas de Ciberseguridad")]
        [TextArea(3, 5)] public string explicacionAtaque = "";
        [TextArea(3, 5)] public string vulnerabilidad1 = "";
        [TextArea(3, 5)] public string vulnerabilidad2 = "";
        [TextArea(3, 5)] public string vulnerabilidad3 = "";
        [TextArea(3, 5)] public string explicacionDefensa = "";
        [TextArea(2, 4)] public string detalleTypo = "";

        public string MontoFormateado => "US$ " + montoUSD.ToString("N0", CultureInfo.InvariantCulture);

        public static string EstadoTexto(OrderStatus s)
        {
            switch (s)
            {
                case OrderStatus.Bloqueada: return "BLOQUEADA";
                case OrderStatus.Pagada: return "PAGADA · ROBO";
                case OrderStatus.Retenida: return "RETENIDA OK";
                case OrderStatus.Detenida: return "DETENIDA (TYPO)";
                case OrderStatus.NoReenviada: return "NO REENVIADA";
            }
            return s.ToString().ToUpperInvariant();
        }

        public static string EstadoCorto(OrderStatus s)
        {
            switch (s)
            {
                case OrderStatus.Bloqueada: return "BLOQUEADA";
                case OrderStatus.Pagada: return "PAGADA";
                case OrderStatus.Retenida: return "RETENIDA";
                case OrderStatus.Detenida: return "DETENIDA";
                case OrderStatus.NoReenviada: return "NO REENV.";
            }
            return s.ToString().ToUpperInvariant();
        }

        public static Color EstadoColor(OrderStatus s)
        {
            switch (s)
            {
                case OrderStatus.Bloqueada: return new Color(0.220f, 0.741f, 0.973f);   // Sky #38BDF8
                case OrderStatus.Pagada: return new Color(0.937f, 0.267f, 0.267f);      // Coral #EF4444
                case OrderStatus.Retenida: return new Color(0.063f, 0.725f, 0.506f);    // Emerald #10B981
                case OrderStatus.Detenida: return new Color(0.961f, 0.620f, 0.043f);    // Amber #F59E0B
                case OrderStatus.NoReenviada: return new Color(0.392f, 0.455f, 0.545f); // Slate #64748B
            }
            return Color.white;
        }

        /// <summary>Mapea el estado real de la orden a las 3 opciones de clasificación del jugador (RF-02).</summary>
        public PlayerClassification ClasificacionEsperada()
        {
            switch (estadoReal)
            {
                case OrderStatus.Bloqueada:
                    return PlayerClassification.Bloqueada;
                case OrderStatus.Pagada:
                    return PlayerClassification.Pagada;
                case OrderStatus.Retenida:
                case OrderStatus.Detenida:
                case OrderStatus.NoReenviada:
                    return PlayerClassification.RetenidaODetenida;
                default:
                    return PlayerClassification.SinClasificar;
            }
        }
    }
}
