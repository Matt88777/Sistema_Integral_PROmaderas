namespace PROmaderas.Abstracciones.Catalogos
{
    /// <summary>
    /// Tipos de período de planilla y sus reglas de tamaño.
    ///
    /// DiasComerciales: días que paga el período en el mes comercial de 30 días que usa el
    /// cálculo (HorasMes = 240 = 8 h x 30). Sirve para el tope de horas ordinarias.
    /// DiasMinimos / DiasMaximos: largo permitido del rango de fechas (CDP-PLA-9).
    /// </summary>
    public static class TiposPeriodoPlanilla
    {
        public const string Semanal = "Semanal";
        public const string Quincenal = "Quincenal";
        public const string Mensual = "Mensual";

        public static readonly IReadOnlyList<string> Todos = new[] { Semanal, Quincenal, Mensual };

        public static bool EsValido(string? tipo) => tipo != null && Todos.Contains(tipo);

        public static int DiasComerciales(string? tipo) => tipo switch
        {
            Semanal => 7,
            Quincenal => 15,
            _ => 30
        };

        public static (int minimo, int maximo) RangoDias(string? tipo) => tipo switch
        {
            Semanal => (7, 7),
            Quincenal => (13, 16),
            _ => (28, 31)
        };
    }
}
