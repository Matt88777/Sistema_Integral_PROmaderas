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

        public Task<EmpleadoAD> Crear(EmpleadoAD empleado) => _repositorio.Crear(empleado);

        public Task Actualizar(EmpleadoAD empleado, ContextoAuditoria auditoria)
        {
            // CDP-PLA-2 / PLA-11: no se guarda información salarial incompleta o con salario <= 0.
            var errores = InformacionSalarial.Validar(empleado);
            if (errores.Count > 0)
                throw new ArgumentException(
                    "Faltan datos salariales o son inválidos: " +
                    string.Join(" ", errores.Select(e => e.mensaje)));

            return _repositorio.Actualizar(empleado, auditoria);
        }

        public Task CambiarEstado(int id, ContextoAuditoria auditoria)
            => _repositorio.CambiarEstado(id, auditoria);

        public Task Eliminar(int id) => _repositorio.Eliminar(id);

        public Task<List<SalarioHistorialAD>> ObtenerHistorialSalario(int idEmpleado)
            => _repositorio.ObtenerHistorialSalario(idEmpleado);
    }
}