using PROmaderas.Abstracciones.Models;

namespace PROmaderas.UI.Models
{
    // CDP-PLA-51 / PLA-52: pantalla del reporte de planilla.
    public class ReportePlanillaViewModel
    {
        public int? IdPeriodo { get; set; }
        public string TipoReporte { get; set; } = string.Empty;
        public List<PlanillaPeriodoAD> Periodos { get; set; } = new();
        public ReportePlanillaResultadoDTO? Resultado { get; set; }
        public string? MensajeError { get; set; }
    }
}
