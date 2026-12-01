using System.Globalization;
using System.Text.Json;
using PROmaderas.Abstracciones.Models;
using PROmaderas.UI.Models;

namespace PROmaderas.UI.Services
{
    public static class LectorBitacora
    {
        public static HistorialCambioViewModel Convertir(BitacoraAuditoriaAD b)
        {
            var item = new HistorialCambioViewModel
            {
                Fecha = b.FechaAccion,
                Accion = b.Accion == "Update" ? "Edición" : b.Accion,
                Ip = b.DireccionIP
            };

            var anteriores = LeerObjeto(b.ValorAnterior);
            var nuevos = new Dictionary<string, string?>();

            // Forma de ValorNuevo: { "modificadoPor": { "Email": ..., ... }, "datos": { ... } }
            if (!string.IsNullOrWhiteSpace(b.ValorNuevo))
            {
                try
                {
                    using var doc = JsonDocument.Parse(b.ValorNuevo);
                    var raiz = doc.RootElement;

                    if (raiz.TryGetProperty("modificadoPor", out var mod) &&
                        mod.TryGetProperty("Email", out var email) &&
                        email.ValueKind == JsonValueKind.String)
                        item.Usuario = email.GetString();

                    if (raiz.TryGetProperty("datos", out var datos))
                        nuevos = Aplanar(datos);
                }
                catch (JsonException)
                {
                    // Registro viejo o con otro formato: se muestra sin detalle.
                }
            }

            foreach (var campo in anteriores.Keys.Union(nuevos.Keys))
            {
                anteriores.TryGetValue(campo, out var antes);
                nuevos.TryGetValue(campo, out var despues);

                if (antes != despues)
                    item.Cambios.Add(new CampoCambiadoViewModel { Campo = campo, Anterior = antes, Nuevo = despues });
            }

            return item;
        }

        private static Dictionary<string, string?> LeerObjeto(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new();

            try
            {
                using var doc = JsonDocument.Parse(json);
                return Aplanar(doc.RootElement);
            }
            catch (JsonException)
            {
                return new();
            }
        }

        private static Dictionary<string, string?> Aplanar(JsonElement objeto)
        {
            var resultado = new Dictionary<string, string?>();
            if (objeto.ValueKind != JsonValueKind.Object)
                return resultado;

            foreach (var p in objeto.EnumerateObject())
            {
                resultado[p.Name] = p.Value.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.True => "Sí",
                    JsonValueKind.False => "No",
                    JsonValueKind.String => FormatearTexto(p.Value.GetString()),
                    _ => p.Value.GetRawText()
                };
            }

            return resultado;
        }

        // Las fechas llegan como "2026-11-20T00:00:00": se muestran como dd/MM/yyyy.
        private static string? FormatearTexto(string? valor)
        {
            if (valor != null && valor.Contains('T') &&
                DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fecha))
                return fecha.TimeOfDay == TimeSpan.Zero
                    ? fecha.ToString("dd/MM/yyyy")
                    : fecha.ToString("dd/MM/yyyy HH:mm");

            return valor;
        }
    }
}