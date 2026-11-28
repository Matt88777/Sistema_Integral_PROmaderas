using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PROmaderas.Abstracciones.Models
{
    // CDP-REP-10: reporte individual de planilla de un empleado activo.
    public class ReporteEmpleadoResultadoDTO
    {
        public EmpleadoAD Empleado { get; set; } = null!;
        public string? NombrePuesto { get; set; }
        public List<PlanillaDetalleFinancieroAD> Detalles { get; set; } = new();

        public bool HayDatos => Detalles.Count > 0;

        // El repositorio de empleados rellena los apellidos vacíos con "General":
        // no se muestran en el nombre del reporte.
        public string NombreCompleto => string.Join(" ",
            new[] { Empleado.Nombre, Empleado.PrimerApellido, Empleado.SegundoApellido }
                .Where(s => !string.IsNullOrWhiteSpace(s) && s != "General"));

        public decimal TotalMontoHorasExtra => Detalles.Sum(d => d.MontoHorasExtra);
        public decimal TotalBruto => Detalles.Sum(d => d.SalarioBruto);
        public decimal TotalCCSS => Detalles.Sum(d => d.DeduccionCCSS);
        public decimal TotalRenta => Detalles.Sum(d => d.DeduccionRenta);
        public decimal TotalDeduccionesInternas => Detalles.Sum(d => d.DeduccionesInternas);
        public decimal TotalDeducciones => Detalles.Sum(d => d.TotalDeducciones);
        public decimal TotalNeto => Detalles.Sum(d => d.SalarioNeto);
    }
}
