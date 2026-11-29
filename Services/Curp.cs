using System.Text.RegularExpressions;

namespace LigasFutbol.Services;

/// <summary>Normalización y validación del CURP (18 caracteres).</summary>
public static class Curp
{
    const string Diccionario = "0123456789ABCDEFGHIJKLMNÑOPQRSTUVWXYZ";

    // 4 letras (la 2.ª es vocal o X) · AAMMDD · sexo H/M/X · entidad · 3 consonantes internas · homoclave · dígito verificador
    static readonly Regex Formato = new(
        @"^[A-Z][AEIOUX][A-Z]{2}(\d{2})(\d{2})(\d{2})[HMX]" +
        @"(AS|BC|BS|CC|CL|CM|CS|CH|DF|DG|GT|GR|HG|JC|MC|MN|MS|NT|NL|OC|PL|QT|QR|SP|SL|SR|TC|TS|TL|VZ|YN|ZS|NE)" +
        @"[B-DF-HJ-NP-TV-Z]{3}[A-Z0-9]\d$",
        RegexOptions.CultureInvariant);

    /// <summary>Quita espacios y pasa a mayúsculas. Así «abcd…» y «ABCD…» cuentan como el mismo CURP.</summary>
    public static string Normalizar(string? curp) => (curp ?? "").Trim().ToUpperInvariant();

    /// <summary>Devuelve null si el CURP es válido, o el mensaje de error.</summary>
    public static string? Validar(string curp, bool validarDigito = true)
    {
        if (curp.Length == 0) return "El CURP es obligatorio.";
        if (curp.Length != 18) return "El CURP debe tener 18 caracteres.";

        var m = Formato.Match(curp);
        if (!m.Success)
            return "El CURP no tiene un formato válido. Revisa que esté completo y sin errores.";

        // Fecha de nacimiento: la homoclave es dígito para nacidos hasta 1999 y letra desde 2000.
        var siglo = char.IsDigit(curp[16]) ? 1900 : 2000;
        var anio = siglo + int.Parse(m.Groups[1].Value);
        var mes = int.Parse(m.Groups[2].Value);
        var dia = int.Parse(m.Groups[3].Value);
        if (mes < 1 || mes > 12 || dia < 1 || dia > DateTime.DaysInMonth(anio, mes)
            || new DateTime(anio, mes, dia) > DateTime.Today)
            return "La fecha de nacimiento dentro del CURP no es válida.";

        if (validarDigito && DigitoVerificador(curp) != curp[17] - '0')
            return "El dígito verificador del CURP no coincide. Revisa si hay un error de captura.";

        return null;
    }

    static int DigitoVerificador(string curp)
    {
        var suma = 0;
        for (var i = 0; i < 17; i++)
            suma += Diccionario.IndexOf(curp[i]) * (18 - i);
        return (10 - suma % 10) % 10;
    }
}
