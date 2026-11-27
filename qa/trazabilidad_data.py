# -*- coding: utf-8 -*-
# Datos de trazabilidad: una sola fuente para el .md y el .xlsx revisado.
# Estado: C = CUBIERTO, A = AJUSTAR, N = NO IMPLEMENTADO
# ajuste: dict con claves opcionales C (escenario), D (precondiciones), E (pasos), F (resultado esperado)

# Rutas abreviadas
FC = "PROmaderas/Controllers/FacturacionController.cs"
FL = "PROmaderas.LogicaDeNegocio/Facturacion/FacturacionLogica.cs"
FR = "PROmaderas.AccesoADatos/Facturacion/FacturacionRepositorio.cs"
FVI = "PROmaderas/Views/Facturacion/Index.cshtml"
FVD = "PROmaderas/Views/Facturacion/Details.cshtml"
PC = "PROmaderas/Controllers/PlanillaController.cs"
PL = "PROmaderas.LogicaDeNegocio/Planilla/PlanillaLogica.cs"
PR = "PROmaderas.AccesoADatos/Planilla/PlanillaRepositorio.cs"
PVD = "PROmaderas/Views/Planilla/Details.cshtml"
PVM = "PROmaderas.Abstracciones/Models/PlanillaDetalleFormVM.cs"
EC = "PROmaderas/Controllers/EmpleadosController.cs"
ER = "PROmaderas.AccesoADatos/Empleados/EmpleadoRepositorio.cs"
EM = "PROmaderas.Abstracciones/Models/EmpleadoAD.cs"
EVE = "PROmaderas/Views/Empleados/Edit.cshtml"
VL = "PROmaderas.LogicaDeNegocio/Vacaciones/VacacionLogica.cs"
IL = "PROmaderas.LogicaDeNegocio/Incapacidad/IncapacidadLogica.cs"
LL = "PROmaderas.LogicaDeNegocio/Licencias/LicenciaLogica.cs"
AL = "PROmaderas.LogicaDeNegocio/Aguinaldo/AguinaldoLogica.cs"
LQ = "PROmaderas.LogicaDeNegocio/Liquidaciones/LiquidacionLogica.cs"
MS = "PROmaderas.Abstracciones/Catalogos/MotivosSalida.cs"
PIL = "PROmaderas.LogicaDeNegocio/PolizaINS/PolizaINSLogica.cs"
PIC = "PROmaderas/Controllers/PolizasINSController.cs"
PPL = "PROmaderas.LogicaDeNegocio/Parametros/ParametroPlanillaLogica.cs"
HPC = "PROmaderas/Controllers/HistorialPagosController.cs"
REL = "PROmaderas.LogicaDeNegocio/Reportes/ReportesExportLogica.cs"
REC = "PROmaderas/Controllers/ReportesController.cs"

