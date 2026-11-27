using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.Catalogos;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.Abstracciones.Models;

namespace PROmaderas.LogicaDeNegocio.Planilla
{
	public class PlanillaLogica : IPlanillaLogica
	{
		private readonly IPlanillaRepositorio _repo;
		private readonly IParametroPlanillaRepositorio _parametros;
		private readonly IPolizaINSLogica _polizaINSLogica;
		private readonly IIncapacidadLogica _incapacidadLogica;
		private readonly IVacacionLogica _vacacionLogica;

		// CDP-PLA-14: jornada ordinaria máxima por día = HorasMes / 30 (8 h con HorasMes = 240).
		// Las extra no pueden pasar de 4 h por día: jornada ordinaria + extra <= 12 h
		// (Código de Trabajo, art. 140).
		private const decimal HorasExtraMaximasPorDia = 4m;

		public PlanillaLogica(
	IPlanillaRepositorio repo,
	IParametroPlanillaRepositorio parametros,
	IPolizaINSLogica polizaINSLogica,
	IIncapacidadLogica incapacidadLogica,
	IVacacionLogica vacacionLogica)
		{
			_repo = repo;
			_parametros = parametros;
			_polizaINSLogica = polizaINSLogica;
			_incapacidadLogica = incapacidadLogica;
			_vacacionLogica = vacacionLogica;
		}

		public async Task<List<PlanillaPeriodoAD>> ObtenerPeriodos()
			=> await _repo.ObtenerPeriodos();

		public async Task<PlanillaPeriodoAD?> ObtenerPeriodoPorId(int id)
			=> await _repo.ObtenerPeriodoPorId(id);

		public async Task<PlanillaPeriodoAD> CrearPeriodo(PlanillaPeriodoAD periodo)
		{
			if (string.IsNullOrWhiteSpace(periodo.TipoPeriodo))
				throw new ArgumentException("El tipo de período es requerido.");

			periodo.TipoPeriodo = periodo.TipoPeriodo.Trim();

			if (!TiposPeriodoPlanilla.EsValido(periodo.TipoPeriodo))
				throw new ArgumentException(
					$"El tipo de período '{periodo.TipoPeriodo}' no es válido. Use Semanal, Quincenal o Mensual.");

			periodo.FechaInicio = periodo.FechaInicio.Date;
			periodo.FechaFin = periodo.FechaFin.Date;

			if (periodo.FechaFin <= periodo.FechaInicio)
				throw new ArgumentException("La fecha de fin debe ser posterior a la de inicio.");

			// CDP-PLA-9: el rango tiene que corresponder al tipo de período.
			int dias = (periodo.FechaFin - periodo.FechaInicio).Days + 1;
			var (minimo, maximo) = TiposPeriodoPlanilla.RangoDias(periodo.TipoPeriodo);
			if (dias < minimo || dias > maximo)
			{
				string esperado = minimo == maximo ? $"{minimo}" : $"entre {minimo} y {maximo}";
				throw new ArgumentException(
					$"Un período {periodo.TipoPeriodo.ToLower()} debe abarcar {esperado} días; " +
					$"el rango indicado tiene {dias}.");
			}

			// CDP-PLA-9: no se permite generar dos planillas para el mismo período.
			var existente = await _repo.BuscarPeriodoTraslapado(
				periodo.TipoPeriodo, periodo.FechaInicio, periodo.FechaFin);

			if (existente != null)
				throw new InvalidOperationException(
					$"Ya existe una planilla {existente.TipoPeriodo.ToLower()} para ese período " +
					$"({existente.FechaInicio:dd/MM/yyyy} - {existente.FechaFin:dd/MM/yyyy}, " +
					$"estado {existente.Estado}). No se creó un segundo registro.");

			periodo.Estado = EstadosPlanilla.Borrador;
			return await _repo.CrearPeriodo(periodo);
		}

