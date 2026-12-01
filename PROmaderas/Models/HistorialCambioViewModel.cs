namespace PROmaderas.UI.Models
{
    // CP-EMP-014 / 018 y CDP-CLI-12: un registro de la bitácora, ya traducido para la pantalla.
    public class HistorialCambioViewModel
    {
        public DateTime Fecha { get; set; }
        public string Accion { get; set; } = string.Empty;
        public string? Usuario { get; set; }
        public string? Ip { get; set; }
        public List<CampoCambiadoViewModel> Cambios { get; set; } = new();
    }

    public class CampoCambiadoViewModel
    {
        public string Campo { get; set; } = string.Empty;
        public string? Anterior { get; set; }
        public string? Nuevo { get; set; }
    }
}