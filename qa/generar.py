# -*- coding: utf-8 -*-
import os, sys
from copy import copy
import openpyxl
from openpyxl.comments import Comment

sys.path.insert(0, os.path.dirname(__file__))
from trazabilidad_data import FACTURACION, PLANILLA, SIN_CASO

SRC = r"C:\Users\Yasser Mora\Downloads\QA02-Casos_de_Pruebas.xlsx"
ROOT = r"C:\Users\Yasser Mora\source\repos\Matt88777\Sistema_Integral_PROmaderas"
OUT_XLSX = os.path.join(ROOT, "QA02-Casos_de_Pruebas_revisado.xlsx")
OUT_MD = os.path.join(ROOT, "TRAZABILIDAD_QA.md")

ETQ = {"C": "✅ CUBIERTO", "A": "⚠️ AJUSTAR", "N": "❌ NO IMPLEMENTADO"}


def archivo_principal(ev):
    # Primer archivo citado en la evidencia -> solo el nombre del archivo.
    primero = ev.split(";")[0].split(" ")[0]
    return os.path.basename(primero)


def conteo(casos):
    return {k: sum(1 for c in casos if c["st"] == k) for k in "CAN"}


# ───────────────────────────── Excel ─────────────────────────────
wb = openpyxl.load_workbook(SRC)
cols = {"C": 3, "D": 4, "E": 5, "F": 6}
for hoja, casos, fila_enc in (("CDP Facturacion", FACTURACION, 6), ("CDP Planilla", PLANILLA, 2)):
    ws = wb[hoja]
    por_id = {c["id"]: c for c in casos}
    enc_ref = ws.cell(fila_enc, 10)                      # J = "Resultado"
    enc = ws.cell(fila_enc, 11)                          # K = nueva columna
    enc.value = "Trazabilidad"
    enc._style = copy(enc_ref._style)
    ws.column_dimensions["K"].width = 45
    vistos = set()
    for r in range(fila_enc + 1, ws.max_row + 1):
        cid = ws.cell(r, 2).value
        if cid not in por_id:
            continue
        vistos.add(cid)
        c = por_id[cid]
        # Correcciones solo en los casos AJUSTAR; se deja el texto original en un comentario.
        if c["st"] == "A" and c["aj"]:
            for k, v in c["aj"].items():
                celda = ws.cell(r, cols[k])
                original = celda.value
                if original != v:
                    celda.value = v
                    celda.comment = Comment(f"Texto original:\n{original}", "Revisión QA")
                    celda.comment.width, celda.comment.height = 320, 180
        traza = f"{ETQ[c['st']]} | {c['hu']} | {archivo_principal(c['ev'])}"
        if c["st"] == "N":
            traza += f" | Falta: {c['obs']}"
        elif c["st"] == "A":
            traza += f" | Ajuste: {c['obs']}"
        k = ws.cell(r, 11)
        k.value = traza
        k._style = copy(ws.cell(r, 9)._style)            # estilo de datos de la columna I (sin CF)
        k.alignment = copy(ws.cell(r, 3).alignment)      # mismo ajuste de texto que el escenario
    faltan = set(por_id) - vistos
    assert not faltan, f"{hoja}: no se encontraron {faltan}"
wb.save(OUT_XLSX)

# ───────────────────────────── Markdown ─────────────────────────────
def esc(t):
    return (t or "").replace("|", "\\|").replace("\n", " ")

def tabla(casos):
    out = ["| ID CP | HU | Estado | Evidencia en código | Observación / ajuste propuesto |",
           "|---|---|---|---|---|"]
    for c in casos:
        obs = c["obs"]
        if c["st"] == "A" and c["aj"]:
            partes = []
            nombres = {"C": "Escenario", "D": "Precondiciones", "E": "Pasos", "F": "Resultado esperado"}
            for k, v in c["aj"].items():
                partes.append(f"**{nombres[k]}:** {v}")
            obs = f"{obs}<br>**Redacción propuesta** → " + "<br>".join(partes)
        out.append(f"| {c['id']} | {c['hu']} | {ETQ[c['st']]} | `{esc(c['ev'])}` | {esc(obs)} |")
    return "\n".join(out)