		public async Task CambiarEstadoPeriodo(int id, string nuevoEstado, ContextoAuditoria auditoria)
		{
			if (!EstadosPlanilla.Todos.Contains(nuevoEstado))
				throw new ArgumentException($"Estado '{nuevoEstado}' no válido.");

			var periodo = await _repo.ObtenerPeriodoPorId(id)
				?? throw new ArgumentException("Período no encontrado.");

			if (periodo.Estado == nuevoEstado)
				throw new InvalidOperationException($"La planilla ya está en estado '{nuevoEstado}'.");

			// CDP-PLA-27: se respeta el flujo Borrador → Revisada → Aprobada → Pagada.
			if (!EstadosPlanilla.TransicionPermitida(periodo.Estado, nuevoEstado))
			{
				var permitidos = EstadosPlanilla.SiguientesPermitidos(periodo.Estado);
				string detalle = permitidos.Count == 0
					? $"una planilla en estado '{periodo.Estado}' ya no puede cambiar de estado"
					: $"desde '{periodo.Estado}' solo se puede pasar a: {string.Join(" o ", permitidos)}";

				throw new InvalidOperationException(
					$"La transición de '{periodo.Estado}' a '{nuevoEstado}' no está permitida: {detalle}.");
			}

			if (nuevoEstado == EstadosPlanilla.Revisada && (periodo.Detalles == null || periodo.Detalles.Count == 0))
				throw new InvalidOperationException(
					"No se puede pasar la planilla a Revisada sin empleados registrados.");

			await _repo.CambiarEstadoPeriodo(id, nuevoEstado, auditoria);
		}

		public async Task EliminarPeriodo(int id)
		{
			var periodo = await _repo.ObtenerPeriodoPorId(id)
				?? throw new ArgumentException("Período no encontrado.");

			if (periodo.Estado != EstadosPlanilla.Borrador)
				throw new InvalidOperationException("Solo se pueden eliminar períodos en estado Borrador.");

			await _repo.EliminarPeriodo(id);
		}

		public async Task<List<PlanillaDetalleFinancieroAD>> ObtenerDetallesPorPeriodo(int idPeriodo)
			=> await _repo.ObtenerDetallesPorPeriodo(idPeriodo);

		public async Task<(decimal maxOrdinarias, decimal maxExtra)> ObtenerTopesHoras(PlanillaPeriodoAD periodo)
		{
			var p = await _parametros.ObtenerVigentes(periodo.FechaInicio);
			return CalcularTopes(periodo, p);
		}

		private static (decimal maxOrdinarias, decimal maxExtra) CalcularTopes(
			PlanillaPeriodoAD periodo, IReadOnlyDictionary<string, decimal> parametros)
		{
			var horasMes = Obtener(parametros, ParametrosPlanilla.HorasMes, periodo.FechaInicio);
			int diasComerciales = TiposPeriodoPlanilla.DiasComerciales(periodo.TipoPeriodo);
			int diasCalendario = (periodo.FechaFin.Date - periodo.FechaInicio.Date).Days + 1;

			decimal maxOrdinarias = Math.Round(diasComerciales * (horasMes / 30m), 2);
			decimal maxExtra = Math.Max(diasComerciales, diasCalendario) * HorasExtraMaximasPorDia;
			return (maxOrdinarias, maxExtra);
		}

		// Validaciones comunes al registrar y al editar horas.
		private static void ValidarHoras(
			decimal horasOrdinarias,
			decimal diurnas, decimal nocturnas, decimal mixtas,
			decimal maxOrdinarias, decimal maxExtra, string tipoPeriodo)
		{
			// CDP-PLA-19: sin horas ordinarias no se calcula el salario bruto.
			if (horasOrdinarias <= 0)
				throw new ArgumentException(
					"No se puede calcular el salario bruto: faltan las horas ordinarias del empleado en el período.");

			// CDP-PLA-14: tope de horas ordinarias según el tipo de período.
			if (horasOrdinarias > maxOrdinarias)
				throw new ArgumentException(
					$"Las horas ordinarias ({horasOrdinarias:0.##}) superan el máximo permitido para un " +
					$"período {tipoPeriodo.ToLower()} ({maxOrdinarias:0.##} h).");

			if (diurnas < 0 || nocturnas < 0 || mixtas < 0)
				throw new ArgumentException("Las horas extra no pueden ser negativas.");

			decimal totalExtra = diurnas + nocturnas + mixtas;
			if (totalExtra > maxExtra)
				throw new ArgumentException(
					$"Las horas extra ({totalExtra:0.##}) superan el máximo permitido para el período ({maxExtra:0.##} h).");
		}

