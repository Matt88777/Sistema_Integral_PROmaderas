namespace PROmaderas.Abstracciones.Models
{
    public class AguinaldoResultadoAD
    {
        public int IdEmpleado { get; set; }
        public string NombreEmpleado { get; set; } = string.Empty;
        public string? Cedula { get; set; }
        public int Anio { get; set; }
        public decimal TotalSalarioBruto { get; set; }
        public decimal MontoAguinaldo { get; set; }

        // CDP-PLA-10: rango realmente laborado dentro del período del aguinaldo. Para alguien
        // con menos de un año, el inicio es su fecha de ingreso y no el 1 de diciembre.
        public DateTime? FechaIngreso { get; set; }
        public DateTime PeriodoDesde { get; set; }
        public DateTime PeriodoHasta { get; set; }
        public bool PeriodoCompleto { get; set; }

        // CDP-PLA-38: detalle mes a mes (diciembre a noviembre).
        public List<AguinaldoMesAD> Meses { get; set; } = new();

        public int MesesEsperados => Meses.Count(m => m.Esperado);
        public int MesesConPlanilla => Meses.Count(m => m.Esperado && m.CantidadPlanillas > 0);

        // CDP-PLA-39: meses laborados sin planilla registrada.
        public List<string> MesesFaltantes =>
            Meses.Where(m => m.Esperado && m.CantidadPlanillas == 0).Select(m => m.Nombre).ToList();

        public bool HistorialCompleto => MesesEsperados > 0 && MesesFaltantes.Count == 0;

        public AguinaldoCalculoAD? CalculoGuardado { get; set; }
    }

    public class AguinaldoMesAD
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal SalarioBruto { get; set; }
        public int CantidadPlanillas { get; set; }

        // false = el empleado todavía no había ingresado (o ya había salido) ese mes.
        public bool Esperado { get; set; }
    }
}
