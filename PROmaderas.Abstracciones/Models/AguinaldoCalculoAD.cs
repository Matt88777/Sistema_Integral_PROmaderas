namespace PROmaderas.Abstracciones.Models
{
    /// <summary>
    /// CDP-PLA-39: cálculo de aguinaldo guardado. Solo se guarda cuando el historial de
    /// planilla del período (1/dic del año anterior al 30/nov) está completo.
    ///
    /// No tiene tabla propia (la base no se modifica): se guarda como un registro de
    /// BitacoraAuditoria con TablaAfectada = 'AguinaldoCalculo' e IdRegistroAfectado = IdEmpleado.
    /// El último registro de cada empleado y año es el vigente.
    /// </summary>
    public class AguinaldoCalculoAD
    {
        public int IdEmpleado { get; set; }
        public int Anio { get; set; }
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public int MesesConsiderados { get; set; }
        public decimal TotalSalarioBruto { get; set; }
        public decimal MontoAguinaldo { get; set; }
        public DateTime FechaCalculo { get; set; }
        public string? UsuarioResponsable { get; set; }
    }
}
