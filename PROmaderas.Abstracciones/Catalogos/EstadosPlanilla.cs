namespace PROmaderas.Abstracciones.Catalogos
{
    /// <summary>
    /// CDP-PLA-27: estados del período de planilla y el flujo permitido entre ellos.
    /// Borrador → Revisada → Aprobada → Pagada. Se permite devolver un paso hacia atrás
    /// (para corregir) mientras la planilla no esté Pagada. Pagada es final.
    /// </summary>
    public static class EstadosPlanilla
    {
        public const string Borrador = "Borrador";
        public const string Revisada = "Revisada";
        public const string Aprobada = "Aprobada";
        public const string Pagada = "Pagada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Borrador, Revisada, Aprobada, Pagada };

        private static readonly Dictionary<string, string[]> Transiciones = new()
        {
            [Borrador] = new[] { Revisada },
            [Revisada] = new[] { Aprobada, Borrador },
            [Aprobada] = new[] { Pagada, Revisada },
            [Pagada] = Array.Empty<string>()
        };

        public static IReadOnlyList<string> SiguientesPermitidos(string? estadoActual)
            => estadoActual != null && Transiciones.TryGetValue(estadoActual, out var siguientes)
                ? siguientes
                : Array.Empty<string>();

        public static bool TransicionPermitida(string? desde, string hacia)
            => SiguientesPermitidos(desde).Contains(hacia);
    }
}