		public async Task RegistrarHoras(PlanillaDetalleFormVM vm, ContextoAuditoria auditoria)
		{
			// PLA-HU-019: los parámetros se resuelven a la FECHA DEL PERÍODO, no a la de hoy.
			// Recalcular un período viejo tiene que dar el mismo número que dio en su momento.
			var periodo = await _repo.ObtenerPeriodoPorId(vm.IdPlanillaPeriodo)
				?? throw new ArgumentException("Período no encontrado.");

			if (periodo.Estado != EstadosPlanilla.Borrador)
				throw new InvalidOperationException(
					$"La planilla está en estado '{periodo.Estado}': solo se registran horas en Borrador.");

			// CDP-PLA-15: no se registran dos veces las horas del mismo empleado en el período.
			if (await _repo.ExisteDetalle(vm.IdPlanillaPeriodo, vm.IdEmpleado))
				throw new InvalidOperationException(
					"El empleado ya tiene horas registradas en este período. " +
					"Use 'Editar horas' en su fila para corregirlas.");

			var empleado = await _repo.ObtenerEmpleadoPorId(vm.IdEmpleado)
				?? throw new ArgumentException("Empleado no encontrado.");

			if (empleado.Estado != true)
				throw new InvalidOperationException("El empleado está inactivo.");

			// CDP-PLA-16: un total de horas extra sin tipo no se acepta.
			if (vm.HorasExtra > 0 && vm.TotalHorasExtraPorTipo == 0)
				throw new ArgumentException(
					"Debe especificar el tipo de las horas extra (diurna, nocturna o mixta).");

			var fecha = periodo.FechaInicio;
			var p = await _parametros.ObtenerVigentes(fecha);   // UN query para todos los parámetros

			var (maxOrdinarias, maxExtra) = CalcularTopes(periodo, p);
			ValidarHoras(vm.HorasOrdinarias, vm.HorasExtraDiurnas, vm.HorasExtraNocturnas,
				vm.HorasExtraMixtas, maxOrdinarias, maxExtra, periodo.TipoPeriodo);

			var detalle = new PlanillaDetalleFinancieroAD
			{
				IdPlanillaPeriodo = vm.IdPlanillaPeriodo,
				IdEmpleado = vm.IdEmpleado
			};

			await Recalcular(detalle, periodo, p, vm.SalarioMensual, vm.HorasOrdinarias,
				vm.HorasExtraDiurnas, vm.HorasExtraNocturnas, vm.HorasExtraMixtas);

			await _repo.AgregarDetalle(detalle, auditoria);
		}

		public async Task ActualizarHoras(int idDetalle, decimal salarioMensual, decimal horasOrdinarias,
			decimal horasExtraDiurnas, decimal horasExtraNocturnas, decimal horasExtraMixtas,
			ContextoAuditoria auditoria)
		{
			var detalle = await _repo.ObtenerDetallePorId(idDetalle)
				?? throw new ArgumentException("Detalle no encontrado.");

			// Misma regla que en RegistrarHoras: la fecha sale del período del detalle.
			var periodo = await _repo.ObtenerPeriodoPorId(detalle.IdPlanillaPeriodo)
				?? throw new ArgumentException("Período no encontrado.");

			if (periodo.Estado != EstadosPlanilla.Borrador)
				throw new InvalidOperationException(
					$"La planilla está en estado '{periodo.Estado}': solo se editan horas en Borrador.");

			if (salarioMensual <= 0)
				throw new ArgumentException("El salario mensual debe ser mayor a 0.");

			var fecha = periodo.FechaInicio;
			var p = await _parametros.ObtenerVigentes(fecha);

			var (maxOrdinarias, maxExtra) = CalcularTopes(periodo, p);
			ValidarHoras(horasOrdinarias, horasExtraDiurnas, horasExtraNocturnas, horasExtraMixtas,
				maxOrdinarias, maxExtra, periodo.TipoPeriodo);

			await Recalcular(detalle, periodo, p, salarioMensual, horasOrdinarias,
				horasExtraDiurnas, horasExtraNocturnas, horasExtraMixtas);

			await _repo.ActualizarDetalle(detalle, auditoria);
		}