FACTURACION = [
    dict(id="CDP-FAC-1", hu="FAC-HU-001", st="A",
         ev=f"{FC} Create(GET/POST); {FL} Crear(); {FR} ObtenerOrdenesFacturables()",
         obs="La pantalla 'Nueva Factura' no pide cliente: se elige directamente la orden en un único combo y el cliente sale de la orden. "
             "El detalle mostrado son los productos de la orden (Pedido.Detalles), visibles en el Detalle de la factura, no en el formulario. "
             "Consecutivo con formato FAC-aaaammdd-NNNN, estado inicial Emitida, saldo pendiente = total. También lo puede hacer el Administrador.",
         aj=dict(
             C="Verificar que el Contador pueda emitir una factura a partir de una orden de compra facturable",
             D="Usuario Contador (o Administrador) autenticado. Existe una orden de compra activa, no Cancelada y sin factura activa.",
             E="1. Ingresar a Facturación > Facturas.\n2. Presionar Nueva Factura.\n3. Seleccionar la orden en el combo de órdenes (el cliente se toma de la orden).\n4. Revisar subtotal, exoneración, IVA (13%) y total calculados.\n5. Presionar Emitir Factura.",
             F="El sistema emite la factura con consecutivo FAC-aaaammdd-NNNN, cliente y orden asociados, estado Emitida y saldo pendiente igual al total; redirige al detalle con el mensaje \"Factura <número> emitida exitosamente.\" y muestra los productos de la orden.")),
    dict(id="CDP-FAC-2", hu="FAC-HU-001", st="A",
         ev=f"{FC} Create(POST) líneas 97-110 (IVA = (Subtotal − Exoneración) × 0.13)",
         obs="No existe una 'tarifa de IVA vigente' configurable: el 13% está fijo en el código (controlador y vista). Total = Subtotal + IVA.",
         aj=dict(
             E="1. Emitir la factura de la orden.\n2. Revisar subtotal, IVA y total en el detalle.\n3. Comparar el IVA con el cálculo manual: subtotal × 13%.",
             F="El sistema calcula el IVA al 13% sobre el subtotal (redondeado a 2 decimales) y el total es subtotal + IVA.")),
    dict(id="CDP-FAC-3", hu="FAC-HU-001", st="A",
         ev=f"{FC} Create(POST) líneas 97-100; {FVD} líneas 59-63 y 88-92",
         obs="La exoneración se modela como Cliente.Exonerado + PorcentajeExoneracion; no hay número/referencia ni vigencia de exoneración. "
             "Cálculo real: Exoneración = Subtotal × %; IVA = (Subtotal − Exoneración) × 13%; Total = Subtotal + IVA (la exoneración reduce la base del IVA, no el total directamente).",
         aj=dict(
             D="Usuario Contador autenticado. Cliente activo marcado como Exonerado con un porcentaje de exoneración registrado y una orden de compra facturable.",
             E="1. Emitir la factura de la orden del cliente exonerado.\n2. En el detalle revisar las líneas Exoneración, IVA (13%) y Total.\n3. Verificar el aviso 'Cliente exonerado al X%'.",
             F="El sistema calcula Exoneración = subtotal × % del cliente, IVA = (subtotal − exoneración) × 13% y Total = subtotal + IVA; el detalle muestra el porcentaje y el monto de la exoneración.")),
    dict(id="CDP-FAC-4", hu="FAC-HU-001", st="C",
         ev=f"{FR} ObtenerOrdenesFacturables() (excluye Estado 'Cancelada', inactivas y ya facturadas)",
         obs="Cubierto por la UI: la orden cancelada no aparece en el combo. Riesgo: el POST Create no revalida el estado de la orden (ObtenerPedidoParaFacturar no filtra Cancelada).",
         aj=None),
    dict(id="CDP-FAC-5", hu="FAC-HU-001", st="A",
         ev=f"{FL} Crear() líneas 211-221; UNIQUE(NumeroFactura) en BD",
         obs="El consecutivo es FAC-<fecha de emisión aaaammdd>-<MAX(Id)+1 a 4 dígitos>. Es único (UNIQUE en BD) y crece con el Id, pero el prefijo cambia con la fecha y puede haber saltos si IDENTITY salta.",
         aj=dict(
             F="Cada factura recibe un consecutivo único con formato FAC-aaaammdd-NNNN, donde NNNN es el siguiente al último Id de factura; la segunda factura tiene NNNN mayor que la primera.")),
    dict(id="CDP-FAC-6", hu="FAC-HU-002", st="A",
         ev=f"{FC} Index(); {FVI} líneas 92-103",
         obs="El listado muestra N° Factura, Orden, Cliente, Fecha, Subtotal, Exoneración, IVA, Total y Estado. El saldo pendiente NO está en el listado; solo en el Detalle. Pagina de 10 en 10.",
         aj=dict(
             E="1. Ingresar a Facturación > Facturas.\n2. Presionar Buscar sin filtros.\n3. Revisar las columnas del listado.\n4. Abrir el detalle de una factura.",
             F="El listado muestra N° factura, orden, cliente, fecha, subtotal, exoneración, IVA, total y estado (10 por página); el saldo pendiente se ve en el detalle de la factura.")),
    dict(id="CDP-FAC-7", hu="FAC-HU-002", st="C", ev=f"{FR} BuscarConFiltros() (clienteId)", obs="", aj=None),
    dict(id="CDP-FAC-8", hu="FAC-HU-002", st="C", ev=f"{FR} BuscarConFiltros() (fechaDesde inclusiva, fechaHasta + 1 día)", obs="Incluye ambos extremos del rango.", aj=None),
    dict(id="CDP-FAC-9", hu="FAC-HU-002", st="A",
         ev=f"{FR} BuscarConFiltros() línea 60: NumeroFactura.Contains(...)",
         obs="La búsqueda por número es parcial (Contains), no exacta: con un texto parcial devuelve varias facturas.",
         aj=dict(
             C="Verificar que la búsqueda por número de factura encuentre la factura (coincidencia parcial)",
             E="1. Ingresar a Facturación > Facturas.\n2. Digitar el número completo de la factura y Buscar.\n3. Repetir digitando solo una parte del número.",
             F="Con el número completo se muestra la factura buscada; con una parte del número se muestran todas las facturas cuyo número contiene ese texto.")),
    dict(id="CDP-FAC-10", hu="FAC-HU-002", st="C", ev=f"{FVI} línea 86: 'No se encontraron facturas con esos criterios.'", obs="", aj=None),
    dict(id="CDP-FAC-11", hu="FAC-HU-003", st="C", ev=f"{FC} CambiarEstado(); {FL} CambiarEstado(); {FR} CambiarEstado() (+ bitácora)",
         obs="Mensaje: 'El estado de la factura fue actualizado correctamente.' Solo se ofrecen Emitida y Pendiente de Pago.", aj=None),
    dict(id="CDP-FAC-12", hu="FAC-HU-003", st="N",
         ev=f"{FL} CambiarEstado() líneas 37-51; {FVD} líneas 144-146",
         obs="NO existe la validación: CambiarEstado solo valida que el destino sea Emitida/Pendiente de Pago y distinto del actual. Una factura Pagada puede pasar a Emitida o Pendiente de Pago (el botón se muestra en facturas activas pagadas) y queda con saldo 0 en estado no pagado. Falta bloquear el cambio cuando Estado = Pagada.",
         aj=None),
    dict(id="CDP-FAC-13", hu="FAC-HU-003", st="C", ev=f"{FR} CambiarEstado(): solo modifica Estado", obs="", aj=None),
    dict(id="CDP-FAC-14", hu="FAC-HU-004", st="C", ev=f"{FL} RegistrarPago(); {FR} RegistrarPago() (saldo 0 → Pagada)",
         obs="El pago también se permite desde Emitida; el estado pasa automáticamente a Pagada o Pendiente de Pago.", aj=None),
    dict(id="CDP-FAC-15", hu="FAC-HU-004", st="C", ev=f"{FR} RegistrarPago() líneas 176-179", obs="", aj=None),
    dict(id="CDP-FAC-16", hu="FAC-HU-004", st="C", ev=f"{FL} ObtenerPagosPorFactura(); {FVD} tabla de pagos (Fecha, Monto, Forma de pago, Referencia)", obs="", aj=None),
    dict(id="CDP-FAC-17", hu="FAC-HU-004", st="C", ev=f"{FL} RegistrarPago() líneas 176-180",
         obs="Mensajes: 'El monto debe ser mayor a cero.' y 'El monto excede el saldo pendiente (₡X).'", aj=None),
    dict(id="CDP-FAC-18", hu="FAC-HU-005", st="A",
         ev=f"{FC} CambiarActiva() [Authorize Administrador]; {FL} Inactivar(); {FR} CambiarActiva() (bitácora con Motivo)",
         obs="La pantalla es 'Inactivar factura' (botón en listado/detalle). Al inactivar, Activa = false y Estado = Anulada; el motivo es obligatorio y queda en BitacoraAuditoria con usuario, IP y fecha. La factura no se borra.",
         aj=dict(
             E="1. Buscar la factura en Facturación > Facturas.\n2. Presionar Inactivar factura.\n3. Escribir el motivo del cambio (obligatorio).\n4. Confirmar.",
             F="El sistema marca la factura como inactiva y en estado Anulada, muestra \"La factura fue inactivada y quedó en estado Anulada.\", guarda motivo, usuario y fecha en la bitácora y no elimina la factura; si no se indica motivo muestra \"Debe indicar el motivo del cambio.\"")),
    dict(id="CDP-FAC-19", hu="FAC-HU-005", st="C",
         ev=f"{FC} CambiarActiva() [Authorize(Roles = Administrador)]; clase [Authorize(Administrador, Contador, Gerente)]; {FVI} línea 162",
         obs="Contador: no ve el botón y por URL recibe Acceso denegado. Vendedor: no tiene acceso al módulo de Facturación.", aj=None),
    dict(id="CDP-FAC-20", hu="FAC-HU-005", st="A",
         ev=f"{FC} Index(incluirInactivas) y Details(); {FL} ObtenerMotivoAnulacion()",
         obs="No hay filtro 'por estado Inactiva': el Administrador marca la casilla 'Incluir facturas inactivas (anuladas)'. El detalle muestra banner de anulada con motivo y la lista de pagos; no hay una vista de historial de cambios de estado (queda en BitacoraAuditoria, sin pantalla). La tabla HistorialEstadoFactura existe en BD pero no se usa.",
         aj=dict(
             E="1. Inactivar la factura.\n2. En Facturación > Facturas marcar 'Incluir facturas inactivas (anuladas)' y buscar.\n3. Abrir el detalle de la factura y revisar datos, motivo de anulación y pagos.",
             F="La factura aparece en estado Anulada; su detalle conserva datos, montos y pagos registrados y muestra el aviso de factura anulada con el motivo; no se pierde información.")),
]

