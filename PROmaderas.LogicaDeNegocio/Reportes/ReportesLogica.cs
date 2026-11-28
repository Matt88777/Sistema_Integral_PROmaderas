using ClosedXML.Excel;
using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.Catalogos;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.Abstracciones.Models;

namespace PROmaderas.LogicaDeNegocio.Reportes
{
    // REP-HU-001: reporte de ventas por periodo (diario, semanal, mensual).
    public class ReportesLogica : IReportesLogica
    {
        private readonly IReportesRepositorio _reportesRepositorio;

        public ReportesLogica(IReportesRepositorio reportesRepositorio)
        {
            _reportesRepositorio = reportesRepositorio;
        }

        public async Task<VentasReporteResultadoDTO> GenerarReporteVentas(string? tipoPeriodo, DateTime? fechaInicio, DateTime? fechaFin)
        {
            var periodo = PeriodosReporteVentas.EsValido(tipoPeriodo) ? tipoPeriodo! : PeriodosReporteVentas.Mensual;

            var hoy = DateTime.Today;

            // Escenario 2: si el usuario no indica fechas, se usa un rango razonable
            // según el tipo de periodo elegido (últimos 30 días, últimas 12 semanas
            // o últimos 12 meses).
            var inicioPorDefecto = periodo switch
            {
                PeriodosReporteVentas.Diario => hoy.AddDays(-29),
                PeriodosReporteVentas.Semanal => hoy.AddDays(-7 * 11),
                _ => new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-11)
            };

            var inicio = (fechaInicio ?? inicioPorDefecto).Date;
            var fin = (fechaFin ?? hoy).Date;

            if (inicio > fin)
                throw new ArgumentException("La fecha de inicio no puede ser mayor a la fecha final.");

            if ((fin - inicio).TotalDays > 366)
                throw new ArgumentException("El rango de fechas no puede ser mayor a un año.");

            var periodos = await _reportesRepositorio.ObtenerVentasPorPeriodo(periodo, inicio, fin);

            return new VentasReporteResultadoDTO
            {
                TipoPeriodo = periodo,
                FechaInicio = inicio,
                FechaFin = fin,
                Periodos = periodos
            };
        }
        public async Task<ReportePlanillaResultadoDTO> GenerarReportePlanilla(int? idPeriodo, string? tipoReporte)
        {
            var tipo = TiposReportePlanilla.Normalizar(tipoReporte);
            PlanillaPeriodoAD? periodo = null;

            if (idPeriodo.HasValue)
            {
                periodo = (await _reportesRepositorio.ObtenerPeriodosPlanilla())
                    .FirstOrDefault(p => p.IdPlanillaPeriodo == idPeriodo.Value)
                    ?? throw new ArgumentException("El período de planilla seleccionado no existe.");
            }

            return new ReportePlanillaResultadoDTO
            {
                TipoReporte = tipo,
                Titulo = TiposReportePlanilla.Titulo(tipo),
                Periodo = periodo,
                Detalles = await _reportesRepositorio.ObtenerPlanillaDetalles(idPeriodo)
            };
        }

        public Task<List<PlanillaPeriodoAD>> ObtenerPeriodosPlanilla()
            => _reportesRepositorio.ObtenerPeriodosPlanilla();

        public async Task<ReporteInventarioResultadoDTO> GenerarReporteInventario()
        {
            var existencias = await _reportesRepositorio.ObtenerExistenciasInventario();
            var movimientos = await _reportesRepositorio.ObtenerMovimientosInventario();

            return new ReporteInventarioResultadoDTO
            {
                Existencias = existencias,
                Movimientos = movimientos
            };
        }
        // CDP-REP-10: reporte individual por empleado (solo empleados activos).
        public async Task<ReporteEmpleadoResultadoDTO?> GenerarReporteEmpleado(int? idEmpleado)
        {
            if (!idEmpleado.HasValue)
                return null;

            var empleado = await _reportesRepositorio.ObtenerEmpleadoPorId(idEmpleado.Value);

            if (empleado == null)
                throw new ArgumentException("El empleado seleccionado no existe.");

            if (empleado.Estado != true)
                throw new ArgumentException("Solo se puede generar el reporte de empleados activos.");

            return new ReporteEmpleadoResultadoDTO
            {
                Empleado = empleado,
                NombrePuesto = await _reportesRepositorio.ObtenerNombrePuesto(empleado.IdPuesto),
                Detalles = await _reportesRepositorio.ObtenerPlanillaDetallesPorEmpleado(idEmpleado.Value)
            };
        }

        public Task<List<EmpleadoAD>> ObtenerEmpleadosActivos()
            => _reportesRepositorio.ObtenerEmpleadosActivos();
    }
}