		// Cálculo completo de un detalle (bruto, incapacidades, vacaciones, deducciones y
		// póliza). Antes estaba duplicado en RegistrarHoras y ActualizarHoras.
		private async Task Recalcular(
			PlanillaDetalleFinancieroAD detalle,
			PlanillaPeriodoAD periodo,
			IReadOnlyDictionary<string, decimal> p,
			decimal salarioMensual,
			decimal horasOrdinarias,
			decimal horasExtraDiurnas,
			decimal horasExtraNocturnas,
			decimal horasExtraMixtas)
		{
			if (salarioMensual <= 0)
				throw new ArgumentException("El salario mensual debe ser mayor a 0.");

			var fecha = periodo.FechaInicio;

			var (salarioBase, montoExtra, brutoSinAjustar) =
				Calcular(
					salarioMensual,
					horasOrdinarias,
					horasExtraDiurnas,
					horasExtraNocturnas,
					horasExtraMixtas,
					p,
					fecha);

			// PLA-HU-014: obtener y calcular las incapacidades
			// que coinciden con este periodo.
			var ajusteIncapacidad =
				await CalcularAjusteIncapacidades(
					detalle.IdEmpleado,
					salarioMensual,
					periodo,
					p);

			// PLA-HU-013: calcular vacaciones disfrutadas
			// dentro del periodo.
			var ajusteVacaciones =
				await CalcularVacaciones(
					detalle.IdEmpleado,
					salarioMensual,
					periodo);

			decimal bruto =
				Math.Max(
					0m,
					Math.Round(
						brutoSinAjustar -
						ajusteIncapacidad.rebajo,
						2));

			var (ccss, renta, totalDed) =
				CalcularDeducciones(
					bruto,
					p,
					fecha);

			// PLA-HU-007: deducciones internas configurables
			var internas = await _repo.ObtenerDeduccionesActivasDeEmpleado(detalle.IdEmpleado);
			var totalInternas = CalcularDeduccionesInternas(internas, bruto);
			totalDed += totalInternas;

			// El neto no puede quedar negativo: si las deducciones superan el bruto, se avisa.
			if (totalDed > bruto)
				throw new InvalidOperationException(
					$"Las deducciones ({totalDed:N2}) superan el salario bruto ({bruto:N2}). " +
					"Revise las deducciones internas asignadas al empleado.");

			// PLA-HU-018: el empleado debe tener cobertura durante
			// todo el período de planilla.
			bool coberturaAlInicio =
				await _polizaINSLogica.TieneCoberturaVigente(
					detalle.IdEmpleado,
					periodo.FechaInicio);

			bool coberturaAlFinal =
				await _polizaINSLogica.TieneCoberturaVigente(
					detalle.IdEmpleado,
					periodo.FechaFin);

			bool tieneCoberturaVigente =
				coberturaAlInicio && coberturaAlFinal;

			detalle.SalarioBase = salarioBase;
			detalle.HorasOrdinarias = horasOrdinarias;
			detalle.HorasExtraDiurnas = horasExtraDiurnas;
			detalle.HorasExtraNocturnas = horasExtraNocturnas;
			detalle.HorasExtraMixtas = horasExtraMixtas;
			detalle.HorasExtra = horasExtraDiurnas + horasExtraNocturnas + horasExtraMixtas;
			detalle.MontoHorasExtra = montoExtra;
			detalle.SalarioBruto = bruto;
			detalle.DeduccionCCSS = ccss;
			detalle.DeduccionRenta = renta;
			detalle.DeduccionesInternas = totalInternas;
			detalle.TotalDeducciones = totalDed;
			detalle.SalarioNeto = bruto - totalDed;

			detalle.TienePolizaINSVigente = tieneCoberturaVigente;
			detalle.AdvertenciaPolizaINS =
				tieneCoberturaVigente
					? null
					: $"El empleado no cuenta con una póliza del INS vigente " +
					  $"para todo el período del " +
					  $"{periodo.FechaInicio:dd/MM/yyyy} al " +
					  $"{periodo.FechaFin:dd/MM/yyyy}.";

			detalle.DiasIncapacidad = ajusteIncapacidad.diasIncapacidad;
			detalle.MontoDiasIncapacidad = ajusteIncapacidad.montoDias;
			detalle.MontoPagoPatronalIncapacidad = ajusteIncapacidad.pagoPatronal;
			detalle.RebajoIncapacidad = ajusteIncapacidad.rebajo;
			detalle.DetalleIncapacidad = Truncar(ajusteIncapacidad.detalle, 300);

			detalle.DiasVacaciones = ajusteVacaciones.diasVacaciones;
			detalle.MontoVacaciones = ajusteVacaciones.montoVacaciones;
			detalle.DetalleVacaciones = Truncar(ajusteVacaciones.detalle, 300);
		}