PLANILLA = [
    dict(id="CDP-PLA-1", hu="PLA-HU-001", st="A",
         ev=f"{EC} Edit(); {EVE} líneas 130-152; {ER} Actualizar()",
         obs="No existe un 'registro salarial' en Planilla: salario base, tipo de pago y jornada se capturan en Empleados > Editar (el formulario Crear empleado no tiene sección salarial). Solo el Administrador tiene acceso.",
         aj=dict(
             E="1. Ingresar a Empleados.\n2. Presionar Editar en un empleado activo.\n3. Ingresar salario base, tipo de pago (Mensual/Quincenal/Semanal/Por hora) y jornada (Diurna/Nocturna/Mixta).\n4. Guardar.\n5. Volver a Editar y verificar los datos.",
             F="El sistema muestra \"La información del empleado fue actualizada correctamente.\" y al volver a editar se ven los datos salariales guardados.")),
    dict(id="CDP-PLA-2", hu="PLA-HU-001", st="N",
         ev=f"{EM} (SalarioBase sin [Range]/[Required]); {EVE} línea 130 (solo min=\"0\" en HTML)",
         obs="No hay validación de servidor: salario 0 se acepta; el negativo solo lo frena el atributo HTML min=0 del navegador. Falta validar SalarioBase > 0 en modelo/lógica.",
         aj=None),
    dict(id="CDP-PLA-3", hu="PLA-HU-003", st="A",
         ev=f"{PC} RegistrarHoras(); {PL} RegistrarHoras(); {PVD} formulario 'Registrar horas de un empleado'",
         obs="Las horas ordinarias se registran dentro del período de planilla (Planilla > Detalle del período), junto con el salario mensual de referencia y las horas extra; al registrar se calcula todo el detalle. Las horas ordinarias se guardan pero no intervienen en el cálculo.",
         aj=dict(
             D="Usuario Contador autenticado. Período de planilla creado en estado Borrador. Empleado activo sin horas en ese período.",
             E="1. Ingresar a Planilla y abrir el período (Detalle).\n2. En 'Registrar horas de un empleado' seleccionar el empleado.\n3. Ingresar salario mensual de referencia, horas ordinarias y horas extra.\n4. Presionar Registrar.\n5. Revisar la fila del empleado en la tabla del período.",
             F="El sistema muestra \"Horas registradas y salario bruto calculado correctamente.\" y la tabla del período muestra las horas ordinarias del empleado.")),
    dict(id="CDP-PLA-4", hu="PLA-HU-004", st="N",
         ev=f"{PVM} (un solo campo HorasExtra); {PL} Calcular()",
         obs="No existe diferenciación por tipo (diurna/nocturna/mixta): hay un único campo de horas extra con un único factor (PorcentajeHoraExtra = 1.5).",
         aj=None),
    dict(id="CDP-PLA-5", hu="PLA-HU-005", st="A",
         ev=f"{PL} Calcular() líneas 378-395",
         obs="Fórmula real: Bruto = SalarioMensual + (SalarioMensual / HorasMes) × Factor × HorasExtra, con HorasMes = 240 y Factor = 1.5 (parámetros vigentes a la fecha de inicio del período). El bruto usa el salario MENSUAL completo aunque el período sea semanal o quincenal, y no usa las horas ordinarias.",
         aj=dict(
             D="Usuario Contador autenticado. Período en Borrador. Parámetros HorasMes y PorcentajeHoraExtra vigentes a la fecha del período.",
             E="1. En el Detalle del período registrar al empleado con salario mensual de referencia y horas extra.\n2. Revisar Salario base, Monto horas extra y Salario bruto.\n3. Comparar con: salario mensual + (salario mensual / HorasMes) × PorcentajeHoraExtra × horas extra.",
             F="El monto de horas extra y el salario bruto coinciden con la fórmula (menos el rebajo por incapacidad si lo hubiera).")),
    dict(id="CDP-PLA-6", hu="PLA-HU-006", st="C",
         ev=f"{PL} CalcularDeducciones() líneas 397-423",
         obs="CCSS = bruto × PorcentajeCCSS (10.67%, solo la cuota obrera; la patronal no se calcula). Renta por tramos (RentaTramo1..4 Piso/Porc).",
         aj=None),
    dict(id="CDP-PLA-7", hu="PLA-HU-007", st="N",
         ev=f"{PL} CalcularDeduccionesInternas() líneas 438-451; DeduccionesController Asignar()",
         obs="La aplicación de deducciones internas (monto fijo o %) sí existe, pero NO hay límite, alerta ni tope: se suman todas sin restricción. NumeroCuotas y MontoTotal de EmpleadoDeduccion no se usan en el cálculo.",
         aj=None),
    dict(id="CDP-PLA-8", hu="PLA-HU-008", st="C", ev=f"{PL} RegistrarHoras(): SalarioNeto = bruto − (CCSS + renta + internas)", obs="", aj=None),
    dict(id="CDP-PLA-9", hu="PLA-HU-010", st="N",
         ev=f"{PC} Create(); {PL} CrearPeriodo(); {PR} CrearPeriodo()",
         obs="Crear el período sí existe (tipo Quincenal/Semanal/Mensual, fechas manuales, estado Borrador), pero NO hay control de duplicados (ni en lógica ni UNIQUE en BD) y el rango de fechas no se calcula según el tipo.",
         aj=None),
    dict(id="CDP-PLA-10", hu="PLA-HU-016", st="A",
         ev=f"{AL} CalcularPorAnio(); AguinaldoController Index(anio)",
         obs="El aguinaldo se calcula para TODOS los empleados de un año (del 1/dic año-1 al 30/nov) como suma de salarios brutos de los detalles de planilla / 12. No se selecciona empleado ni se usa la fecha de ingreso: la proporcionalidad sale de que solo hay planillas desde que ingresó. Es solo consulta (no se guarda).",
         aj=dict(
             D="Usuario Contador autenticado. Empleado con menos de un año, con detalles de planilla registrados desde su ingreso.",
             E="1. Ingresar a Aguinaldo.\n2. Seleccionar el año y consultar.\n3. Ubicar al empleado en la tabla.\n4. Comparar con la suma de sus salarios brutos en planilla (dic año anterior – nov) / 12.",
             F="El sistema muestra al empleado con su total de salario bruto del período y aguinaldo = total / 12, proporcional a las planillas registradas desde su ingreso.")),
    dict(id="CDP-PLA-11", hu="PLA-HU-001", st="N",
         ev=f"{EM} (SalarioBase, TipoPago, JornadaLaboral sin [Required]); {EVE}",
         obs="Los campos salariales son opcionales: se puede guardar sin salario, tipo de pago o jornada. Falta la validación de obligatoriedad.",
         aj=None),
    dict(id="CDP-PLA-12", hu="PLA-HU-002", st="C",
         ev=f"{ER} Actualizar() líneas 109-125 (SalarioHistorial con FechaCambio y UsuarioResponsable)",
         obs="Se hace en Empleados > Editar; el historial se crea solo si cambian salario, tipo de pago o jornada. El usuario queda registrado como su correo.", aj=None),
    dict(id="CDP-PLA-13", hu="PLA-HU-002", st="A",
         ev=f"{EC} HistorialSalario(); PROmaderas/Views/Empleados/HistorialSalario.cshtml",
         obs="El historial guarda una fila con los valores NUEVOS en cada cambio (salario, tipo de pago, jornada, fecha, responsable). No hay columnas 'valor anterior / valor nuevo': el anterior se deduce de la fila siguiente. Orden: más reciente primero.",
         aj=dict(
             E="1. Ingresar a Empleados.\n2. Abrir el Historial salarial del empleado.\n3. Revisar los registros.",
             F="El sistema muestra cada cambio con fecha, salario base, tipo de pago, jornada y responsable, ordenados del más reciente al más antiguo.")),
    dict(id="CDP-PLA-14", hu="PLA-HU-003", st="A",
         ev=f"{PVM} [Range(0, ...)] en HorasOrdinarias; {PVD} línea 118 (max=\"744\" solo HTML)",
         obs="Las horas negativas se rechazan en servidor ('Las horas ordinarias no pueden ser negativas.'). El máximo (744) solo existe como atributo HTML; el servidor no valida máximo.",
         aj=dict(
             E="1. Abrir el Detalle del período.\n2. En 'Registrar horas de un empleado' ingresar horas ordinarias negativas y presionar Registrar.\n3. Repetir con más de 744 horas.",
             F="Con horas negativas el formulario no se envía (validación del navegador) o el sistema muestra \"Las horas ordinarias no pueden ser negativas.\"; con más de 744 el navegador impide enviar el formulario. No se registra el detalle.")),
    dict(id="CDP-PLA-15", hu="PLA-HU-003", st="A",
         ev=f"{PVD} líneas 6 y 92-95 (empleadosSinRegistrar); {PC} EditarHoras()",
         obs="No hay alerta ni confirmación de sobrescritura: el combo solo ofrece empleados SIN horas en el período. Para cambiar horas se usa 'Editar horas' (solo en Borrador), que recalcula el mismo registro.",
         aj=dict(
             C="Evitar registrar dos veces las horas de un empleado en el mismo período y permitir corregirlas.",
             E="1. Abrir el Detalle del período.\n2. Verificar que el empleado con horas no aparece en el combo de 'Registrar horas'.\n3. En su fila presionar Editar horas, cambiar la cantidad y presionar Recalcular y guardar.",
             F="El empleado ya registrado no se puede volver a seleccionar; al editar, el sistema muestra \"Horas actualizadas y salario recalculado correctamente.\" y actualiza el mismo registro sin crear uno nuevo.")),
    dict(id="CDP-PLA-16", hu="PLA-HU-004", st="N", ev=f"{PVM}", obs="No existe el campo 'tipo de hora extra'.", aj=None),
    dict(id="CDP-PLA-17", hu="PLA-HU-004", st="C", ev=f"{PL} Calcular() (FactorHoraExtra = parámetro 'PorcentajeHoraExtra' = 1.5, HorasMes = 240)",
         obs="Valor hora = salario mensual / HorasMes.", aj=None),
    dict(id="CDP-PLA-18", hu="PLA-HU-005", st="A",
         ev=f"{PL} Calcular()",
         obs="Con 0 horas extra el bruto = salario mensual de referencia (no un 'salario base del período'); la columna Monto horas extra muestra ₡0,00.",
         aj=dict(
             F="El salario bruto es igual al salario mensual de referencia ingresado y el monto de horas extra es ₡0,00.")),
    dict(id="CDP-PLA-19", hu="PLA-HU-005", st="N",
         ev=f"{PVM} (HorasOrdinarias decimal, default 240); {PL} Calcular() no usa horas ordinarias",
         obs="No existe la validación: se puede calcular con 0 horas ordinarias y el cálculo no depende de ellas.", aj=None),
    dict(id="CDP-PLA-20", hu="PLA-HU-006", st="C", ev=f"{PL} CalcularDeducciones(): si bruto ≤ RentaTramo1Piso (₡929 000) la renta es 0", obs="", aj=None),
    dict(id="CDP-PLA-21", hu="PLA-HU-019", st="C",
         ev=f"{PL} RegistrarHoras()/ActualizarHoras(): parámetros resueltos a periodo.FechaInicio; montos persistidos en PlanillaDetalle",
         obs="El nuevo % se configura como nueva versión con fecha de vigencia en Parámetros de planilla.", aj=None),
    dict(id="CDP-PLA-22", hu="PLA-HU-008", st="N", ev=f"{PL} RegistrarHoras(): SalarioNeto = bruto − totalDed sin validación",
         obs="Se guarda un neto negativo sin advertencia. Falta la validación.", aj=None),
    dict(id="CDP-PLA-23", hu="PLA-HU-009", st="C", ev=f"{PVD} tabla del período (bruto, incapacidad, vacaciones, CCSS, renta, internas, total, neto)",
         obs="El desglose está en la tabla del Detalle del período (una fila por empleado), no en una pantalla aparte.", aj=None),
    dict(id="CDP-PLA-24", hu="PLA-HU-009", st="N", ev=f"{PVD}; {PC} Details()", obs="La tabla del período no tiene filtro por nombre o cédula.", aj=None),
    dict(id="CDP-PLA-25", hu="PLA-HU-009", st="A",
         ev=f"{PVD} línea 380 'Aún no hay horas registradas en este período.'",
         obs="No hay pantalla 'Desglose de planilla' con selector de período: se abre el período en Planilla. Si no tiene detalles muestra el mensaje indicado. Un período no creado simplemente no aparece en la lista.",
         aj=dict(
             D="Usuario Contador autenticado. Período de planilla creado sin horas registradas.",
             E="1. Ingresar a Planilla.\n2. Abrir el período sin registros.",
             F="El sistema muestra \"Aún no hay horas registradas en este período.\"")),
    dict(id="CDP-PLA-26", hu="PLA-HU-011", st="A",
         ev=f"{PC} CambiarEstado(); {PL} CambiarEstadoPeriodo(); {PR} CambiarEstadoPeriodo() (recibe ContextoAuditoria pero no lo usa)",
         obs="El cambio de estado existe (combo + Aplicar), pero NO se guarda historial de estados ni bitácora con usuario y fecha. No hay pantalla de historial.",
         aj=dict(
             E="1. Abrir el período en Planilla.\n2. En 'Cambiar estado del período' elegir Revisada y presionar Aplicar.\n3. Repetir con Aprobada y luego Pagada.",
             F="En cada cambio el sistema muestra \"El período ahora está en estado '<estado>'.\" y el estado se actualiza en el listado. (No existe historial de estados.)")),
    dict(id="CDP-PLA-27", hu="PLA-HU-011", st="N", ev=f"{PL} CambiarEstadoPeriodo() líneas 53-59",
         obs="No hay validación de flujo: solo se verifica que el estado sea uno de los 4 válidos. Borrador → Pagada se permite directamente.", aj=None),
    dict(id="CDP-PLA-28", hu="PLA-HU-011", st="A",
         ev=f"{PVD} líneas 86 y 389 (formularios ocultos si Pagada), 308 (editar solo en Borrador)",
         obs="El bloqueo es solo visual: con estado Pagada se ocultan 'Cambiar estado' y 'Registrar horas', y Editar/Eliminar horas solo aparecen en Borrador. No hay mensaje de 'planilla cerrada' y el servidor no valida el estado (CambiarEstado/RegistrarHoras/EditarHoras por POST directo sí se ejecutan).",
         aj=dict(
             E="1. Abrir un período en estado Pagada.\n2. Buscar la opción 'Cambiar estado del período'.\n3. Buscar las opciones Registrar horas / Editar horas.",
             F="El sistema no muestra las opciones de cambiar estado, registrar, editar ni eliminar horas; la planilla queda en solo lectura.")),
    dict(id="CDP-PLA-29", hu="PLA-HU-012", st="A",
         ev=f"{VL} ArmarSaldo() y CalcularMesesCompletos(); {EVE} (SaldoVacacionesInicial)",
         obs="Los días acumulados NO se registran manualmente: se calculan solos = SaldoVacacionesInicial + meses completos desde FechaIngreso × DiasVacacionesPorMes (1). Lo único editable es el saldo inicial en Empleados > Editar.",
         aj=dict(
             C="Verificar el cálculo automático de días de vacaciones acumulados de un empleado.",
             D="Usuario Administrador autenticado. Empleado activo con fecha de ingreso y saldo de vacaciones inicial conocidos. Parámetro DiasVacacionesPorMes vigente.",
             E="1. Ingresar a Vacaciones.\n2. Ubicar al empleado.\n3. Comparar Acumuladas con: saldo inicial + meses completos trabajados × DiasVacacionesPorMes.",
             F="El sistema muestra días acumulados, disfrutados y saldo disponible calculados con la fórmula; sin fecha de ingreso muestra '—'.")),
    dict(id="CDP-PLA-30", hu="PLA-HU-012", st="C", ev=f"{VL} Registrar(); VacacionesController (Administrador)", obs="Se registra con fechas y días digitados (admite 0.5).", aj=None),
    dict(id="CDP-PLA-31", hu="PLA-HU-012", st="C", ev=f"{VL} Registrar() líneas 175-178",
         obs="Mensaje: 'El empleado tiene X día(s) de saldo disponible y se están registrando Y día(s). No se puede dejar el saldo en negativo.'", aj=None),
    dict(id="CDP-PLA-32", hu="PLA-HU-013", st="A",
         ev=f"{PL} CalcularVacaciones() líneas 308-366; {PVD} columna Vacaciones",
         obs="El sistema calcula días de vacaciones del período y un monto = (salario mensual / 30) × días, y lo muestra en la columna Vacaciones, pero ese monto NO se suma ni se resta del bruto ni del neto (es informativo: el salario mensual ya lo cubre).",
         aj=dict(
             E="1. En el Detalle del período registrar las horas del empleado.\n2. Revisar la columna Vacaciones.\n3. Verificar que el salario bruto no cambia por las vacaciones.",
             F="La columna Vacaciones muestra los días disfrutados en el período, el detalle de fechas y el monto (salario mensual / 30 × días) como dato informativo; el salario bruto y el neto no varían por ese concepto.")),
    dict(id="CDP-PLA-33", hu="PLA-HU-013", st="A",
         ev=f"{PL} CalcularVacaciones(); {VL} CalcularDiasDentroPeriodo()",
         obs="El monto proporcional se calcula (salario diario = salario mensual / 30) pero es informativo, no se 'paga' en el neto.",
         aj=dict(
             E="1. En el Detalle del período registrar las horas del empleado.\n2. Revisar la columna Vacaciones.\n3. Comparar el monto con (salario mensual / 30) × 0.5.",
             F="La columna Vacaciones muestra 0,50 día(s) y un monto igual a (salario mensual / 30) × 0.5, como dato informativo.")),
    dict(id="CDP-PLA-34", hu="PLA-HU-014", st="A",
         ev=f"{IL} Registrar(); PROmaderas/Models/RegistrarIncapacidadViewModel.cs",
         obs="Además de tipo, fechas y certificado, la Entidad emisora es obligatoria ('La entidad emisora es obligatoria.'). El certificado no puede repetirse. Tipos: Enfermedad común, Riesgo de trabajo, Licencia por maternidad, Accidente de tránsito, Otro.",
         aj=dict(
             E="1. Ingresar a Incapacidades.\n2. Seleccionar el empleado.\n3. Ingresar tipo, fecha inicio, fecha fin, número de certificado y entidad emisora.\n4. Presionar Guardar incapacidad.",
             F="El sistema almacena la incapacidad asociada al empleado (días calculados de inicio a fin) y la muestra en el listado e historial del empleado.")),
    dict(id="CDP-PLA-35", hu="PLA-HU-014", st="C", ev=f"{PL} CalcularAjusteIncapacidades() líneas 453-626",
         obs="Regla: la empresa paga PorcPatrono % (CCSS 50%) de los primeros DiasPatrono días según tipo/entidad (CCSS, INS, Maternidad); el resto se rebaja del bruto. Se muestra días, monto, pago patronal y rebajo.", aj=None),
    dict(id="CDP-PLA-36", hu="PLA-HU-014", st="C", ev=f"{IL} ValidarFechas() y ExisteTraslape()",
         obs="Mensajes: 'La fecha final no puede ser anterior a la inicial.' / 'Las fechas se traslapan con otra incapacidad activa del empleado.'", aj=None),
    dict(id="CDP-PLA-37", hu="PLA-HU-015", st="A",
         ev=f"{LL} Registrar(); {PL} CalcularAjusteIncapacidades() (TiposIncapacidad.Maternidad)",
         obs="El módulo Licencias solo guarda tipo, fechas, días, con/sin goce y observación: no pide documento, no valida traslapes y NO se usa en planilla. El tratamiento de maternidad en planilla existe solo como tipo de incapacidad 'Licencia por maternidad' (módulo Incapacidades).",
         aj=dict(
             D="Usuario Administrador (Licencias) y Contador (Incapacidades) autenticados. Empleada activa con certificado de maternidad. Parámetros IncapacidadMaternidad* vigentes.",
             E="1. Ingresar a Licencias y registrar tipo Maternidad con fechas.\n2. Ingresar a Incapacidades y registrar tipo 'Licencia por maternidad' con fechas, certificado y entidad emisora.\n3. Registrar las horas de la empleada en el período y revisar la columna Incapacidad.",
             F="La licencia queda registrada en Licencias (solo informativa). En planilla, la incapacidad por maternidad aplica los días y porcentaje patronal configurados en IncapacidadMaternidadDiasPatrono / PorcPatrono.")),
    dict(id="CDP-PLA-38", hu="PLA-HU-016", st="A",
         ev=f"{AL} CalcularPorAnio(); PROmaderas.AccesoADatos/Aguinaldo/AguinaldoRepositorio.cs",
         obs="No se selecciona empleado ni se 'ejecuta' el cálculo: se consulta un año y se listan todos los empleados. Fuente: salarios BRUTOS de planilla con período iniciado entre 1/dic del año anterior y 30/nov.",
         aj=dict(
             D="Usuario Contador autenticado. Empleado con planillas registradas de diciembre del año anterior a noviembre.",
             E="1. Ingresar a Aguinaldo.\n2. Seleccionar el año y consultar.\n3. Ubicar al empleado.\n4. Comparar con la suma de sus salarios brutos de planilla del período / 12.",
             F="El sistema muestra el total de salario bruto del período y el aguinaldo igual a ese total dividido entre 12.")),
    dict(id="CDP-PLA-39", hu="PLA-HU-016", st="N", ev=f"{AL} CalcularPorAnio()",
         obs="No existe detección de meses faltantes ni opción de guardar el cálculo: el aguinaldo es solo consulta.", aj=None),
    dict(id="CDP-PLA-40", hu="PLA-HU-017", st="C", ev=f"{LQ} Calcular()/CalcularDesglose(); {MS}",
         obs="Preaviso 30 días, cesantía 19.5 días/año tope 8 años, vacaciones = saldo a la fecha de salida, aguinaldo proporcional desde planillas. Requiere planillas en el período, salario base y fecha de ingreso.", aj=None),
    dict(id="CDP-PLA-41", hu="PLA-HU-017", st="C", ev=f"{MS} GeneraCesantia()/GeneraPreaviso()",
         obs="Renuncia: sin preaviso ni cesantía; muestra vacaciones y aguinaldo proporcional.", aj=None),
    dict(id="CDP-PLA-42", hu="PLA-HU-018", st="A",
         ev=f"{PIL} Registrar(); {PIC} Create()",
         obs="La póliza se registra con número, tipo, aseguradora, fecha de inicio y vencimiento, monto asegurado y prima, y se asocia a uno o varios empleados. No hay un campo 'cobertura' (equivale a Monto asegurado). Número de póliza único.",
         aj=dict(
             E="1. Ingresar a Pólizas INS > Registrar póliza.\n2. Ingresar número, tipo, aseguradora, fecha de inicio, fecha de vencimiento, monto asegurado y prima.\n3. Seleccionar el/los empleados cubiertos.\n4. Presionar Guardar póliza.",
             F="El sistema almacena la póliza en estado Activa, asociada a los empleados seleccionados.")),
    dict(id="CDP-PLA-43", hu="PLA-HU-018", st="A",
         ev=f"{PIC} Index() → ObtenerProximasAVencer(30); PROmaderas/Views/PolizasINS/Index.cshtml línea 55",
         obs="La alerta se muestra solo en la pantalla Pólizas del INS, con un plazo fijo de 30 días en código (no configurable). No hay notificaciones.",
         aj=dict(
             D="Usuario Contador autenticado. Póliza activa con vencimiento dentro de los próximos 30 días.",
             E="1. Ingresar a Pólizas INS.\n2. Revisar el aviso de pólizas próximas a vencer.",
             F="La pantalla muestra un aviso con las pólizas que vencen en los próximos 30 días.")),
    dict(id="CDP-PLA-44", hu="PLA-HU-018", st="A",
         ev=f"{PL} RegistrarHoras() líneas 130-149; {PVD} líneas 139 y 290-301",
         obs="La alerta aparece al registrar las horas del empleado en el período (no al 'generar' la planilla): columna Póliza INS y aviso con el texto 'El empleado no cuenta con una póliza del INS vigente para todo el período...'. No bloquea el cálculo.",
         aj=dict(
             E="1. Abrir el Detalle del período.\n2. Registrar las horas del empleado con póliza vencida.\n3. Revisar la columna Póliza INS y el aviso del período.",
             F="El sistema marca al empleado sin póliza vigente y muestra \"El empleado no cuenta con una póliza del INS vigente para todo el período del <inicio> al <fin>.\"")),
    dict(id="CDP-PLA-45", hu="PLA-HU-019", st="A",
         ev=f"{PPL} CrearNuevaVersion(); ParametrosController (Administrador)",
         obs="No se 'modifica' un parámetro: se crea una Nueva versión con valor, fecha de inicio de vigencia (posterior a la vigente) y motivo obligatorio; la versión anterior se cierra un día antes.",
         aj=dict(
             E="1. Ingresar a Parámetros de planilla.\n2. En el parámetro presionar Nueva versión.\n3. Ingresar nuevo valor, fecha de inicio de vigencia y motivo.\n4. Presionar Crear versión.\n5. Registrar horas en un período que inicie después de esa fecha y revisar el valor aplicado.",
             F="El sistema crea la nueva versión vigente desde la fecha indicada, cierra la anterior y los cálculos de períodos posteriores usan el nuevo valor.")),
    dict(id="CDP-PLA-46", hu="PLA-HU-019", st="A",
         ev=f"{PPL} ValidarValor(); PROmaderas/Models/NuevaVersionParametroViewModel.cs [Range(0, max)]",
         obs="Solo se rechazan valores negativos o no numéricos. NO hay tope de 100 para porcentajes (un 150 se guarda). Brecha frente a la HU.",
         aj=dict(
             E="1. Ingresar a Parámetros de planilla > Nueva versión.\n2. Ingresar un valor negativo e intentar guardar.\n3. Repetir con un valor con letras.",
             F="El sistema muestra \"El valor no puede ser negativo.\" (o el error de valor no numérico) y no guarda la versión.")),
    dict(id="CDP-PLA-47", hu="PLA-HU-019", st="C",
         ev=f"{PL} ActualizarHoras() (recalcula con parámetros a periodo.FechaInicio); montos persistidos en PlanillaDetalle",
         obs="Los montos quedan guardados; al recalcular (Editar horas, solo en Borrador) se usan los parámetros vigentes en la fecha del período.", aj=None),
    dict(id="CDP-PLA-48", hu="PLA-HU-020", st="C", ev=f"{HPC} Index(idEmpleado); PROmaderas.AccesoADatos/HistorialPagos/HistorialPagosRepositorio.cs",
         obs="Muestra todos los detalles de planilla del empleado (cualquier estado del período, no solo Pagada) con bruto, deducciones y neto.", aj=None),
    dict(id="CDP-PLA-49", hu="PLA-HU-020", st="N", ev=f"{HPC} Index(int? idEmpleado)", obs="No existe filtro por rango de fechas.", aj=None),
    dict(id="CDP-PLA-50", hu="PLA-HU-021", st="A",
         ev=f"{REC} ExportarPlanillaExcel()/ExportarPlanillaPdf(); {REL} GenerarPlanillaExcel()",
         obs="No hay reporte en pantalla ni selección de período: Reportes > Planilla solo exporta a Excel/PDF TODOS los detalles de todos los períodos (empleado, período, salario base, horas extra, bruto, deducciones, neto), sin totales.",
         aj=dict(
             D="Usuario Contador autenticado. Existen detalles de planilla registrados.",
             E="1. Ingresar a Reportes.\n2. En Planilla presionar Excel.\n3. Abrir el archivo y comparar con los detalles de los períodos.",
             F="Se descarga Planilla_aaaammdd.xlsx con una fila por empleado y período: salario base, monto horas extra, bruto, total deducciones y neto, iguales a los de planilla.")),
    dict(id="CDP-PLA-51", hu="PLA-HU-021", st="N", ev=f"{REL} GenerarPlanillaExcel()/Pdf()",
         obs="No existe reporte de deducciones legales: el reporte solo trae el total de deducciones, sin CCSS ni renta por separado.", aj=None),
    dict(id="CDP-PLA-52", hu="PLA-HU-021", st="A",
         ev=f"{REC} ExportarPlanillaExcel()/ExportarPlanillaPdf()",
         obs="La exportación existe (Excel y PDF) pero directamente desde Reportes, sin un reporte generado previamente en pantalla.",
         aj=dict(
             D="Usuario Contador autenticado. Existen detalles de planilla registrados.",
             E="1. Ingresar a Reportes.\n2. En Planilla presionar Excel y luego PDF.\n3. Abrir ambos archivos.",
             F="Se descargan Planilla_aaaammdd.xlsx y Planilla_aaaammdd.pdf con los datos de todos los detalles de planilla.")),
]

