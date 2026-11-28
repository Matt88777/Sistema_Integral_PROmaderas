using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.UI.Models;
using PROmaderas.UI.Seguridad;
using PROmaderas.Abstracciones.Catalogos;


namespace PROmaderas.UI.Controllers
{
    [Authorize(Roles = Roles.Administrador + "," + Roles.Gerente + "," + Roles.Contador)]
    public class ReportesController : Controller
    {
        private readonly IReportesExportLogica _reportesExportLogica;
        private readonly IReportesLogica _reportesLogica;

        public ReportesController(IReportesExportLogica reportesExportLogica, IReportesLogica reportesLogica)
        {
            _reportesExportLogica = reportesExportLogica;
            _reportesLogica = reportesLogica;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> ExportarFacturasExcel()
        {
            var bytes = await _reportesExportLogica.GenerarFacturasExcel();
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Facturacion_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportarFacturasPdf()
        {
            var bytes = await _reportesExportLogica.GenerarFacturasPdf();
            return File(bytes, "application/pdf", $"Facturacion_{DateTime.Now:yyyyMMdd}.pdf");
        }

        public async Task<IActionResult> ExportarInventarioExcel()
        {
            var bytes = await _reportesExportLogica.GenerarInventarioExcel();
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Inventario_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportarInventarioPdf()
        {
            var bytes = await _reportesExportLogica.GenerarInventarioPdf();
            return File(bytes, "application/pdf", $"Inventario_{DateTime.Now:yyyyMMdd}.pdf");
        }

        // CDP-PLA-51 / PLA-52: reporte de planilla en pantalla (general o deducciones legales),
        // filtrado por período, con exportación a Excel y PDF del mismo resultado.
        public async Task<IActionResult> Planilla(int? idPeriodo, string? tipoReporte)
        {
            var modelo = new ReportePlanillaViewModel
            {
                IdPeriodo = idPeriodo,
                TipoReporte = TiposReportePlanilla.Normalizar(tipoReporte),
                Periodos = await _reportesLogica.ObtenerPeriodosPlanilla()
            };

            try
            {
                modelo.Resultado = await _reportesLogica.GenerarReportePlanilla(idPeriodo, tipoReporte);
            }
            catch (ArgumentException ex)
            {
                modelo.MensajeError = ex.Message;
            }

            return View(modelo);
        }

        public async Task<IActionResult> ExportarPlanillaExcel(int? idPeriodo, string? tipoReporte)
        {
            var bytes = await _reportesExportLogica.GenerarPlanillaExcel(idPeriodo, tipoReporte);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"{NombreArchivoPlanilla(tipoReporte)}_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportarPlanillaPdf(int? idPeriodo, string? tipoReporte)
        {
            var bytes = await _reportesExportLogica.GenerarPlanillaPdf(idPeriodo, tipoReporte);
            return File(bytes, "application/pdf", $"{NombreArchivoPlanilla(tipoReporte)}_{DateTime.Now:yyyyMMdd}.pdf");
        }

        private static string NombreArchivoPlanilla(string? tipoReporte)
            => TiposReportePlanilla.Normalizar(tipoReporte) == TiposReportePlanilla.DeduccionesLegales
                ? "DeduccionesLegales"
                : "Planilla";
        // CDP-REP-10: reporte individual de planilla por empleado activo.
        public async Task<IActionResult> Empleado(int? idEmpleado)
        {
            var modelo = new ReporteEmpleadoViewModel
            {
                IdEmpleado = idEmpleado,
                Empleados = await _reportesLogica.ObtenerEmpleadosActivos()
            };

            try
            {
                modelo.Resultado = await _reportesLogica.GenerarReporteEmpleado(idEmpleado);
            }
            catch (ArgumentException ex)
            {
                modelo.MensajeError = ex.Message;
            }

            return View(modelo);
        }

        public async Task<IActionResult> ExportarEmpleadoExcel(int idEmpleado)
        {
            try
            {
                var bytes = await _reportesExportLogica.GenerarEmpleadoExcel(idEmpleado);
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"PlanillaEmpleado_{idEmpleado}_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Empleado));
            }
        }

        public async Task<IActionResult> ExportarEmpleadoPdf(int idEmpleado)
        {
            try
            {
                var bytes = await _reportesExportLogica.GenerarEmpleadoPdf(idEmpleado);
                return File(bytes, "application/pdf",
                    $"PlanillaEmpleado_{idEmpleado}_{DateTime.Now:yyyyMMdd}.pdf");
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Empleado));
            }
        }

        public async Task<IActionResult> Ventas(string? tipoPeriodo, DateTime? fechaInicio, DateTime? fechaFin)
        {
            var modelo = new ReporteVentasViewModel
            {
                TipoPeriodo = PeriodosReporteVentas.EsValido(tipoPeriodo) ? tipoPeriodo! : PeriodosReporteVentas.Mensual,
                FechaInicio = fechaInicio,
                FechaFin = fechaFin
            };

            try
            {
                modelo.Resultado = await _reportesLogica.GenerarReporteVentas(tipoPeriodo, fechaInicio, fechaFin);
                modelo.TipoPeriodo = modelo.Resultado.TipoPeriodo;
                modelo.FechaInicio = modelo.Resultado.FechaInicio;
                modelo.FechaFin = modelo.Resultado.FechaFin;
                modelo.ConsultaRealizada = true;
            }
            catch (ArgumentException ex)
            {
                modelo.MensajeError = ex.Message;
            }

            return View(modelo);
        }

        public async Task<IActionResult> ExportarVentasExcel(string? tipoPeriodo, DateTime? fechaInicio, DateTime? fechaFin)
        {
            string periodo = PeriodosReporteVentas.EsValido(tipoPeriodo) ? tipoPeriodo! : PeriodosReporteVentas.Mensual;
            DateTime inicio = fechaInicio ?? DateTime.Today.AddMonths(-12);
            DateTime fin = fechaFin ?? DateTime.Today;
            var bytes = await _reportesExportLogica.GenerarVentasExcel(periodo, inicio, fin);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Ventas_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportarVentasPdf(string? tipoPeriodo, DateTime? fechaInicio, DateTime? fechaFin)
        {
            string periodo = PeriodosReporteVentas.EsValido(tipoPeriodo) ? tipoPeriodo! : PeriodosReporteVentas.Mensual;
            DateTime inicio = fechaInicio ?? DateTime.Today.AddMonths(-12);
            DateTime fin = fechaFin ?? DateTime.Today;
            var bytes = await _reportesExportLogica.GenerarVentasPdf(periodo, inicio, fin);
            return File(bytes, "application/pdf", $"Ventas_{DateTime.Now:yyyyMMdd}.pdf");
        }
        //Historia REP-HU-002
        public async Task<IActionResult> Inventario()
        {
            var modelo = new ReporteInventarioViewModel();

            try
            {
                modelo.Resultado = await _reportesLogica.GenerarReporteInventario();
                modelo.ConsultaRealizada = true;
            }
            catch (ArgumentException ex)
            {
                modelo.MensajeError = ex.Message;
            }

            return View(modelo);
        }

        public async Task<IActionResult> ExportarInventarioExcelAdmin()
        {
            var bytes = await _reportesExportLogica.GenerarInventarioExcelAdmin();
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Inventario_{DateTime.Now:yyyyMMdd}.xlsx");
        }

        public async Task<IActionResult> ExportarInventarioPdfAdmin()
        {
            var bytes = await _reportesExportLogica.GenerarInventarioPdfAdmin();
            return File(bytes, "application/pdf", $"Inventario_{DateTime.Now:yyyyMMdd}.pdf");
        }
    }
}