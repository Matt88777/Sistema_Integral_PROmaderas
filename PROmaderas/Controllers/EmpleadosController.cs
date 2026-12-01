using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PROmaderas.AccesoADatos.Seguridad;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PROmaderas.Abstracciones.Catalogos;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.Abstracciones.Models;
using PROmaderas.UI.Seguridad;
using PROmaderas.UI.Models;
using PROmaderas.UI.Services;

namespace PROmaderas.UI.Controllers
{
    [Authorize(Roles = Roles.Administrador)]
    public class EmpleadosController : Controller
    {
        private readonly IEmpleadoLogica _empleadoLogica;
        private readonly IPuestoLogica _puestoLogica;
        private readonly UserManager<UsuarioIdentity> _userManager;


        public EmpleadosController(IEmpleadoLogica empleadoLogica, IPuestoLogica puestoLogica, UserManager<UsuarioIdentity> userManager)
        {
            _empleadoLogica = empleadoLogica;
            _puestoLogica = puestoLogica;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string filtro, string departamento)
        {
            List<EmpleadoAD> empleados = await _empleadoLogica.ObtenerTodos();

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                filtro = filtro.Trim().ToLower();
                empleados = empleados.Where(e =>
                    (!string.IsNullOrEmpty(e.Nombre) && e.Nombre.Trim().ToLower().Contains(filtro)) ||
                    (!string.IsNullOrEmpty(e.Cedula) && e.Cedula.Trim().ToLower().Contains(filtro))
                ).ToList();
            }

            if (!string.IsNullOrWhiteSpace(departamento))
            {
                departamento = departamento.Trim().ToLower();
                empleados = empleados.Where(e =>
                    !string.IsNullOrEmpty(e.Departamento) &&
                    e.Departamento.Trim().ToLower().Contains(departamento)
                ).ToList();
            }

            return View(empleados);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmpleadoAD empleado)
        {
            if (string.IsNullOrWhiteSpace(empleado.PrimerApellido))
                ModelState.AddModelError(nameof(EmpleadoAD.PrimerApellido), "El primer apellido es obligatorio.");

            if (!ModelState.IsValid)
                return View(empleado);

            try
            {
                await _empleadoLogica.Crear(empleado);
                TempData["SuccessMessage"] = "El empleado fue registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(empleado);
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty,
                    "No se pudo registrar el empleado. Revise que los datos sean válidos e intente de nuevo.");
                return View(empleado);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var empleado = (await _empleadoLogica.ObtenerTodos())
                .FirstOrDefault(e => e.IdEmpleado == id);

            if (empleado == null)
            {
                TempData["ErrorMessage"] = $"El empleado con ID {id} no existe o fue eliminado.";
                return RedirectToAction(nameof(Index));
            }

            await CargarPuestos(empleado.IdPuesto);
            return View(empleado);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmpleadoAD empleado)
        {
            var existe = (await _empleadoLogica.ObtenerTodos())
                .Any(e => e.IdEmpleado == empleado.IdEmpleado);

            if (!existe)
            {
                TempData["ErrorMessage"] = $"El empleado con ID {empleado.IdEmpleado} no existe o fue eliminado.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.Remove(nameof(EmpleadoAD.FechaIngreso));
            ModelState.Remove(nameof(EmpleadoAD.FechaCreacion));
            ModelState.Remove(nameof(EmpleadoAD.Estado));
            ModelState.Remove(nameof(EmpleadoAD.PrimerApellido));
            ModelState.Remove(nameof(EmpleadoAD.SegundoApellido));

            // CDP-PLA-2 / PLA-11: se marca cada dato salarial que falta o es inválido.
            var erroresSalariales = InformacionSalarial.Validar(empleado);
            foreach (var (campo, mensaje) in erroresSalariales)
                ModelState.AddModelError(campo, mensaje);

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = erroresSalariales.Count > 0
                    ? "No se guardó la información salarial: " + string.Join(" ", erroresSalariales.Select(e => e.mensaje))
                    : "Por favor corrija los errores antes de guardar.";
                await CargarPuestos(empleado.IdPuesto);
                return View(empleado);
            }

            try
            {
                var contextoAuditoria = new ContextoAuditoria
                {
                    UsuarioIdentityId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                    Email = User.Identity?.Name,
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    Accion = "Update"
                };

                await _empleadoLogica.Actualizar(empleado, contextoAuditoria);

                TempData["SuccessMessage"] = "La información del empleado fue actualizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                await CargarPuestos(empleado.IdPuesto);
                return View(empleado);
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Ocurrió un error al actualizar la información. Intente nuevamente.";
                await CargarPuestos(empleado.IdPuesto);
                return View(empleado);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            try
            {
                var contextoAuditoria = new ContextoAuditoria
                {
                    UsuarioIdentityId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                    Email = User.Identity?.Name,
                    Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    Accion = "Cambio de estado"
                };
                await _empleadoLogica.CambiarEstado(id, contextoAuditoria);
                await InvalidarSesionesDelEmpleadoAsync(id);

                //await _empleadoLogica.CambiarEstado(id, contextoAuditoria);
                TempData["SuccessMessage"] = "El estado del empleado fue actualizado correctamente.";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Ocurrió un error al cambiar el estado del empleado.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> HistorialSalario(int id)
        {
            var empleado = (await _empleadoLogica.ObtenerTodos())
                .FirstOrDefault(e => e.IdEmpleado == id);

            if (empleado == null)
                return NotFound();

            var historial = await _empleadoLogica.ObtenerHistorialSalario(id);

            ViewBag.Empleado = empleado;
            return View(historial);
        }

        [HttpGet]
        public async Task<IActionResult> HistorialCambios(int id)
        {
            var empleado = (await _empleadoLogica.ObtenerTodos())
                .FirstOrDefault(e => e.IdEmpleado == id);

            if (empleado == null)
            {
                TempData["ErrorMessage"] = $"El empleado con ID {id} no existe o fue eliminado.";
                return RedirectToAction(nameof(Index));
            }

            var historial = (await _empleadoLogica.ObtenerHistorialCambios(id))
                .Select(LectorBitacora.Convertir)
                .Where(h => h.Cambios.Any())   // se omiten los guardados sin cambios reales
                .ToList();

            ViewBag.Empleado = empleado;
            return View(historial);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var empleado = (await _empleadoLogica.ObtenerTodos())
                .FirstOrDefault(e => e.IdEmpleado == id);

            if (empleado == null)
                return NotFound();
            await _empleadoLogica.Eliminar(id);
            await InvalidarSesionesDelEmpleadoAsync(id);

            return View(empleado);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var tieneUsuario = await _userManager.Users.AnyAsync(u => u.IdEmpleado == id);
            if (tieneUsuario)
            {
                TempData["ErrorMessage"] = "No se puede eliminar: el empleado tiene un usuario del sistema asignado. Inactívelo en su lugar.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _empleadoLogica.Eliminar(id);
                TempData["SuccessMessage"] = "El empleado fue eliminado correctamente.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Ocurrió un error al eliminar el empleado. Intente nuevamente.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task CargarPuestos(int seleccionado)
        {
            var puestos = await _puestoLogica.Listar();
            ViewBag.PuestoSelectList = new SelectList(puestos, "IdPuesto", "NombrePuesto", seleccionado);
        }
        private async Task InvalidarSesionesDelEmpleadoAsync(int idEmpleado)
        {
            var usuarios = await _userManager.Users
                .Where(u => u.IdEmpleado == idEmpleado)
                .ToListAsync();

            foreach (var usuario in usuarios)
                await _userManager.UpdateSecurityStampAsync(usuario);
        }
    }
}