		private static string? Truncar(string? texto, int maximo)
			=> texto == null || texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

		private async Task<(
	decimal diasVacaciones,
	decimal montoVacaciones,
	string? detalle)>
	CalcularVacaciones(
		int idEmpleado,
		decimal salarioMensual,
		PlanillaPeriodoAD periodo)
		{
			List<VacacionAD> vacaciones =
				await _vacacionLogica.ObtenerPorPeriodo(
					idEmpleado,
					periodo.FechaInicio,
					periodo.FechaFin);

			if (vacaciones.Count == 0)
			{
				return (0m, 0m, null);
			}

			decimal salarioDiario =
				Math.Round(
					salarioMensual / 30m,
					2);

			decimal totalDias = 0m;
			List<string> detalles = new();

			foreach (VacacionAD vacacion in vacaciones)
			{
				decimal diasEnPeriodo =
					_vacacionLogica.CalcularDiasDentroPeriodo(
						vacacion,
						periodo.FechaInicio,
						periodo.FechaFin);

				if (diasEnPeriodo <= 0)
					continue;

				totalDias += diasEnPeriodo;

				detalles.Add(
					$"{diasEnPeriodo:N2} día(s) del " +
					$"{vacacion.FechaInicio:dd/MM/yyyy} al " +
					$"{vacacion.FechaFin:dd/MM/yyyy}");
			}

			decimal montoVacaciones =
				Math.Round(
					salarioDiario * totalDias,
					2);

			return (
				Math.Round(totalDias, 2),
				montoVacaciones,
				detalles.Count == 0
					? null
					: string.Join("; ", detalles));
		}

		public async Task EliminarDetalle(int idDetalle)
		{
			var detalle = await _repo.ObtenerDetallePorId(idDetalle)
				?? throw new ArgumentException("Detalle no encontrado.");

			var periodo = await _repo.ObtenerPeriodoPorId(detalle.IdPlanillaPeriodo)
				?? throw new ArgumentException("Período no encontrado.");

			if (periodo.Estado != EstadosPlanilla.Borrador)
				throw new InvalidOperationException(
					$"La planilla está en estado '{periodo.Estado}': solo se eliminan registros en Borrador.");

			await _repo.EliminarDetalle(idDetalle);
		}

		public async Task<List<EmpleadoAD>> ObtenerEmpleadosActivos()
			=> await _repo.ObtenerEmpleadosActivos();

