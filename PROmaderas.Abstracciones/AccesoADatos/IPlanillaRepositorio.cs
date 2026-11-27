using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.AccesoADatos
{
    public interface IPlanillaRepositorio
    {
        Task<List<PlanillaPeriodoAD>> ObtenerPeriodos();
        Task<PlanillaPeriodoAD?> ObtenerPeriodoPorId(int id);
        Task<PlanillaPeriodoAD> CrearPeriodo(PlanillaPeriodoAD periodo);
        Task CambiarEstadoPeriodo(int id, string nuevoEstado, ContextoAuditoria auditoria);
        Task EliminarPeriodo(int id);

        Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(int idPeriodo);
        // El ContextoAuditoria se usa para guardar en la bitácora el desglose de horas extra
        // por jornada (CDP-PLA-4), que no tiene columna en PlanillaDetalle.
        Task<PlanillaDetalleFinancieroAD> AgregarDetalle(PlanillaDetalleFinancieroAD detalle, ContextoAuditoria auditoria);
        Task<PlanillaDetalleFinancieroAD?> ObtenerDetallePorId(int idDetalle);
        Task ActualizarDetalle(PlanillaDetalleFinancieroAD detalle, ContextoAuditoria auditoria);
        Task EliminarDetalle(int idDetalle);

        Task<List<EmpleadoAD>> ObtenerEmpleadosActivos();
        Task<EmpleadoAD?> ObtenerEmpleadoPorId(int idEmpleado);

        // CDP-PLA-9: período del mismo tipo cuyas fechas se traslapan con las indicadas.
        Task<PlanillaPeriodoAD?> BuscarPeriodoTraslapado(string tipoPeriodo, DateTime fechaInicio, DateTime fechaFin);

        // CDP-PLA-15: ¿el empleado ya tiene horas registradas en el período?
        Task<bool> ExisteDetalle(int idPeriodo, int idEmpleado);
        Task<List<EmpleadoDeduccionAD>> ObtenerDeduccionesActivasDeEmpleado(int idEmpleado);
    }
}