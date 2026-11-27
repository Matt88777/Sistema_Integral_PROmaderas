namespace PROmaderas.Abstracciones.Catalogos
{
    /// <summary>
    /// CDP-PLA-2 / PLA-11: reglas de la información salarial del empleado.
    /// El salario base es obligatorio y mayor a cero; el tipo de pago y la jornada son
    /// obligatorios y deben ser uno de los valores del catálogo.
    /// Se usa en el controlador (para marcar cada campo) y en la lógica (para que no se pueda
    /// saltar la validación con un POST armado a mano).
    /// </summary>
    public static class InformacionSalarial
    {
        public static readonly IReadOnlyList<string> TiposPago =
            new[] { "Mensual", "Quincenal", "Semanal", "Por hora" };

        // Código de Trabajo, arts. 135-136.
        public static readonly IReadOnlyList<string> Jornadas =
            new[] { "Diurna", "Nocturna", "Mixta" };

        /// <summary>Devuelve (campo, mensaje) por cada dato salarial faltante o inválido.</summary>
        public static List<(string campo, string mensaje)> Validar(EmpleadoAD empleado)
        {
            var errores = new List<(string, string)>();

            if (!empleado.SalarioBase.HasValue)
                errores.Add((nameof(EmpleadoAD.SalarioBase), "El salario base es obligatorio."));
            else if (empleado.SalarioBase.Value <= 0)
                errores.Add((nameof(EmpleadoAD.SalarioBase), "El salario base debe ser mayor a cero."));

            if (string.IsNullOrWhiteSpace(empleado.TipoPago))
                errores.Add((nameof(EmpleadoAD.TipoPago), "El tipo de pago es obligatorio."));
            else if (!TiposPago.Contains(empleado.TipoPago.Trim()))
                errores.Add((nameof(EmpleadoAD.TipoPago), $"El tipo de pago '{empleado.TipoPago}' no es válido."));

            if (string.IsNullOrWhiteSpace(empleado.JornadaLaboral))
                errores.Add((nameof(EmpleadoAD.JornadaLaboral), "La jornada laboral es obligatoria."));
            else if (!Jornadas.Contains(empleado.JornadaLaboral.Trim()))
                errores.Add((nameof(EmpleadoAD.JornadaLaboral), $"La jornada '{empleado.JornadaLaboral}' no es válida."));

            return errores;
        }
    }
}