		// ── cálculos ──────────────────────────────────────────────────────────
		// Siguen siendo funciones PURAS: no tocan la BD. Reciben ya resueltos los parámetros
		// vigentes a la fecha del período (y esa fecha, solo para el mensaje de error).

		// salarioBase = salario ordinario DEL PERÍODO: valor de la hora x horas ordinarias.
		// Con HorasMes = 240, un período mensual de 240 h paga el salario mensual completo, uno
		// quincenal de 120 h paga la mitad y uno semanal de 56 h paga 7 días. Antes se pagaba el
		// salario mensual completo sin importar el tipo de período ni las horas (CDP-PLA-19).
		private static (decimal salarioBase, decimal montoExtra, decimal bruto) Calcular(
			decimal salarioMensual, decimal horasOrdinarias,
			decimal horasExtraDiurnas, decimal horasExtraNocturnas, decimal horasExtraMixtas,
			IReadOnlyDictionary<string, decimal> parametros, DateTime fecha)
		{
			// Cantidades: se usan tal cual, como divisores.
			var horasMes = ObtenerDivisor(parametros, ParametrosPlanilla.HorasMes, fecha);

			// FACTOR, no porcentaje: NO se divide entre 100 (vale 1.5, no 150).
			var factorHoraExtra = Obtener(parametros, ParametrosPlanilla.FactorHoraExtra, fecha);

			var valorHora = salarioMensual / horasMes;
			var salarioOrdinario = Math.Round(valorHora * horasOrdinarias, 2);

			// CDP-PLA-4: cada tipo de hora extra usa el valor de la hora de su jornada.
			decimal montoExtra = Math.Round(valorHora * factorHoraExtra * horasExtraDiurnas, 2);

			if (horasExtraNocturnas > 0)
			{
				var horasMesNocturna = horasMes * ParametrosPlanilla.HorasJornadaNocturna / ParametrosPlanilla.HorasJornadaDiurna;
				montoExtra += Math.Round(salarioMensual / horasMesNocturna * factorHoraExtra * horasExtraNocturnas, 2);
			}

			if (horasExtraMixtas > 0)
			{
				var horasMesMixta = horasMes * ParametrosPlanilla.HorasJornadaMixta / ParametrosPlanilla.HorasJornadaDiurna;
				montoExtra += Math.Round(salarioMensual / horasMesMixta * factorHoraExtra * horasExtraMixtas, 2);
			}

			var bruto = Math.Round(salarioOrdinario + montoExtra, 2);
			return (salarioOrdinario, montoExtra, bruto);
		}

		private static decimal ObtenerDivisor(
			IReadOnlyDictionary<string, decimal> parametros, string nombre, DateTime fecha)
		{
			var valor = Obtener(parametros, nombre, fecha);
			if (valor <= 0)
				throw new InvalidOperationException(
					$"El parámetro '{nombre}' debe ser mayor a cero (valor actual: {valor}).");
			return valor;
		}

