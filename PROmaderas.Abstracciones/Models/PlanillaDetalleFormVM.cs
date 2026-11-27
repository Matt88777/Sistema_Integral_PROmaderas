using System.ComponentModel.DataAnnotations;

namespace PROmaderas.Abstracciones.Models
{
    public class PlanillaDetalleFormVM
    {
        public int IdPlanillaPeriodo { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un empleado.")]
        public int IdEmpleado { get; set; }

        [Required(ErrorMessage = "El salario mensual es requerido.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El salario mensual debe ser mayor a 0.")]
        public decimal SalarioMensual { get; set; }

        // CDP-PLA-14 / PLA-19: no se aceptan negativas ni cero. El MÁXIMO depende del tipo de
        // período, así que lo valida PlanillaLogica (el atributo HTML max se puede saltar).
        [Required(ErrorMessage = "Las horas ordinarias son requeridas.")]
        [Range(0, 744, ErrorMessage = "Las horas ordinarias no pueden ser negativas.")]
        public decimal HorasOrdinarias { get; set; }

        // Campo heredado: un solo total sin tipo. Si llega con valor y sin desglose, la lógica
        // rechaza el registro pidiendo el tipo de hora extra (CDP-PLA-16).
        [Range(0, double.MaxValue, ErrorMessage = "Las horas extra no pueden ser negativas.")]
        public decimal HorasExtra { get; set; }

        // CDP-PLA-4 / PLA-16: horas extra por tipo de jornada.
        [Range(0, double.MaxValue, ErrorMessage = "Las horas extra diurnas no pueden ser negativas.")]
        public decimal HorasExtraDiurnas { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Las horas extra nocturnas no pueden ser negativas.")]
        public decimal HorasExtraNocturnas { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Las horas extra mixtas no pueden ser negativas.")]
        public decimal HorasExtraMixtas { get; set; }

        public decimal TotalHorasExtraPorTipo =>
            HorasExtraDiurnas + HorasExtraNocturnas + HorasExtraMixtas;
    }
}