cf, cp = conteo(FACTURACION), conteo(PLANILLA)
tot = {k: cf[k] + cp[k] for k in "CAN"}

md = f"""# Trazabilidad QA – Facturación y Planilla

**Proyecto:** Sistema Integral PROmaderas (.NET 8, capas UI / LógicaDeNegocio / AccesoADatos / Abstracciones)
**Fecha de revisión:** 2026-09-29
**Fuentes:** `QA02-Casos_de_Pruebas.xlsx` (hojas *CDP Facturacion* y *CDP Planilla*) y `AN02 Historias de UsuarioV02-1.xlsx`.
**Método:** revisión estática del código fuente y scripts SQL (no se ejecutó la aplicación ni se modificó código).

> **Nota sobre los archivos de entrada.** Ninguno de los dos Excel estaba en la raíz del repositorio; se leyeron desde `Descargas`.
> El archivo llamado exactamente `AN02_Historias_de_UsuarioV02.xlsx` tiene la hoja *Modulo Facturacion* vacía (plantilla) y solo 5 HU antiguas de Planilla;
> las HU que usan los casos (FAC-HU-001…005 y PLA-HU-001…021) están en **`AN02 Historias de UsuarioV02-1.xlsx`**, que es el que se usó.
> También existe una copia de `QA02-Casos_de_Pruebas.xlsx` en el Escritorio, pero es un borrador anterior (Facturación con casos de login y Planilla con 10 casos); se usó la de `Descargas`.

## 1. Resumen

| Módulo | Casos | ✅ Cubierto | ⚠️ Ajustar | ❌ No implementado |
|---|---|---|---|---|
| Facturación | {len(FACTURACION)} | {cf['C']} | {cf['A']} | {cf['N']} |
| Planilla | {len(PLANILLA)} | {cp['C']} | {cp['A']} | {cp['N']} |
| **Total** | **{len(FACTURACION) + len(PLANILLA)}** | **{tot['C']}** | **{tot['A']}** | **{tot['N']}** |

Criterio: ✅ el software hace lo que el caso prueba · ⚠️ la funcionalidad existe pero el caso no coincide (pantalla, flujo, mensaje, rol, fórmula) · ❌ la funcionalidad o la validación central del caso no existe en el código.

### Hallazgos principales

1. **Transiciones de estado sin control (Factura y Planilla).** Una factura *Pagada* puede volver a *Emitida/Pendiente de Pago* (`FacturacionLogica.CambiarEstado`), y un período de planilla puede ir de *Borrador* a *Pagada* directamente o salir de *Pagada* por POST (`PlanillaLogica.CambiarEstadoPeriodo`). El bloqueo de *Pagada* en planilla es solo visual. Tampoco se registra historial de estados de planilla (el `ContextoAuditoria` se recibe y se ignora en `PlanillaRepositorio.CambiarEstadoPeriodo`).
2. **Salario bruto independiente del tipo de período.** `PlanillaLogica.Calcular` usa el *salario mensual de referencia* completo como base, sea el período semanal, quincenal o mensual; las horas ordinarias se guardan pero no intervienen en el cálculo.
3. **Validaciones de planilla ausentes:** períodos duplicados, neto negativo, tope de deducciones internas, horas extra por tipo (diurna/nocturna/mixta), datos salariales obligatorios y salario > 0 (sin `[Required]`/`[Range]` en `EmpleadoAD`), y porcentajes > 100 en parámetros.
4. **Reportes de planilla limitados.** Solo existe exportación Excel/PDF de todos los detalles, sin selección de período, sin totales, sin desglose CCSS/renta y sin reporte en pantalla. El historial de pagos no filtra por fechas.
5. **Facturación: impuestos fijos y exoneración simplificada.** El IVA del 13% está fijo en el código (controlador y vistas), la exoneración es solo un porcentaje del cliente (sin número ni vigencia) y la búsqueda por número es parcial. La vista previa de `Create` (GET) calcula la exoneración aunque el cliente no esté marcado como exonerado, mientras que el POST sí lo verifica.

## 2. Reconocimiento (Paso 1)

### Estructura de la solución

| Proyecto | Rol | Contenido relevante |
|---|---|---|
| `PROmaderas` (PROmaderas.UI.csproj) | UI MVC + Identity | Controllers, Views, ViewModels (`Models/`), `security/Roles.cs` |
| `PROmaderas.LogicaDeNegocio` | Reglas y cálculos | `Facturacion/`, `Planilla/`, `Vacaciones/`, `Incapacidad/`, `Licencias/`, `Aguinaldo/`, `Liquidaciones/`, `PolizaINS/`, `Parametros/`, `Deducciones/`, `HistorialPagos/`, `Reportes/` |
| `PROmaderas.AccesoADatos` | EF Core (`Contexto`, `ApplicationDbContext`) | Repositorios por módulo, `Auditoria/ConstructorBitacora.cs`, migraciones (`Migrations/`, `Migrations/Negocio/`) |
| `PROmaderas.Abstracciones` | Interfaces, modelos (`*AD`) y catálogos | `Catalogos/EstadosFactura.cs`, `FormasPago.cs`, `ParametrosPlanilla.cs`, `MotivosSalida.cs`, `TiposIncapacidad.cs`, `EstadosVacacion.cs`, `EstadosLiquidacion.cs`, `AccionesAuditoria.cs` |
| `scripts/` y `PROmaderasDB_NEW.sql` | BD | `PROmaderasDB_NEW2.0.sql` (esquema), `PROmaderasDB_SEED.sql`, `PROmaderasDB_SPRINT4.sql`, `PROmaderasDB_SPRINT5.sql` |

**Roles** (`PROmaderas/security/Roles.cs`): Administrador, Gerente, Contador, Operador de Planta, Vendedor, Usuario.

**Estados y restricciones en BD** (`scripts/PROmaderasDB_NEW2.0.sql`):
- `CK_Factura_Estado`: Emitida, Pendiente de Pago, Pagada, Anulada · `UNIQUE(NumeroFactura)` · `PagoFactura.Monto > 0`.
- `CK_PlanillaPeriodo_Estado`: Borrador, Revisada, Aprobada, Pagada (sin UNIQUE por período).
- Vacación, Liquidación, Incapacidad: sin CHECK; los estados viven solo en los catálogos C#.
- Tabla `HistorialEstadoFactura` existe en BD pero **no se usa** en el código (el historial va a `BitacoraAuditoria`).

**Parámetros sembrados** (`ParametroPlanilla`, versionados por vigencia): HorasMes 240 · PorcentajeCCSS 10.67 · PorcentajeHoraExtra 1.5 (factor) · Renta tramos 929 000 / 1 360 000 / 2 392 000 / 4 783 000 con 10/15/20/25 % · DiasVacacionesPorMes 1 · PreavisoDiasPorAnio 30 · CesantiaDiasPorAnio 19.5 · CesantiaTopeAnios 8 · IncapacidadCCSSPorcPatrono 50 · IncapacidadINSPorcPatrono 0.

### Funcionalidades que existen realmente

| Funcionalidad | Roles | Archivo principal |
|---|---|---|
| Emitir factura desde orden (IVA 13% fijo, exoneración por % de cliente, consecutivo FAC-aaaammdd-NNNN) | Admin, Contador | `{FACTURACION[0]['ev'].split(';')[0].split(' ')[0]}` · `FacturacionLogica.Crear` |
| Consultar facturas (cliente, fechas, número parcial, incluir anuladas solo Admin, paginación) | Admin, Contador, Gerente | `FacturacionRepositorio.BuscarConFiltros` |
| Cambiar estado Emitida ↔ Pendiente de Pago (con bitácora) | Admin, Contador | `FacturacionLogica.CambiarEstado` |
| Registrar pagos parciales/totales (estado automático, forma de pago, referencia) | Admin, Contador | `FacturacionLogica.RegistrarPago` |
| Inactivar (→ Anulada) / Reactivar factura con motivo obligatorio | Admin | `FacturacionLogica.Inactivar/Reactivar` |
| Datos salariales e historial salarial del empleado | Admin | `EmpleadoRepositorio.Actualizar`, `EmpleadosController.HistorialSalario` |
| Períodos de planilla (Quincenal/Semanal/Mensual) y estados Borrador→Pagada | Admin, Contador | `PlanillaController`, `PlanillaLogica.CrearPeriodo/CambiarEstadoPeriodo` |
| Registro de horas por empleado con cálculo de bruto, CCSS, renta, deducciones internas, neto, incapacidad, vacaciones y póliza INS | Admin, Contador | `PlanillaLogica.RegistrarHoras/ActualizarHoras` |
| Deducciones internas (monto o %) y asignación a empleados | Admin, Contador | `DeduccionesController`, `PlanillaLogica.CalcularDeduccionesInternas` |
| Vacaciones: saldo automático, registro de disfrutadas, anulación | Admin | `VacacionLogica` |
| Incapacidades (tipos, certificado único, traslapes, ajuste patronal en planilla) | Admin, Contador | `IncapacidadLogica`, `PlanillaLogica.CalcularAjusteIncapacidades` |
| Licencias (registro informativo, no afecta planilla) | Admin | `LicenciaLogica` |
| Aguinaldo por año (suma de brutos / 12, solo consulta) | Admin, Contador | `AguinaldoLogica.CalcularPorAnio` |
| Liquidación (vacaciones, aguinaldo proporcional, preaviso, cesantía, otros montos, anulación) | Admin, Contador | `LiquidacionLogica` |
| Pólizas INS (registro multiempleado, alerta 30 días, cobertura en planilla) | Admin, Contador | `PolizaINSLogica`, `PolizasINSController` |
| Parámetros de planilla versionados por vigencia | Admin | `ParametroPlanillaLogica` |
| Historial de pagos por empleado | Admin, Contador | `HistorialPagosController` |
| Exportación de planilla Excel/PDF | Admin, Gerente, Contador | `ReportesExportLogica.GenerarPlanillaExcel/Pdf` |

## 3. Trazabilidad caso por caso (Paso 2)

### 3.1 Facturación (CDP-FAC-1 a 20)

{tabla(FACTURACION)}

### 3.2 Planilla (CDP-PLA-1 a 52)

{tabla(PLANILLA)}

## 4. Funcionalidades del código sin caso de prueba

"""
for modulo, items in SIN_CASO.items():
    md += f"### {modulo}\n\n| Funcionalidad | Dónde |\n|---|---|\n"
    for f, d in items:
        md += f"| {esc(f)} | `{esc(d)}` |\n"
    md += "\n"

md += """## 5. Entregable Excel

`QA02-Casos_de_Pruebas_revisado.xlsx` (copia; el original no se modificó):
- Casos ⚠️ corregidos en *Escenario / Precondiciones / Pasos / Resultado esperado* según el comportamiento real; cada celda modificada lleva un comentario con el **texto original**.
- Nueva columna **K "Trazabilidad"** en *CDP Facturacion* y *CDP Planilla*: estado + HU + archivo principal (+ falta/ajuste).
- Casos ❌ no borrados ni reescritos; solo marcados en la columna de trazabilidad.
- Se conservan fuentes, bordes, listas desplegables (Tipo de ejecución, Resultado) y formato condicional; las demás hojas no se tocaron.
"""

with open(OUT_MD, "w", encoding="utf-8") as fh:
    fh.write(md)

print("Facturación", cf, "Planilla", cp, "Total", tot)
print(OUT_MD); print(OUT_XLSX)
