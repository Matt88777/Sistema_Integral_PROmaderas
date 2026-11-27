using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PROmaderas.Abstracciones.Models;

namespace PROmaderas.AccesoADatos.Auditoria
{
    /// <summary>
    /// Lee el bloque "datos" que ConstructorBitacora guarda en ValorNuevo.
    ///
    /// Se usa para guardar información de las correcciones de QA SIN cambiar el esquema de
    /// la base: el desglose de horas extra por jornada (CDP-PLA-4) y los cálculos de aguinaldo
    /// guardados (CDP-PLA-39) viven en BitacoraAuditoria, igual que el motivo de anulación de
    /// las facturas (FacturacionRepositorio.ObtenerUltimaBitacoraFactura).
    /// </summary>
    public static class LectorBitacora
    {
        public const string TablaHorasExtra = "PlanillaDetalle.HorasExtra";
        public const string TablaAguinaldo = "AguinaldoCalculo";

        private static readonly JsonSerializerOptions Opciones = new() { PropertyNameCaseInsensitive = true };

        public static T? LeerDatos<T>(string? valorNuevo) where T : class
        {
            if (string.IsNullOrWhiteSpace(valorNuevo)) return null;

            try
            {
                using var doc = JsonDocument.Parse(valorNuevo);
                if (!doc.RootElement.TryGetProperty("datos", out var datos)) return null;
                return datos.Deserialize<T>(Opciones);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // ── Horas extra por jornada (CDP-PLA-4) ─────────────────────────────

        private class DesgloseHorasExtra
        {
            public decimal HorasExtraDiurnas { get; set; }
            public decimal HorasExtraNocturnas { get; set; }
            public decimal HorasExtraMixtas { get; set; }
        }

        public static void RegistrarDesgloseHorasExtra(
            Contexto contexto, PlanillaDetalleFinancieroAD detalle, ContextoAuditoria auditoria)
        {
            contexto.Bitacoras.Add(ConstructorBitacora.Construir(
                TablaHorasExtra,
                detalle.IdPlanillaDetalle,
                auditoria,
                new { },
                new
                {
                    detalle.HorasExtraDiurnas,
                    detalle.HorasExtraNocturnas,
                    detalle.HorasExtraMixtas
                }));
        }

        /// <summary>
        /// Completa HorasExtraDiurnas/Nocturnas/Mixtas (que no tienen columna) con el último
        /// desglose registrado. Los detalles anteriores a esta corrección no tienen desglose:
        /// su total se muestra como diurno, que es como se pagaba.
        /// </summary>
        public static async Task CargarDesgloseHorasExtra(
            Contexto contexto, IEnumerable<PlanillaDetalleFinancieroAD> detalles)
        {
            var lista = detalles.ToList();
            if (lista.Count == 0) return;

            var ids = lista.Select(d => (int?)d.IdPlanillaDetalle).ToList();

            var registros = await contexto.Bitacoras
                .AsNoTracking()
                .Where(b => b.TablaAfectada == TablaHorasExtra && ids.Contains(b.IdRegistroAfectado))
                .Select(b => new { b.IdRegistroAfectado, b.IdBitacora, b.ValorNuevo })
                .ToListAsync();

            var ultimos = registros
                .GroupBy(b => b.IdRegistroAfectado)
                .ToDictionary(g => g.Key ?? 0, g => g.OrderByDescending(b => b.IdBitacora).First().ValorNuevo);

            foreach (var d in lista)
            {
                var desglose = ultimos.TryGetValue(d.IdPlanillaDetalle, out var json)
                    ? LeerDatos<DesgloseHorasExtra>(json)
                    : null;

                if (desglose != null &&
                    desglose.HorasExtraDiurnas + desglose.HorasExtraNocturnas + desglose.HorasExtraMixtas == d.HorasExtra)
                {
                    d.HorasExtraDiurnas = desglose.HorasExtraDiurnas;
                    d.HorasExtraNocturnas = desglose.HorasExtraNocturnas;
                    d.HorasExtraMixtas = desglose.HorasExtraMixtas;
                }
                else
                {
                    d.HorasExtraDiurnas = d.HorasExtra;
                    d.HorasExtraNocturnas = 0m;
                    d.HorasExtraMixtas = 0m;
                }
            }
        }
    }
}
