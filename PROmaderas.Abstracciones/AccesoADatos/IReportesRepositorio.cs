using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.AccesoADatos
{
    public interface IReportesRepositorio
    {
        Task<List<FacturacionAD>> ObtenerFacturas();
        Task<List<ProductoAD>> ObtenerProductos();
        Task<List<PlanillaDetalleFinancieroAD>> ObtenerPlanillaDetalles();
        // CDP-PLA-51 / PLA-52: reporte de planilla filtrado por período.
        Task<List<PlanillaDetalleFinancieroAD>> ObtenerPlanillaDetalles(int? idPeriodo);
        Task<List<PlanillaPeriodoAD>> ObtenerPeriodosPlanilla();
        Task<List<InventarioExistenciaDTO>> ObtenerExistenciasInventario();
        Task<List<InventarioMovimientoDTO>> ObtenerMovimientosInventario();
        Task<List<VentaPeriodoDTO>> ObtenerVentasPorPeriodo(string tipoPeriodo, DateTime fechaInicio, DateTime fechaFin);
        // CDP-REP-10: reporte individual por empleado.
        Task<List<EmpleadoAD>> ObtenerEmpleadosActivos();
        Task<EmpleadoAD?> ObtenerEmpleadoPorId(int idEmpleado);
        Task<string?> ObtenerNombrePuesto(int idPuesto);
        Task<List<PlanillaDetalleFinancieroAD>> ObtenerPlanillaDetallesPorEmpleado(int idEmpleado);
    }
}