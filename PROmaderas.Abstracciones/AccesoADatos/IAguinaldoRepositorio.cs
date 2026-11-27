using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.AccesoADatos
{
    public interface IAguinaldoRepositorio
    {
        Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(DateTime desde, DateTime hasta);
        Task<List<EmpleadoAD>> ObtenerEmpleados();

        // CDP-PLA-39: cálculos guardados.
        Task<List<AguinaldoCalculoAD>> ObtenerGuardados(int anio);
        Task GuardarCalculo(AguinaldoCalculoAD calculo);
    }
}