		private static (decimal ccss, decimal renta, decimal total) CalcularDeducciones(
			decimal bruto, IReadOnlyDictionary<string, decimal> parametros, DateTime fecha)
		{
			// PORCENTAJE: la tabla guarda 10.67 (= 10.67%), así que se divide entre 100.
			var porcCCSS = Obtener(parametros, ParametrosPlanilla.PorcentajeCCSS, fecha);
			var ccss = Math.Round(bruto * (porcCCSS / 100m), 2);

			// Tramos de mayor a menor: se le cobra a cada tramo solo su excedente y se baja el
			// techo. Los *Piso son colones (tal cual); los *Porc son porcentajes (entre 100).
			var t4Piso = Obtener(parametros, ParametrosPlanilla.RentaTramo4Piso, fecha);
			var t4Porc = Obtener(parametros, ParametrosPlanilla.RentaTramo4Porc, fecha);
			var t3Piso = Obtener(parametros, ParametrosPlanilla.RentaTramo3Piso, fecha);
			var t3Porc = Obtener(parametros, ParametrosPlanilla.RentaTramo3Porc, fecha);
			var t2Piso = Obtener(parametros, ParametrosPlanilla.RentaTramo2Piso, fecha);
			var t2Porc = Obtener(parametros, ParametrosPlanilla.RentaTramo2Porc, fecha);
			var t1Piso = Obtener(parametros, ParametrosPlanilla.RentaTramo1Piso, fecha);
			var t1Porc = Obtener(parametros, ParametrosPlanilla.RentaTramo1Porc, fecha);

			decimal renta = 0m;
			if (bruto > t4Piso) { renta += (bruto - t4Piso) * (t4Porc / 100m); bruto = t4Piso; }
			if (bruto > t3Piso) { renta += (bruto - t3Piso) * (t3Porc / 100m); bruto = t3Piso; }
			if (bruto > t2Piso) { renta += (bruto - t2Piso) * (t2Porc / 100m); bruto = t2Piso; }
			if (bruto > t1Piso) { renta += (bruto - t1Piso) * (t1Porc / 100m); }
			renta = Math.Round(renta, 2);

			return (ccss, renta, ccss + renta);
		}

		// Un parámetro que falta NO se reemplaza por un default silencioso: una planilla con un
		// parámetro faltante debe fallar ruidosamente, no devolver un número mal.
		private static decimal Obtener(
			IReadOnlyDictionary<string, decimal> parametros, string nombre, DateTime fecha)
		{
			if (!parametros.TryGetValue(nombre, out var valor))
				throw new InvalidOperationException(
					$"No hay una versión vigente del parámetro '{nombre}' para la fecha " +
					$"{fecha:dd/MM/yyyy}. Configúrelo en Administración > Parámetros de planilla.");

			return valor;
		}

		private static decimal CalcularDeduccionesInternas(
			List<EmpleadoDeduccionAD> deducciones, decimal bruto)
		{
			decimal total = 0m;
			foreach (var ed in deducciones)
			{
				if (ed.Deduccion == null) continue;
				if (ed.Deduccion.EsPorcentaje && ed.Deduccion.Porcentaje.HasValue)
					total += Math.Round(bruto * (ed.Deduccion.Porcentaje.Value / 100m), 2);
				else if (!ed.Deduccion.EsPorcentaje && ed.Deduccion.Monto.HasValue)
					total += ed.Deduccion.Monto.Value;
			}
			return total;
		}

