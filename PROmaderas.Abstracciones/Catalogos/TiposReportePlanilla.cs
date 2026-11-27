namespace PROmaderas.Abstracciones.Catalogos
{
    /// <summary>Tipos del reporte de planilla (PLA-HU-021).</summary>
    public static class TiposReportePlanilla
    {
        // Desglose completo por empleado: bruto, deducciones y neto.
        public const string General = "General";

        // CDP-PLA-51: CCSS e impuesto de renta por empleado.
        public const string DeduccionesLegales = "DeduccionesLegales";

        public static string Normalizar(string? tipo)
            => tipo == DeduccionesLegales ? DeduccionesLegales : General;

        public static string Titulo(string? tipo)
            => Normalizar(tipo) == DeduccionesLegales ? "Deducciones legales" : "Planilla general";
    }
}
