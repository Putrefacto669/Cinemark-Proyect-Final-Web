using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace CineNova.Models;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Genre { get; set; } = "";
    public string Synopsis { get; set; } = "";
    public string Poster { get; set; } = "";
    public string Backdrop { get; set; } = "";
    public string Cast { get; set; } = "";
    public string Director { get; set; } = "";
    public string TrailerUrl { get; set; } = "";
    public string Status { get; set; } = MovieStatus.Showing;
    public DateTime? ReleaseDate { get; set; }
    public int Minutes { get; set; }
    public string Rating { get; set; } = "";

    /// <summary>Póster a mostrar; usa una imagen genérica si la película no tiene uno.</summary>
    [JsonIgnore]
    public string PosterOrDefault => string.IsNullOrWhiteSpace(Poster) ? "/img/no-poster.svg" : Poster;

    /// <summary>Imagen panorámica para banners; si no hay, usa el póster.</summary>
    [JsonIgnore]
    public string BackdropOrPoster => string.IsNullOrWhiteSpace(Backdrop) ? PosterOrDefault : Backdrop;

    /// <summary>Indica si la película puede tener funciones a la venta.</summary>
    [JsonIgnore]
    public bool IsBookable => Status == MovieStatus.Premiere || Status == MovieStatus.Showing;

    /// <summary>Duración en formato "2 h 12 min".</summary>
    [JsonIgnore]
    public string DurationText => Minutes >= 60 ? $"{Minutes / 60} h {Minutes % 60:00} min" : $"{Minutes} min";
}

/// <summary>Estados válidos de una película.</summary>
public static class MovieStatus
{
    public const string ComingSoon = "Próximamente";
    public const string Premiere = "En estreno";
    public const string Showing = "En cartelera";
    public const string Finished = "Fuera de cartelera";

    public static readonly string[] All = { ComingSoon, Premiere, Showing, Finished };
}

/// <summary>Formatos de proyección disponibles.</summary>
public static class ShowFormat
{
    public const string TwoD = "2D";
    public const string ThreeD = "3D";
    public const string Vip = "Nova VIP";
    public const string Max = "Nova MAX";

    public static readonly string[] All = { TwoD, ThreeD, Vip, Max };
}

public class Theater
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Description { get; set; } = "";
    public string Hours { get; set; } = "";
    public string Email { get; set; } = "";
    public string Image { get; set; } = "";
    public int Rooms { get; set; } = 4;
    public List<string> Formats { get; set; } = new() { ShowFormat.TwoD };
    public List<string> Services { get; set; } = new();

    /// <summary>Texto que se busca en Google Maps para ubicar el cine.</summary>
    public string MapQuery { get; set; } = "";

    [JsonIgnore]
    public string ImageOrDefault => string.IsNullOrWhiteSpace(Image) ? "/img/no-theater.svg" : Image;

    [JsonIgnore]
    public string MapSearch => string.IsNullOrWhiteSpace(MapQuery) ? $"{Name}, {City}" : MapQuery;
}

public class Showtime
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public int TheaterId { get; set; }
    public string Room { get; set; } = "";
    public string Format { get; set; } = ShowFormat.TwoD;
    public DateTime Starts { get; set; }
    public decimal Price { get; set; } = 180;
}

/// <summary>Producto de dulcería (combos, palomitas, bebidas y snacks).</summary>
public class Snack
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = SnackCategory.Snacks;
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string Emoji { get; set; } = "🍿";
    public string Image { get; set; } = "";
    public bool Active { get; set; } = true;

    [JsonIgnore]
    public string ImageOrDefault => string.IsNullOrWhiteSpace(Image) ? "/img/combos/palomitas.svg" : Image;
}

public static class SnackCategory
{
    public const string Combos = "Combos";
    public const string Popcorn = "Palomitas";
    public const string Drinks = "Bebidas";
    public const string Snacks = "Snacks";

    public static readonly string[] All = { Combos, Popcorn, Drinks, Snacks };
}

public class UserRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Admin { get; set; }
    public DateTime Created { get; set; } = DateTime.Now;

    /// <summary>True cuando el usuario abrió el enlace enviado a su correo.</summary>
    public bool EmailConfirmed { get; set; }

    /// <summary>Hash SHA-256 del código de confirmación (el código real solo viaja en el correo).</summary>
    public string? ConfirmationTokenHash { get; set; }

    /// <summary>Fecha límite para usar el enlace de confirmación.</summary>
    public DateTime? ConfirmationExpires { get; set; }
}

/// <summary>Compra de boletos (tabla Orders).</summary>
public class Order
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
    public int UserId { get; set; }
    public int ShowtimeId { get; set; }
    public string Coupon { get; set; } = "";
    public decimal Total { get; set; }
    public DateTime Created { get; set; } = DateTime.Now;

    /// <summary>Butacas compradas (tabla OrderSeats).</summary>
    public List<OrderSeat> SeatRecords { get; set; } = new();

    /// <summary>Productos de dulcería comprados (tabla OrderItems).</summary>
    public List<OrderItem> Items { get; set; } = new();

    /// <summary>Butacas como texto, ordenadas: "A1", "A2", "B10"...</summary>
    [NotMapped]
    public List<string> Seats => SeatRecords
        .Select(s => s.Seat)
        .OrderBy(s => s[0])
        .ThenBy(s => int.TryParse(s[1..], out int n) ? n : 0)
        .ToList();

    /// <summary>Cantidad comprada por producto: { SnackId → cantidad }.</summary>
    [NotMapped]
    public Dictionary<int, int> Snacks => Items.ToDictionary(i => i.SnackId, i => i.Quantity);
}

/// <summary>Una butaca vendida. (ShowtimeId, Seat) es único en la base de datos.</summary>
public class OrderSeat
{
    public int Id { get; set; }
    public string OrderId { get; set; } = "";
    public int ShowtimeId { get; set; }
    public string Seat { get; set; } = "";
}

/// <summary>Un producto de dulcería dentro de una compra.</summary>
public class OrderItem
{
    public int Id { get; set; }
    public string OrderId { get; set; } = "";
    public int SnackId { get; set; }
    public int Quantity { get; set; }

    /// <summary>Precio al momento de la venta (por si luego cambia en el menú).</summary>
    public decimal UnitPrice { get; set; }
}
