namespace PROmaderas.Abstracciones.LogicaDeNegocio
{
    public interface IReportesExportLogica
    {
        Task<byte[]> GenerarFacturasExcel();
        Task<byte[]> GenerarFacturasPdf();
        Task<byte[]> GenerarInventarioExcel();
        Task<byte[]> GenerarInventarioPdf();
        // CDP-PLA-51 / PLA-52: se exporta el mismo reporte que se ve en pantalla.
        Task<byte[]> GenerarPlanillaExcel(int? idPeriodo = null, string? tipoReporte = null);
        Task<byte[]> GenerarPlanillaPdf(int? idPeriodo = null, string? tipoReporte = null);
        Task<byte[]> GenerarVentasExcel(string tipoPeriodo, DateTime fechaInicio, DateTime fechaFin);
        Task<byte[]> GenerarVentasPdf(string tipoPeriodo, DateTime fechaInicio, DateTime fechaFin);
        Task<byte[]> GenerarInventarioExcelAdmin();
        Task<byte[]> GenerarInventarioPdfAdmin();
        // CDP-REP-10: reporte individual por empleado.
        Task<byte[]> GenerarEmpleadoExcel(int idEmpleado);
        Task<byte[]> GenerarEmpleadoPdf(int idEmpleado);
    }
}