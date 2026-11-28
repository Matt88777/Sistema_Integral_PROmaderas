using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.LogicaDeNegocio
{
    // REP-HU-001: reporte de ventas por periodo (diario, semanal, mensual).
    public interface IReportesLogica
    {
        /// <summary>
        /// Genera el reporte de ventas agrupado por periodo (Escenario 2).
        /// Si <paramref name="tipoPeriodo"/> es nulo/ inválido, se usa "Mensual".
        /// Si <paramref name="fechaInicio"/>/<paramref name="fechaFin"/> son nulos,
        /// se calcula un rango por defecto según el periodo elegido.
        /// El resultado trae <c>HayDatos = false</c> cuando no existen ventas (Escenario 3).
        /// </summary>
        Task<VentasReporteResultadoDTO> GenerarReporteVentas(string? tipoPeriodo, DateTime? fechaInicio, DateTime? fechaFin);

        /// <summary>
        /// Genera el reporte de inventario con existencias actuales (Escenario 1),
        /// movimientos de entradas/salidas (Escenario 2) y el resumen de productos
        /// con bajo stock (Escenario 3).
        /// </summary>
        Task<ReporteInventarioResultadoDTO> GenerarReporteInventario();

        /// <summary>
        /// CDP-PLA-51 / PLA-52: reporte de planilla en pantalla. <paramref name="idPeriodo"/>
        /// nulo = todos los períodos. <paramref name="tipoReporte"/>: General o DeduccionesLegales.
        /// </summary>
        Task<ReportePlanillaResultadoDTO> GenerarReportePlanilla(int? idPeriodo, string? tipoReporte);

        Task<List<PlanillaPeriodoAD>> ObtenerPeriodosPlanilla();

        /// <summary>
        /// CDP-REP-10: reporte individual de planilla. Devuelve null si no se eligió empleado.
        /// Lanza ArgumentException si el empleado no existe o está inactivo.
        /// </summary>
        Task<ReporteEmpleadoResultadoDTO?> GenerarReporteEmpleado(int? idEmpleado);

        Task<List<EmpleadoAD>> ObtenerEmpleadosActivos();
    }
}
