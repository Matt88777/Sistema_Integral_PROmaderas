using System.Globalization;
using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.Abstracciones.Models;

namespace PROmaderas.LogicaDeNegocio.Aguinaldo
{
    /// <summary>
    /// Aguinaldo (Ley 2412): suma de los salarios brutos del 1 de diciembre del año anterior
    /// al 30 de noviembre, dividida entre 12.
    ///
    /// CDP-PLA-10: para quien tiene menos de un año, solo cuentan las planillas desde su fecha
    ///             de ingreso, y el resultado se identifica como proporcional.
    /// CDP-PLA-38: se arma el detalle de los 12 meses (diciembre a noviembre), no solo los
    ///             meses que tengan planilla.
    /// CDP-PLA-39: se detectan los meses laborados sin planilla y, si falta alguno, el cálculo
    ///             no se puede guardar.
    /// </summary>
    public class AguinaldoLogica : IAguinaldoLogica
    {
        private static readonly CultureInfo Es = new("es-CR");

        private readonly IAguinaldoRepositorio _aguinaldoRepositorio;

        public AguinaldoLogica(IAguinaldoRepositorio aguinaldoRepositorio)
        {
            _aguinaldoRepositorio = aguinaldoRepositorio;
        }

        public async Task<List<AguinaldoResultadoAD>> CalcularPorAnio(int anio)
        {
            var (desde, hasta) = Rango(anio);

            var detalles = await _aguinaldoRepositorio.ObtenerDetallesPorPeriodo(desde, hasta.AddDays(1));
            var empleados = await _aguinaldoRepositorio.ObtenerEmpleados();
            var guardados = await _aguinaldoRepositorio.ObtenerGuardados(anio);

            var idsConPlanilla = detalles.Select(d => d.IdEmpleado).ToHashSet();

            // Empleados con planilla en el período, más los activos que ya habían ingresado
            // (para que se vea a quien le faltan todas las planillas).
            var candidatos = empleados
                .Where(e => e.IdEmpleado.HasValue &&
                            (idsConPlanilla.Contains(e.IdEmpleado.Value) ||
                             (e.Estado == true && (e.FechaIngreso ?? desde) <= hasta)))
                .ToList();

            return candidatos
                .Select(e => Calcular(e, anio, detalles, guardados))
                .OrderBy(r => r.NombreEmpleado)
                .ToList();
        }

        public async Task<AguinaldoResultadoAD?> CalcularEmpleado(int idEmpleado, int anio)
        {
            var (desde, hasta) = Rango(anio);

            var empleado = (await _aguinaldoRepositorio.ObtenerEmpleados())
                .FirstOrDefault(e => e.IdEmpleado == idEmpleado);

            if (empleado == null)
                return null;

            var detalles = (await _aguinaldoRepositorio.ObtenerDetallesPorPeriodo(desde, hasta.AddDays(1)))
                .Where(d => d.IdEmpleado == idEmpleado)
                .ToList();

            var guardados = await _aguinaldoRepositorio.ObtenerGuardados(anio);

            return Calcular(empleado, anio, detalles, guardados);
        }

        public async Task GuardarCalculo(int idEmpleado, int anio, string? usuario)
        {
            var resultado = await CalcularEmpleado(idEmpleado, anio)
                ?? throw new ArgumentException("Empleado no encontrado.");

            if (resultado.MesesEsperados == 0)
                throw new InvalidOperationException(
                    "El empleado no tiene meses laborados en el período del aguinaldo.");

            if (!resultado.HistorialCompleto)
                throw new InvalidOperationException(
                    $"No se puede guardar el aguinaldo de {resultado.NombreEmpleado}: faltan planillas de " +
                    $"{string.Join(", ", resultado.MesesFaltantes)}. Registre esos períodos y vuelva a calcular.");

            await _aguinaldoRepositorio.GuardarCalculo(new AguinaldoCalculoAD
            {
                IdEmpleado = idEmpleado,
                Anio = anio,
                FechaDesde = resultado.PeriodoDesde,
                FechaHasta = resultado.PeriodoHasta,
                MesesConsiderados = resultado.MesesConPlanilla,
                TotalSalarioBruto = resultado.TotalSalarioBruto,
                MontoAguinaldo = resultado.MontoAguinaldo,
                FechaCalculo = DateTime.Now,
                UsuarioResponsable = usuario
            });
        }

        private static (DateTime desde, DateTime hasta) Rango(int anio)
            => (new DateTime(anio - 1, 12, 1), new DateTime(anio, 11, 30));

        private static AguinaldoResultadoAD Calcular(
            EmpleadoAD empleado,
            int anio,
            List<PlanillaDetalleFinancieroAD> detalles,
            List<AguinaldoCalculoAD> guardados)
        {
            var (desde, hasta) = Rango(anio);
            int idEmpleado = empleado.IdEmpleado ?? 0;

            // Rango realmente laborado dentro del período.
            DateTime inicio = empleado.FechaIngreso.HasValue && empleado.FechaIngreso.Value.Date > desde
                ? empleado.FechaIngreso.Value.Date
                : desde;

            DateTime fin = empleado.FechaSalida.HasValue && empleado.FechaSalida.Value.Date < hasta
                ? empleado.FechaSalida.Value.Date
                : hasta;

            // CDP-PLA-10: solo cuentan las planillas del período laborado (desde el ingreso).
            var propios = detalles
                .Where(d => d.IdEmpleado == idEmpleado &&
                            d.Periodo != null &&
                            d.Periodo.FechaFin.Date >= inicio)
                .ToList();

            var meses = new List<AguinaldoMesAD>();
            for (var mes = desde; mes <= hasta; mes = mes.AddMonths(1))
            {
                var finMes = mes.AddMonths(1).AddDays(-1);
                var delMes = propios
                    .Where(d => d.Periodo!.FechaInicio.Year == mes.Year && d.Periodo.FechaInicio.Month == mes.Month)
                    .ToList();

                meses.Add(new AguinaldoMesAD
                {
                    Anio = mes.Year,
                    Mes = mes.Month,
                    Nombre = Es.TextInfo.ToTitleCase(mes.ToString("MMMM yyyy", Es)),
                    SalarioBruto = delMes.Sum(d => d.SalarioBruto),
                    CantidadPlanillas = delMes.Count,
                    // Se espera planilla si el empleado trabajó parte del mes y el mes ya empezó.
                    Esperado = finMes >= inicio && mes <= fin && mes <= DateTime.Today
                });
            }

            var total = meses.Sum(m => m.SalarioBruto);

            return new AguinaldoResultadoAD
            {
                IdEmpleado = idEmpleado,
                NombreEmpleado = $"{empleado.Nombre} {empleado.PrimerApellido}".Trim(),
                Cedula = empleado.Cedula,
                Anio = anio,
                FechaIngreso = empleado.FechaIngreso,
                PeriodoDesde = inicio,
                PeriodoHasta = fin,
                PeriodoCompleto = inicio <= desde && fin >= hasta,
                Meses = meses,
                TotalSalarioBruto = total,
                MontoAguinaldo = Math.Round(total / 12m, 2),
                CalculoGuardado = guardados.FirstOrDefault(g => g.IdEmpleado == idEmpleado)
            };
        }
    }
}
