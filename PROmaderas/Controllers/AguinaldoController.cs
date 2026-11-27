using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.UI.Seguridad;

namespace PROmaderas.UI.Controllers
{
    [Authorize(Roles = Roles.Administrador + "," + Roles.Contador)]
    public class AguinaldoController : Controller
    {
        private readonly IAguinaldoLogica _aguinaldoLogica;

        public AguinaldoController(IAguinaldoLogica aguinaldoLogica)
        {
            _aguinaldoLogica = aguinaldoLogica;
        }

        public async Task<IActionResult> Index(int? anio)
        {
            var anioSeleccionado = anio ?? DateTime.Now.Year;
            var resultados = await _aguinaldoLogica.CalcularPorAnio(anioSeleccionado);

            ViewBag.Anio = anioSeleccionado;
            return View(resultados);
        }

        // CDP-PLA-38: desglose de los 12 meses del período (diciembre a noviembre).
        public async Task<IActionResult> Detalle(int idEmpleado, int anio)
        {
            var resultado = await _aguinaldoLogica.CalcularEmpleado(idEmpleado, anio);
            if (resultado == null) return NotFound();

            return View(resultado);
        }

        // CDP-PLA-39: solo se guarda si no faltan meses en el historial de planilla.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar(int idEmpleado, int anio, bool desdeDetalle = false)
        {
            try
            {
                await _aguinaldoLogica.GuardarCalculo(idEmpleado, anio, User.Identity?.Name);
                TempData["SuccessMessage"] = "Cálculo de aguinaldo guardado correctamente.";
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return desdeDetalle
                ? RedirectToAction(nameof(Detalle), new { idEmpleado, anio })
                : RedirectToAction(nameof(Index), new { anio });
        }
    }
}
