namespace PROmaderas.Abstracciones.Models
{
    /// <summary>CDP-PLA-51 / PLA-52: reporte de planilla en pantalla y para exportar.</summary>
    public class ReportePlanillaResultadoDTO
    {
        public string TipoReporte { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public PlanillaPeriodoAD? Periodo { get; set; }
        public List<PlanillaDetalleFinancieroAD> Detalles { get; set; } = new();

        public bool HayDatos => Detalles.Count > 0;

        public decimal TotalBruto => Detalles.Sum(d => d.SalarioBruto);
        public decimal TotalCCSS => Detalles.Sum(d => d.DeduccionCCSS);
        public decimal TotalRenta => Detalles.Sum(d => d.DeduccionRenta);
        public decimal TotalDeduccionesLegales => TotalCCSS + TotalRenta;
        public decimal TotalDeduccionesInternas => Detalles.Sum(d => d.DeduccionesInternas);
        public decimal TotalDeducciones => Detalles.Sum(d => d.TotalDeducciones);
        public decimal TotalNeto => Detalles.Sum(d => d.SalarioNeto);

        public string DescripcionPeriodo => Periodo == null
            ? "Todos los períodos"
            : $"{Periodo.TipoPeriodo} {Periodo.FechaInicio:dd/MM/yyyy} - {Periodo.FechaFin:dd/MM/yyyy} ({Periodo.Estado})";
    }
}
