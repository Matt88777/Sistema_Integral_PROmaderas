using PROmaderas.Abstracciones.Models;

namespace PROmaderas.Abstracciones.LogicaDeNegocio
{
    public interface IAguinaldoLogica
    {
        Task<List<AguinaldoResultadoAD>> CalcularPorAnio(int anio);

        // CDP-PLA-38: detalle mes a mes de un empleado.
        Task<AguinaldoResultadoAD?> CalcularEmpleado(int idEmpleado, int anio);

        // CDP-PLA-39: guarda el cálculo solo si el historial del período está completo.
        Task GuardarCalculo(int idEmpleado, int anio, string? usuario);
    }
}
