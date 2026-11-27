using Microsoft.EntityFrameworkCore;
using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.Models;
using PROmaderas.AccesoADatos.Auditoria;

namespace PROmaderas.AccesoADatos.Planilla
{
    public class PlanillaRepositorio : IPlanillaRepositorio
    {
        private readonly Contexto _contexto;

        public PlanillaRepositorio(Contexto contexto)
        {
            _contexto = contexto;
        }

        public async Task<List<PlanillaPeriodoAD>> ObtenerPeriodos()
            => await _contexto.PlanillaPeriodos
                .Include(p => p.Detalles)
                .OrderByDescending(p => p.FechaInicio)
                .ToListAsync();

        private async Task<T> ConDesglose<T>(T resultado, IEnumerable<PlanillaDetalleFinancieroAD>? detalles)
        {
            if (detalles != null)
                await LectorBitacora.CargarDesgloseHorasExtra(_contexto, detalles);
            return resultado;
        }

        // Se incluye el Empleado de cada detalle: antes la vista dependía de que los empleados
        // ya estuvieran cargados en el contexto, y los inactivos salían como "N/D".
        public async Task<PlanillaPeriodoAD?> ObtenerPeriodoPorId(int id)
        {
            var periodo = await _contexto.PlanillaPeriodos
                .Include(p => p.Detalles!)
                    .ThenInclude(d => d.Empleado)
                .FirstOrDefaultAsync(p => p.IdPlanillaPeriodo == id);

            return await ConDesglose(periodo, periodo?.Detalles);
        }

        public async Task<PlanillaPeriodoAD?> BuscarPeriodoTraslapado(
            string tipoPeriodo, DateTime fechaInicio, DateTime fechaFin)
        {
            var inicio = fechaInicio.Date;
            var fin = fechaFin.Date;

            return await _contexto.PlanillaPeriodos
                .AsNoTracking()
                .Where(p => p.TipoPeriodo == tipoPeriodo
                            && p.FechaInicio <= fin
                            && p.FechaFin >= inicio)
                .OrderBy(p => p.FechaInicio)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ExisteDetalle(int idPeriodo, int idEmpleado)
            => await _contexto.PlanillaDetallesFinancieros
                .AnyAsync(d => d.IdPlanillaPeriodo == idPeriodo && d.IdEmpleado == idEmpleado);

        public async Task<EmpleadoAD?> ObtenerEmpleadoPorId(int idEmpleado)
            => await _contexto.Empleados
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.IdEmpleado == idEmpleado);

        public async Task<PlanillaPeriodoAD> CrearPeriodo(PlanillaPeriodoAD periodo)
        {
            periodo.FechaCreacion = DateTime.Now;
            _contexto.PlanillaPeriodos.Add(periodo);
            await _contexto.SaveChangesAsync();
            return periodo;
        }

        public async Task CambiarEstadoPeriodo(int id, string nuevoEstado, ContextoAuditoria auditoria)
        {
            var periodo = await _contexto.PlanillaPeriodos
                .FirstOrDefaultAsync(p => p.IdPlanillaPeriodo == id)
                ?? throw new ArgumentException("Período no encontrado.");

            var estadoAnterior = periodo.Estado;
            periodo.Estado = nuevoEstado;

            // CDP-PLA-27: el cambio de estado queda en la bitácora (antes el ContextoAuditoria
            // se recibía y se ignoraba).
            _contexto.Bitacoras.Add(ConstructorBitacora.Construir(
                "PlanillaPeriodo",
                periodo.IdPlanillaPeriodo,
                auditoria,
                new { Estado = estadoAnterior },
                new { Estado = nuevoEstado }));

            await _contexto.SaveChangesAsync();
        }

        public async Task EliminarPeriodo(int id)
        {
            var periodo = await _contexto.PlanillaPeriodos
                .FirstOrDefaultAsync(p => p.IdPlanillaPeriodo == id)
                ?? throw new ArgumentException("Período no encontrado.");

            _contexto.PlanillaPeriodos.Remove(periodo);
            await _contexto.SaveChangesAsync();
        }

        public async Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(int idPeriodo)
        {
            var detalles = await _contexto.PlanillaDetallesFinancieros
                .Include(d => d.Empleado)
                .Where(d => d.IdPlanillaPeriodo == idPeriodo)
                .OrderBy(d => d.Empleado!.Nombre)
                .ToListAsync();

            return await ConDesglose(detalles, detalles);
        }

        public async Task<PlanillaDetalleFinancieroAD> AgregarDetalle(
            PlanillaDetalleFinancieroAD detalle, ContextoAuditoria auditoria)
        {
            using var transaccion = await _contexto.Database.BeginTransactionAsync();

            _contexto.PlanillaDetallesFinancieros.Add(detalle);
            await _contexto.SaveChangesAsync();   // genera IdPlanillaDetalle

            LectorBitacora.RegistrarDesgloseHorasExtra(_contexto, detalle, auditoria);
            await _contexto.SaveChangesAsync();

            await transaccion.CommitAsync();
            return detalle;
        }

        public async Task<PlanillaDetalleFinancieroAD?> ObtenerDetallePorId(int idDetalle)
        {
            var detalle = await _contexto.PlanillaDetallesFinancieros
                .FirstOrDefaultAsync(d => d.IdPlanillaDetalle == idDetalle);

            return await ConDesglose(detalle, detalle == null ? null : new[] { detalle });
        }

        public async Task ActualizarDetalle(PlanillaDetalleFinancieroAD detalle, ContextoAuditoria auditoria)
        {
            _contexto.PlanillaDetallesFinancieros.Update(detalle);
            LectorBitacora.RegistrarDesgloseHorasExtra(_contexto, detalle, auditoria);
            await _contexto.SaveChangesAsync();
        }

        public async Task EliminarDetalle(int idDetalle)
        {
            var detalle = await _contexto.PlanillaDetallesFinancieros
                .FirstOrDefaultAsync(d => d.IdPlanillaDetalle == idDetalle)
                ?? throw new ArgumentException("Detalle no encontrado.");

            _contexto.PlanillaDetallesFinancieros.Remove(detalle);
            await _contexto.SaveChangesAsync();
        }

        public async Task<List<EmpleadoAD>> ObtenerEmpleadosActivos()
            => await _contexto.Empleados
                .Where(e => e.Estado == true)
                .OrderBy(e => e.Nombre)
                .ToListAsync();

        public async Task<List<EmpleadoDeduccionAD>> ObtenerDeduccionesActivasDeEmpleado(int idEmpleado)
            => await _contexto.EmpleadoDeducciones
                .Include(e => e.Deduccion)
                .Where(e => e.IdEmpleado == idEmpleado && e.Deduccion!.Activa)
                .ToListAsync();
    }
}