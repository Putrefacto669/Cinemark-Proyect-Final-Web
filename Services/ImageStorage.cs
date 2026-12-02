namespace CineNova.Services;

/// <summary>
/// Guarda las imágenes que sube el administrador (pósters, fotos de cines, productos)
/// en wwwroot/uploads/{carpeta}, validando tamaño, extensión y contenido real.
/// </summary>
public class ImageStorage(IWebHostEnvironment env)
{
    public const long MaxBytes = 5_000_000;

    /// <summary>
    /// Devuelve la ruta de la imagen a guardar: el archivo subido (validado),
    /// la URL escrita en el formulario o, si no hay ninguna, la imagen anterior.
    /// Lanza InvalidOperationException con un mensaje para el usuario si algo no es válido.
    /// </summary>
    public async Task<string> SaveAsync(IFormFile? file, string? providedUrl, string? previous, string folder)
    {
        if (file == null || file.Length == 0)
            return string.IsNullOrWhiteSpace(providedUrl) ? previous ?? "" : ValidateUrl(providedUrl.Trim());

        if (file.Length > MaxBytes)
            throw new InvalidOperationException("Cada imagen debe pesar menos de 5 MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new InvalidOperationException("Solo se aceptan imágenes JPG, PNG o WebP.");

        // Se revisan los primeros bytes del archivo para confirmar que realmente es una imagen.
        await using var input = file.OpenReadStream();
        var header = new byte[12];
        int count = await input.ReadAsync(header);
        input.Position = 0;
        if (!HasImageSignature(ext, header, count))
            throw new InvalidOperationException("El archivo no tiene un formato de imagen válido.");

        var directory = Path.Combine(env.WebRootPath, "uploads", folder);
        Directory.CreateDirectory(directory);

        var fileName = Guid.NewGuid().ToString("N") + ext; // nombre aleatorio, nunca el del usuario
        await using var output = File.Create(Path.Combine(directory, fileName));
        await input.CopyToAsync(output);
        return $"/uploads/{folder}/{fileName}";
    }

    static bool HasImageSignature(string ext, byte[] header, int count) => ext switch
    {
        ".jpg" or ".jpeg" => count >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => count >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        ".webp" => count >= 12
                   && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
                   && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
        _ => false,
    };

    /// <summary>Acepta imágenes propias del sitio (/uploads o /img) o URLs HTTPS de imágenes.</summary>
    static string ValidateUrl(string value)
    {
        bool local = (value.StartsWith("/uploads/", StringComparison.Ordinal) || value.StartsWith("/img/", StringComparison.Ordinal))
                     && !value.Contains("..");
        if (local) return value;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "https")
            throw new InvalidOperationException("La URL de imagen debe empezar con https:// o ser una imagen del sitio.");

        if (uri.Host.StartsWith("www.google.", StringComparison.OrdinalIgnoreCase) || uri.Host.StartsWith("google.", StringComparison.OrdinalIgnoreCase))
        {
            // Un resultado de Google Imágenes trae la dirección real de la imagen en "imgurl".
            var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query);
            if (uri.AbsolutePath == "/imgres" && query.TryGetValue("imgurl", out var imgUrl)
                && Uri.TryCreate(imgUrl.ToString(), UriKind.Absolute, out var real) && real.Scheme == "https")
            {
                return CheckLength(real.ToString());
            }

            throw new InvalidOperationException(
                "Ese es un enlace de búsqueda de Google, no de una imagen. Abrí la imagen, hacé clic derecho sobre ella " +
                "y elegí \"Copiar dirección de imagen\"; ese enlace es el que va aquí.");
        }

        return CheckLength(value);
    }

    /// <summary>La columna de la base de datos admite hasta 500 caracteres.</summary>
    static string CheckLength(string url) => url.Length <= 500
        ? url
        : throw new InvalidOperationException("La URL de la imagen es demasiado larga (máximo 500 caracteres). Probá subir el archivo en su lugar.");
}
