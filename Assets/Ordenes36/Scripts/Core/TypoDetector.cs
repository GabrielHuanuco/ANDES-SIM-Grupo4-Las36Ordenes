using System;

namespace AndesSim.Ordenes36
{
    /// <summary>
    /// Validador léxico de beneficiarios SWIFT (:59:).
    /// Implementa distancia de Levenshtein contra una lista blanca KYC para detectar
    /// errores tipográficos como «SHALIKA FANDATION» frente a «SHALIKA FOUNDATION» (RF-03).
    /// </summary>
    public static class TypoDetector
    {
        public static readonly string[] DefaultWhitelist =
        {
            "SHALIKA FOUNDATION",
            "PROVEEDOR REGISTRADO BANCO ANDINO",
            "CONSORCIO INFRAESTRUCTURA SUR",
            "SERVICIOS LOGISTICOS GLOBALES SA"
        };

        public struct TypoAnalysis
        {
            public bool hasAnomaly;
            public bool isCloseTypo;
            public string inputBeneficiary;
            public string closestMatch;
            public int distance;
            public string highlightedDiff;
            public string explanation;
        }

        public static int ComputeLevenshtein(string a, string b)
        {
            a = (a ?? string.Empty).Trim().ToUpperInvariant();
            b = (b ?? string.Empty).Trim().ToUpperInvariant();

            if (a.Length == 0) return b.Length;
            if (b.Length == 0) return a.Length;

            int[,] dp = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) dp[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) dp[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    int del = dp[i - 1, j] + 1;
                    int ins = dp[i, j - 1] + 1;
                    int sub = dp[i - 1, j - 1] + cost;
                    dp[i, j] = Math.Min(Math.Min(del, ins), sub);
                }
            }
            return dp[a.Length, b.Length];
        }

        public static TypoAnalysis AnalyzeBeneficiary(string beneficiary, string expectedOverride = null, string[] whitelist = null)
        {
            var list = whitelist ?? DefaultWhitelist;
            string clean = (beneficiary ?? string.Empty).Trim().ToUpperInvariant();

            string best = expectedOverride;
            int bestDist = string.IsNullOrEmpty(best) ? int.MaxValue : ComputeLevenshtein(clean, best);

            foreach (var candidate in list)
            {
                int d = ComputeLevenshtein(clean, candidate);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = candidate;
                }
            }

            bool exactWhitelist = bestDist == 0;
            bool closeTypo = bestDist > 0 && bestDist <= 3;

            string highlighted = BuildRichTextHighlight(clean, best ?? string.Empty);
            string expl;
            if (closeTypo)
            {
                expl = $"Typo detectado (Levenshtein = {bestDist}): «{clean}» vs «{best}».\n" +
                       "Nadia Perera (y Defensa automática) detuvieron estos US$ 20M al notar la falta ortográfica.";
            }
            else if (!exactWhitelist)
            {
                expl = $"Beneficiario «{clean}» fuera de lista blanca KYC (distancia = {bestDist}).";
            }
            else
            {
                expl = $"Beneficiario «{clean}» autorizado en lista KYC.";
            }

            return new TypoAnalysis
            {
                hasAnomaly = !exactWhitelist,
                isCloseTypo = closeTypo,
                inputBeneficiary = clean,
                closestMatch = best ?? string.Empty,
                distance = bestDist,
                highlightedDiff = highlighted,
                explanation = expl
            };
        }

        static string BuildRichTextHighlight(string input, string expected)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            if (string.IsNullOrEmpty(expected)) return $"<color=#EF4444>{input}</color>";

            // Resalta diferencias simples caracter a caracter manteniendo lectura clara en TMP
            var sb = new System.Text.StringBuilder();
            int len = input.Length;
            for (int i = 0; i < len; i++)
            {
                char ch = input[i];
                bool matches = i < expected.Length && ch == expected[i];
                if (!matches && input.Contains("FANDATION") && i >= 8 && i <= 15)
                {
                    if (ch == 'A' && i == 9)
                        sb.Append("<color=#EF4444><u><b>A</b></u></color>");
                    else
                        sb.Append(ch);
                }
                else if (matches)
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append($"<color=#F59E0B><b>{ch}</b></color>");
                }
            }
            return sb.ToString();
        }
    }
}
