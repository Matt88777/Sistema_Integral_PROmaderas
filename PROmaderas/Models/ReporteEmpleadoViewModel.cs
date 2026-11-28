using PROmaderas.Abstracciones.Models;

namespace PROmaderas.UI.Models
{
    // CDP-REP-10: pantalla del reporte individual por empleado.
    public class ReporteEmpleadoViewModel
    {
        public int? IdEmpleado { get; set; }
        public List<EmpleadoAD> Empleados { get; set; } = new();
        public ReporteEmpleadoResultadoDTO? Resultado { get; set; }
        public string? MensajeError { get; set; }
    }
}
