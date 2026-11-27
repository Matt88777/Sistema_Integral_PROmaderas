using Microsoft.EntityFrameworkCore;
using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.Models;
using PROmaderas.AccesoADatos.Auditoria;

namespace PROmaderas.AccesoADatos.Aguinaldo
{
    public class AguinaldoRepositorio : IAguinaldoRepositorio
    {
        private readonly Contexto _contexto;

        public AguinaldoRepositorio(Contexto contexto)
        {
            _contexto = contexto;
        }

        public async Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(DateTime desde, DateTime hasta)
        {
            return await _contexto.PlanillaDetallesFinancieros
                .AsNoTracking()
                .Include(d => d.Periodo)
                .Where(d => d.Periodo != null && d.Periodo.FechaInicio >= desde && d.Periodo.FechaInicio < hasta)
                .ToListAsync();
        }

        public async Task<List<EmpleadoAD>> ObtenerEmpleados()
        {
            return await _contexto.Empleados.AsNoTracking().ToListAsync();
        }

        // CDP-PLA-39: los cálculos guardados viven en BitacoraAuditoria (sin tabla nueva).
        // Se toma el último registro de cada empleado para el año pedido.
        public async Task<List<AguinaldoCalculoAD>> ObtenerGuardados(int anio)
        {
            var registros = await _contexto.Bitacoras
                .AsNoTracking()
                .Where(b => b.TablaAfectada == LectorBitacora.TablaAguinaldo)
                .OrderByDescending(b => b.IdBitacora)
                .Select(b => b.ValorNuevo)
                .ToListAsync();

            return registros
                .Select(LectorBitacora.LeerDatos<AguinaldoCalculoAD>)
                .Where(c => c != null && c.Anio == anio)
                .GroupBy(c => c!.IdEmpleado)
                .Select(g => g.First()!)
                .ToList();
        }

        public async Task GuardarCalculo(AguinaldoCalculoAD calculo)
        {
            var auditoria = new ContextoAuditoria
            {
                Email = calculo.UsuarioResponsable,
                Accion = "Guardar aguinaldo"
            };

            _contexto.Bitacoras.Add(ConstructorBitacora.Construir(
                LectorBitacora.TablaAguinaldo,
                calculo.IdEmpleado,
                auditoria,
                new { },
                calculo));

            await _contexto.SaveChangesAsync();
        }
    }
}
