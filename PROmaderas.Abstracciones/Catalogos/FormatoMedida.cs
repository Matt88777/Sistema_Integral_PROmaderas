using System.Text.RegularExpressions;

namespace PROmaderas.Abstracciones.Catalogos
{
    /// <summary>
    /// CDP-INV-25: formato de la medida de un tipo de tarima.
    ///
    /// La medida debe empezar con las dimensiones separadas por "x" (ancho x largo, y
    /// opcionalmente alto): 120x100, 40 x 48, 1.20x1.00, 120x100x15.
    /// Después se permite, de forma opcional, la unidad y una aclaración entre paréntesis,
    /// porque así vienen los tipos de tarima del SEED: "40x48 pulgadas (estandar USA / GMA)".
    /// Cualquier otro carácter (letras sueltas, símbolos, dimensiones sin "x") se rechaza.
    /// </summary>
    public static class FormatoMedida
    {
        // Se usa tal cual en [RegularExpression] (validación de cliente y servidor) y en la
        // lógica de negocio, para que las dos validaciones no se desalineen.
        public const string Patron =
            @"^\s*\d{1,4}([.,]\d{1,2})?\s*[xX]\s*\d{1,4}([.,]\d{1,2})?(\s*[xX]\s*\d{1,4}([.,]\d{1,2})?)?" +
            @"(\s*(cm|mm|m|pulgadas|pulg|in)\.?)?" +
            @"(\s*\([A-Za-zÁÉÍÓÚÜÑáéíóúüñ0-9 /.,\-]{1,80}\))?\s*$";

        public const string Mensaje =
            "La medida debe tener el formato ancho x largo (por ejemplo 120x100 o 40x48 pulgadas). " +
            "Solo se permiten números separados por \"x\", una unidad opcional y una aclaración entre paréntesis.";

        private static readonly Regex Expresion = new(Patron, RegexOptions.Compiled);

        public static bool EsValida(string? medida)
            => !string.IsNullOrWhiteSpace(medida) && Expresion.IsMatch(medida);
    }
}
