using PROmaderas.Abstracciones.AccesoADatos;
using PROmaderas.Abstracciones.Catalogos;
using PROmaderas.Abstracciones.LogicaDeNegocio;
using PROmaderas.Abstracciones.Models;

namespace PROmaderas.LogicaDeNegocio.Empleados
{
    public class EmpleadoLogica : IEmpleadoLogica
    {
        private readonly IEmpleadoRepositorio _repositorio;

        public EmpleadoLogica(IEmpleadoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        public Task<List<EmpleadoAD>> ObtenerTodos() => _repositorio.ObtenerTodos();

        public async Task<EmpleadoAD> Crear(EmpleadoAD empleado)
        {
            // CP-EMP-03: se valida antes de insertar. Sin esto, el índice único de la BD
            // (UQ_Empleado Cedula) lanzaba una excepción y el usuario veía un error 500.
            empleado.Cedula = empleado.Cedula?.Trim();
            await ValidarCedulaUnica(empleado.Cedula, idExcluir: null);

            return await _repositorio.Crear(empleado);
        }
        public async Task Actualizar(EmpleadoAD empleado, ContextoAuditoria auditoria)
        {
            // CDP-PLA-2 / PLA-11: no se guarda información salarial incompleta o con salario <= 0.
            var errores = InformacionSalarial.Validar(empleado);
            if (errores.Count > 0)
                throw new ArgumentException(
                    "Faltan datos salariales o son inválidos: " +
                    string.Join(" ", errores.Select(e => e.mensaje)));

            empleado.Cedula = empleado.Cedula?.Trim();
            await ValidarCedulaUnica(empleado.Cedula, empleado.IdEmpleado);

            await _repositorio.Actualizar(empleado, auditoria);
        }

        public Task CambiarEstado(int id, ContextoAuditoria auditoria)
            => _repositorio.CambiarEstado(id, auditoria);

        public Task Eliminar(int id) => _repositorio.Eliminar(id);

        public Task<List<SalarioHistorialAD>> ObtenerHistorialSalario(int idEmpleado)
            => _repositorio.ObtenerHistorialSalario(idEmpleado);
        // CP-EMP-014 / 018: historial de cambios (ediciones y cambios de estado).
        public Task<List<BitacoraAuditoriaAD>> ObtenerHistorialCambios(int idEmpleado)
            => _repositorio.ObtenerHistorialCambios(idEmpleado);

        private async Task ValidarCedulaUnica(string? cedula, int? idExcluir)
        {
            if (string.IsNullOrWhiteSpace(cedula))
                return;

            var existe = (await _repositorio.ObtenerTodos())
                .Any(e => e.IdEmpleado != idExcluir && e.Cedula?.Trim() == cedula);

            if (existe)
                throw new ArgumentException($"La cédula {cedula} ya existe. Ya hay un empleado registrado con ese número.");
        }
    }
}