SIN_CASO = {
    "Facturación": [
        ("Reactivar factura inactiva (recalcula estado y bloquea si la orden ya tiene otra factura activa)", f"{FL} Reactivar(), BuscarImpedimentoReactivacion()"),
        ("Aviso previo al inactivar una factura con pagos registrados", f"{FC} ArmarCambiarActivaVm(); Views/Facturacion/CambiarActiva.cshtml"),
        ("Pago no permitido sobre factura inactiva ('No se puede registrar el pago de una factura inactiva.')", f"{FL} RegistrarPago()"),
        ("Catálogo de formas de pago (Efectivo, Transferencia, Cheque, SINPE Móvil, Tarjeta) y campo Referencia", "PROmaderas.Abstracciones/Catalogos/FormasPago.cs"),
        ("Rol Gerente: solo consulta de facturas (no emite, no paga, no cambia estado)", f"{FC} atributos [Authorize]"),
        ("Exportación de facturas a Excel/PDF", f"{REC} ExportarFacturasExcel/Pdf()"),
        ("Paginación del listado (10 por página)", f"{FC} Index()"),
    ],
    "Planilla": [
        ("Eliminar período (solo en Borrador)", f"{PL} EliminarPeriodo()"),
        ("Editar / eliminar horas de un empleado dentro del período (solo en Borrador)", f"{PC} EditarHoras(), EliminarDetalle()"),
        ("Error explícito si falta un parámetro vigente para la fecha del período", f"{PL} Obtener()"),
        ("Saldo de vacaciones inicial (migración) editable en Empleados", f"{EM} SaldoVacacionesInicial"),
        ("Anular vacación con motivo (con bitácora)", f"{VL} Anular()"),
        ("Bloqueo de vacaciones si el empleado no tiene fecha de ingreso", f"{VL} Registrar()"),
        ("Certificado de incapacidad duplicado / anular incapacidad / historial por empleado", f"{IL} Registrar(), Anular(), ObtenerHistorialEmpleado()"),
        ("Pólizas: desactivar, asignar/excluir empleados, historial por empleado, número duplicado", f"{PIL}"),
        ("Parámetros: crear parámetro, historial de versiones, anular versión con motivo", f"{PPL} Crear(), AnularVersion(), ObtenerHistorial()"),
        ("Liquidación: guardar con 'otros montos', anular con motivo, bloquear segunda liquidación activa, empleado inactivo, sin planillas", f"{LQ} Guardar(), Anular(), Validar()"),
        ("Deducciones internas: CRUD de catálogo y asignación a empleado con número de cuotas y monto total", "PROmaderas/Controllers/DeduccionesController.cs"),
        ("Licencias: editar y eliminar (eliminación física)", f"{LL} Actualizar(), Eliminar()"),
        ("Activar / inactivar empleado (excluye de planilla al no aparecer en empleados activos)", f"{EC} CambiarEstado(); {PR} ObtenerEmpleadosActivos()"),
        ("Exportar planilla a PDF", f"{REL} GenerarPlanillaPdf()"),
    ],
}