		private async Task<(
		decimal diasIncapacidad,
		decimal montoDias,
		decimal pagoPatronal,
		decimal rebajo,
		string? detalle)>
		CalcularAjusteIncapacidades(
			int idEmpleado,
			decimal salarioMensual,
			PlanillaPeriodoAD periodo,
			IReadOnlyDictionary<string, decimal> parametros)
		{
			List<IncapacidadAD> incapacidades =
				await _incapacidadLogica.ObtenerPorPeriodo(
					idEmpleado,
					periodo.FechaInicio,
					periodo.FechaFin);

			if (incapacidades.Count == 0)
			{
				return (0, 0m, 0m, 0m, null);
			}

			decimal salarioDiario =
				Math.Round(salarioMensual / 30m, 2);

			decimal totalDias = 0m;
			decimal totalMontoDias = 0m;
			decimal totalPagoPatronal = 0m;
			decimal totalRebajo = 0m;

			List<string> detalles = new();

			foreach (IncapacidadAD incapacidad in incapacidades)
			{
				decimal diasDentroPeriodo =
					_incapacidadLogica.CalcularDiasDentroPeriodo(
						incapacidad,
						periodo.FechaInicio,
						periodo.FechaFin);

				if (diasDentroPeriodo <= 0)
					continue;

				string parametroDias;
				string parametroPorcentaje;

				if (incapacidad.TipoIncapacidad ==
					TiposIncapacidad.Maternidad)
				{
					parametroDias =
						ParametrosPlanilla
							.IncapacidadMaternidadDiasPatrono;

					parametroPorcentaje =
						ParametrosPlanilla
							.IncapacidadMaternidadPorcPatrono;
				}
				else if (string.Equals(
					incapacidad.EntidadEmisora,
					"INS",
					StringComparison.OrdinalIgnoreCase))
				{
					parametroDias =
						ParametrosPlanilla
							.IncapacidadINSDiasPatrono;

					parametroPorcentaje =
						ParametrosPlanilla
							.IncapacidadINSPorcPatrono;
				}
				else
				{
					parametroDias =
						ParametrosPlanilla
							.IncapacidadCCSSDiasPatrono;

					parametroPorcentaje =
						ParametrosPlanilla
							.IncapacidadCCSSPorcPatrono;
				}

				decimal maximoDiasPatrono =
					Obtener(
						parametros,
						parametroDias,
						periodo.FechaInicio);

				decimal porcentajePatrono =
					Obtener(
						parametros,
						parametroPorcentaje,
						periodo.FechaInicio);

				if (maximoDiasPatrono < 0)
				{
					throw new InvalidOperationException(
						$"El parámetro '{parametroDias}' no puede ser negativo.");
				}

				if (porcentajePatrono < 0 ||
					porcentajePatrono > 100)
				{
					throw new InvalidOperationException(
						$"El parámetro '{parametroPorcentaje}' debe estar entre 0 y 100.");
				}

				// Los días patronales se cuentan desde el inicio real
				// de la incapacidad, no desde el inicio de cada planilla.
				int diasPatronoConfigurados =
					(int)Math.Floor(maximoDiasPatrono);

				int diasPatronoEnPeriodo = 0;

				if (diasPatronoConfigurados > 0)
				{
					DateTime finCoberturaPatronal =
						incapacidad.FechaInicio.Date
							.AddDays(diasPatronoConfigurados - 1);

					DateTime inicioCoincidencia =
						incapacidad.FechaInicio.Date >
						periodo.FechaInicio.Date
							? incapacidad.FechaInicio.Date
							: periodo.FechaInicio.Date;

					DateTime finCoincidencia =
						finCoberturaPatronal <
						periodo.FechaFin.Date
							? finCoberturaPatronal
							: periodo.FechaFin.Date;

					if (finCoincidencia >= inicioCoincidencia)
					{
						diasPatronoEnPeriodo =
							(finCoincidencia -
							 inicioCoincidencia).Days + 1;
					}
				}

				decimal montoDias =
					Math.Round(
						salarioDiario * diasDentroPeriodo,
						2);

				decimal pagoPatronal =
					Math.Round(
						salarioDiario *
						diasPatronoEnPeriodo *
						(porcentajePatrono / 100m),
						2);

				totalDias += diasDentroPeriodo;
				totalMontoDias += montoDias;
				totalPagoPatronal += pagoPatronal;

				// CDP-PLA-37: la licencia de maternidad NO rebaja el salario. La remuneración se
				// cubre entre el patrono (porcentaje configurado) y la CCSS (el resto), así que
				// la trabajadora recibe el 100 %. Las demás incapacidades sí rebajan la parte
				// que no paga el patrono.
				bool esMaternidad =
					incapacidad.TipoIncapacidad == TiposIncapacidad.Maternidad;

				if (!esMaternidad)
					totalRebajo += Math.Max(0m, montoDias - pagoPatronal);

				detalles.Add(
					esMaternidad
						? $"{incapacidad.TipoIncapacidad}: {diasDentroPeriodo} día(s), sin rebajo " +
						  $"(patrono {porcentajePatrono:0.##}% + CCSS)"
						: $"{incapacidad.TipoIncapacidad}: {diasDentroPeriodo} día(s)");
			}

			decimal rebajo =
				Math.Max(
					0m,
					Math.Round(
						totalRebajo,
						2));

			return (
				totalDias,
				Math.Round(totalMontoDias, 2),
				Math.Round(totalPagoPatronal, 2),
				rebajo,
				string.Join("; ", detalles));
		}
	}
}