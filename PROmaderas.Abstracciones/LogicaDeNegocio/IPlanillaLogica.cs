using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.LogicaDeNegocio
{
    public interface IPlanillaLogica
    {
        Task<List<PlanillaPeriodoAD>> ObtenerPeriodos();
        Task<PlanillaPeriodoAD?> ObtenerPeriodoPorId(int id);
        Task<PlanillaPeriodoAD> CrearPeriodo(PlanillaPeriodoAD periodo);
        Task CambiarEstadoPeriodo(int id, string nuevoEstado, ContextoAuditoria auditoria);
        Task EliminarPeriodo(int id);

        Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(int idPeriodo);
        Task RegistrarHoras(PlanillaDetalleFormVM vm, ContextoAuditoria auditoria);
        // CDP-PLA-4: las horas extra se reciben separadas por jornada.
        Task ActualizarHoras(int idDetalle, decimal salarioMensual, decimal horasOrdinarias,
            decimal horasExtraDiurnas, decimal horasExtraNocturnas, decimal horasExtraMixtas,
            ContextoAuditoria auditoria);
        Task EliminarDetalle(int idDetalle);

        Task<List<EmpleadoAD>> ObtenerEmpleadosActivos();

        // CDP-PLA-14: topes de horas según el tipo de período (para validar y para la vista).
        Task<(decimal maxOrdinarias, decimal maxExtra)> ObtenerTopesHoras(PlanillaPeriodoAD periodo);
    }
}