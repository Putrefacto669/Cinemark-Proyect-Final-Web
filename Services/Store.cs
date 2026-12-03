using System.Security.Cryptography;
using System.Text;
using CineNova.Data;
using CineNova.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace CineNova.Services;

/// <summary>
/// Acceso a los datos de la aplicación. Toda la información se guarda en la base
/// de datos SQL Server "CineNova" mediante Entity Framework Core.
/// Cada método abre su propio contexto (CineNovaContext) y lo cierra al terminar.
/// </summary>
public class Store(IDbContextFactory<CineNovaContext> factory)
{
    // Distribución de la sala: filas A-H con 10 butacas cada una.
    public const string SeatRows = "ABCDEFGH";
    public const int SeatsPerRow = 10;
    public const int Capacity = 80;
    public const int MaxSeatsPerOrder = 10;
    public const int MaxSnackQuantity = 20;
    public const string CouponCode = "CINE10";
    public const decimal CouponDiscount = 0.10m;

    const int DaysOfShowtimes = 7;

    readonly PasswordHasher<UserRecord> hasher = new();
    readonly object showtimeGate = new();
    DateTime lastShowtimeRefresh = DateTime.MinValue;

    CineNovaContext Db() => factory.CreateDbContext();

    // =====================================================================
    // Funciones automáticas
    // =====================================================================

    /// <summary>
    /// Garantiza que cada película en cartelera tenga funciones para los próximos
    /// 7 días en cada cine. Se ejecuta como máximo una vez por día.
    /// </summary>
    public void EnsureUpcomingShowtimes(bool force = false)
    {
        lock (showtimeGate)
        {
            if (!force && lastShowtimeRefresh == DateTime.Today) return;

            using var db = Db();
            var today = DateTime.Today;
            var limit = today.AddDays(DaysOfShowtimes);

            var movies = db.Movies.AsNoTracking().ToList().Where(m => m.IsBookable).ToList();
            var theaters = db.Theaters.AsNoTracking().ToList();

            // Combinaciones (película, cine, día) que ya tienen funciones.
            var existing = db.Showtimes
                .Where(s => s.Starts >= today && s.Starts < limit)
                .Select(s => new { s.MovieId, s.TheaterId, s.Starts.Date })
                .Distinct()
                .AsEnumerable()
                .Select(x => (x.MovieId, x.TheaterId, x.Date))
                .ToHashSet();

            foreach (var movie in movies)
            foreach (var theater in theaters)
            for (int day = 0; day < DaysOfShowtimes; day++)
            {
                var date = today.AddDays(day);
                if (existing.Contains((movie.Id, theater.Id, date))) continue;

                foreach (var (hour, format, price) in DefaultSchedule(theater))
                {
                    db.Showtimes.Add(new Showtime
                    {
                        MovieId = movie.Id,
                        TheaterId = theater.Id,
                        Room = "Sala " + ((movie.Id + hour) % Math.Max(theater.Rooms, 1) + 1),
                        Format = format,
                        Starts = date.AddHours(hour),
                        Price = price,
                    });
                }
            }

            db.SaveChanges();
            lastShowtimeRefresh = today;
        }
    }

    /// <summary>Horarios automáticos según los formatos que tiene cada cine.</summary>
    static IEnumerable<(int Hour, string Format, decimal Price)> DefaultSchedule(Theater theater)
    {
        yield return (14, ShowFormat.TwoD, 150);

        yield return theater.Formats.Contains(ShowFormat.ThreeD)
            ? (17, ShowFormat.ThreeD, 210)
            : (17, ShowFormat.TwoD, 190);

        if (theater.Formats.Contains(ShowFormat.Vip)) yield return (20, ShowFormat.Vip, 290);
        else if (theater.Formats.Contains(ShowFormat.Max)) yield return (20, ShowFormat.Max, 260);
        else yield return (20, ShowFormat.TwoD, 190);
    }

    // =====================================================================
    // Consultas
    // =====================================================================

    public List<Movie> Movies { get { using var db = Db(); return db.Movies.AsNoTracking().OrderBy(m => m.Id).ToList(); } }
    public List<Theater> Theaters { get { using var db = Db(); return db.Theaters.AsNoTracking().OrderBy(t => t.Id).ToList(); } }
    public List<Snack> Snacks { get { using var db = Db(); return db.Snacks.AsNoTracking().OrderBy(s => s.Id).ToList(); } }
    public List<Snack> ActiveSnacks { get { using var db = Db(); return db.Snacks.AsNoTracking().Where(s => s.Active).OrderBy(s => s.Id).ToList(); } }
    public List<UserRecord> Users { get { using var db = Db(); return db.Users.AsNoTracking().OrderBy(u => u.Id).ToList(); } }

    public List<Showtime> Shows
    {
        get
        {
            // Si el servidor sigue encendido al cambiar el día, se agregan las funciones nuevas.
            EnsureUpcomingShowtimes();
            using var db = Db();
            return db.Showtimes.AsNoTracking().ToList();
        }
    }

    /// <summary>Compras con sus butacas y productos cargados.</summary>
    static IQueryable<Order> OrdersWithDetails(CineNovaContext db) =>
        db.Orders.AsNoTracking().Include(o => o.SeatRecords).Include(o => o.Items).AsSplitQuery();

    public List<Order> Orders(int userId)
    {
        using var db = Db();
        return OrdersWithDetails(db).Where(o => o.UserId == userId).OrderByDescending(o => o.Created).ToList();
    }

    public List<Order> AllOrders()
    {
        using var db = Db();
        return OrdersWithDetails(db).OrderByDescending(o => o.Created).ToList();
    }

    /// <summary>Asientos ya vendidos para una función.</summary>
    public HashSet<string> Taken(int showId)
    {
        using var db = Db();
        return db.OrderSeats.Where(s => s.ShowtimeId == showId).Select(s => s.Seat).ToHashSet();
    }

    /// <summary>Cantidad de boletos vendidos por función.</summary>
    public Dictionary<int, int> SoldByShow()
    {
        using var db = Db();
        return db.OrderSeats
            .GroupBy(s => s.ShowtimeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(x => x.Key, x => x.Count);
    }

    /// <summary>Une cada compra con su usuario, función, película y cine.</summary>
    public List<OrderRow> OrderRows(IEnumerable<Order> orders)
    {
        var list = orders.ToList();
        using var db = Db();
        var showIds = list.Select(o => o.ShowtimeId).Distinct().ToList();
        var userIds = list.Select(o => o.UserId).Distinct().ToList();

        var shows = db.Showtimes.AsNoTracking().Where(s => showIds.Contains(s.Id)).ToDictionary(s => s.Id);
        var users = db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionary(u => u.Id);
        var movies = db.Movies.AsNoTracking().ToDictionary(m => m.Id);
        var theaters = db.Theaters.AsNoTracking().ToDictionary(t => t.Id);

        return list.Select(o =>
        {
            var show = shows.GetValueOrDefault(o.ShowtimeId);
            return new OrderRow
            {
                Order = o,
                User = users.GetValueOrDefault(o.UserId),
                Show = show,
                Movie = show == null ? null : movies.GetValueOrDefault(show.MovieId),
                Theater = show == null ? null : theaters.GetValueOrDefault(show.TheaterId),
            };
        }).ToList();
    }

    // =====================================================================
    // Usuarios
    // =====================================================================

    public UserRecord? Authenticate(string email, string password)
    {
        using var db = Db();
        var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Email == email);
        if (user == null) return null;
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    /// <summary>
    /// Crea una cuenta de cliente (nunca administrador) sin confirmar.
    /// Devuelve el usuario y el código de confirmación que se envía por correo,
    /// o null si el correo ya está registrado.
    /// </summary>
    public (UserRecord user, string token)? Register(string name, string email, string password)
    {
        using var db = Db();
        if (db.Users.Any(u => u.Email == email)) return null;

        var user = new UserRecord { Name = name, Email = email, Created = DateTime.Now, Admin = false, EmailConfirmed = false };
        user.PasswordHash = hasher.HashPassword(user, password);
        string token = SetNewConfirmationToken(user);
        db.Users.Add(user);

        try
        {
            db.SaveChanges();
            return (user, token);
        }
        catch (DbUpdateException)
        {
            return null; // otro registro con el mismo correo se guardó al mismo tiempo
        }
    }

    public UserRecord? FindUser(string email)
    {
        using var db = Db();
        return db.Users.AsNoTracking().FirstOrDefault(u => u.Email == email);
    }

    public UserRecord? FindUser(int id)
    {
        using var db = Db();
        return db.Users.AsNoTracking().FirstOrDefault(u => u.Id == id);
    }

    /// <summary>Genera un código nuevo para reenviar el correo de confirmación.</summary>
    public (UserRecord user, string token)? NewConfirmationToken(string email)
    {
        using var db = Db();
        var user = db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null || user.EmailConfirmed) return null;

        string token = SetNewConfirmationToken(user);
        db.SaveChanges();
        return (user, token);
    }

    /// <summary>Marca el correo como confirmado si el código es correcto y no venció.</summary>
    public UserRecord? ConfirmEmail(int userId, string token)
    {
        using var db = Db();
        var user = db.Users.Find(userId);
        if (user == null) return null;
        if (user.EmailConfirmed) return user;

        bool valid = user.ConfirmationTokenHash != null
                     && user.ConfirmationExpires > DateTime.Now
                     && CryptographicOperations.FixedTimeEquals(
                            Convert.FromHexString(user.ConfirmationTokenHash), SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        if (!valid) return null;

        user.EmailConfirmed = true;
        user.ConfirmationTokenHash = null;
        user.ConfirmationExpires = null;
        db.SaveChanges();
        return user;
    }

    /// <summary>
    /// Crea un código aleatorio de un solo uso, válido 24 horas. En la base de
    /// datos solo se guarda su hash, así que no se puede reconstruir el enlace.
    /// </summary>
    static string SetNewConfirmationToken(UserRecord user)
    {
        string token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        user.ConfirmationTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        user.ConfirmationExpires = DateTime.Now.AddHours(24);
        return token;
    }

    // =====================================================================
    // Compras
    // =====================================================================

    /// <summary>
    /// Registra una compra. Todo se valida y se calcula en el servidor. Si dos
    /// personas compran la misma butaca al mismo tiempo, la restricción única de
    /// la tabla OrderSeats rechaza la segunda compra.
    /// </summary>
    public (Order? order, string error) Buy(int userId, int showId, List<string> seats, Dictionary<int, int> snacks, string coupon)
    {
        using var db = Db();

        var show = db.Showtimes.AsNoTracking().FirstOrDefault(s => s.Id == showId);
        if (show == null || show.Starts < DateTime.Now)
            return (null, "La función no está disponible.");

        seats = seats.Distinct().ToList();
        if (seats.Count == 0 || seats.Count > MaxSeatsPerOrder || seats.Any(s => !IsValidSeat(s)))
            return (null, $"Seleccioná entre 1 y {MaxSeatsPerOrder} asientos válidos.");

        if (db.OrderSeats.Any(s => s.ShowtimeId == showId && seats.Contains(s.Seat)))
            return (null, "Uno de los asientos ya fue reservado. Volvé a seleccionar.");

        // Solo se guardan los productos con cantidad mayor a cero.
        snacks = snacks.Where(x => x.Value != 0).ToDictionary(x => x.Key, x => x.Value);
        var snackIds = snacks.Keys.ToList();
        var menu = db.Snacks.AsNoTracking().Where(s => snackIds.Contains(s.Id) && s.Active).ToDictionary(s => s.Id);
        if (snacks.Any(x => x.Value < 0 || x.Value > MaxSnackQuantity || !menu.ContainsKey(x.Key)))
            return (null, "Cantidad de productos de dulcería inválida.");

        decimal total = seats.Count * show.Price + snacks.Sum(x => menu[x.Key].Price * x.Value);

        coupon = coupon.Trim().ToUpperInvariant();
        if (coupon == CouponCode)
            total = Math.Round(total * (1 - CouponDiscount), 2);
        else if (coupon != "")
            return (null, "Cupón no válido.");

        var order = new Order
        {
            UserId = userId,
            ShowtimeId = showId,
            Total = total,
            Coupon = coupon,
            Created = DateTime.Now,
            SeatRecords = seats.Select(s => new OrderSeat { ShowtimeId = showId, Seat = s }).ToList(),
            Items = snacks.Select(x => new OrderItem { SnackId = x.Key, Quantity = x.Value, UnitPrice = menu[x.Key].Price }).ToList(),
        };
        db.Orders.Add(order);

        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            return (null, "Uno de los asientos ya fue reservado. Volvé a seleccionar.");
        }
        return (order, "");
    }

    /// <summary>Un asiento válido es una fila A-H seguida de un número del 1 al 10 (ej. "C7").</summary>
    static bool IsValidSeat(string seat) =>
        seat.Length is >= 2 and <= 3
        && SeatRows.Contains(seat[0])
        && int.TryParse(seat[1..], out int number)
        && number >= 1 && number <= SeatsPerRow;

    // =====================================================================
    // Administración: películas
    // =====================================================================

    public void AddMovie(Movie movie)
    {
        using (var db = Db())
        {
            movie.Id = 0; // lo asigna SQL Server (IDENTITY)
            db.Movies.Add(movie);
            db.SaveChanges();
        }
        EnsureUpcomingShowtimes(force: true); // genera funciones si está en cartelera
    }

    public bool UpdateMovie(Movie movie)
    {
        using (var db = Db())
        {
            if (!db.Movies.Any(m => m.Id == movie.Id)) return false;
            db.Movies.Update(movie);
            db.SaveChanges();
        }
        EnsureUpcomingShowtimes(force: true); // por si pasó a "En cartelera"
        return true;
    }

    /// <summary>
    /// Elimina una película y sus funciones. No se permite si alguna de sus
    /// funciones ya tiene boletos vendidos, porque esos boletos dejarían de funcionar.
    /// </summary>
    public (bool ok, string error) DeleteMovie(int id)
    {
        using var db = Db();
        var movie = db.Movies.Find(id);
        if (movie == null) return (false, "La película no existe.");

        var shows = db.Showtimes.Where(s => s.MovieId == id);
        if (db.Orders.Any(o => shows.Any(s => s.Id == o.ShowtimeId)))
            return (false, "No se puede eliminar: ya hay boletos vendidos para esta película. Podés cambiar su estado a \"Fuera de cartelera\".");

        db.Showtimes.RemoveRange(shows);
        db.Movies.Remove(movie);
        db.SaveChanges();
        return (true, "");
    }

    // =====================================================================
    // Administración: funciones
    // =====================================================================

    public void AddShow(Showtime show)
    {
        using var db = Db();
        show.Id = 0;
        db.Showtimes.Add(show);
        db.SaveChanges();
    }

    public (bool ok, string error) DeleteShow(int id)
    {
        using var db = Db();
        var show = db.Showtimes.Find(id);
        if (show == null) return (false, "La función no existe.");
        if (db.Orders.Any(o => o.ShowtimeId == id))
            return (false, "No se puede eliminar una función con boletos vendidos.");

        db.Showtimes.Remove(show);
        db.SaveChanges();
        return (true, "");
    }

    // =====================================================================
    // Administración: cines
    // =====================================================================

    public void SaveTheater(Theater theater)
    {
        using (var db = Db())
        {
            if (theater.Id > 0 && db.Theaters.Any(t => t.Id == theater.Id))
            {
                db.Theaters.Update(theater);
            }
            else
            {
                theater.Id = 0;
                db.Theaters.Add(theater);
            }
            db.SaveChanges();
        }
        EnsureUpcomingShowtimes(force: true); // un cine nuevo recibe funciones automáticamente
    }

    public (bool ok, string error) DeleteTheater(int id)
    {
        using var db = Db();
        var theater = db.Theaters.Find(id);
        if (theater == null) return (false, "El cine no existe.");

        var shows = db.Showtimes.Where(s => s.TheaterId == id);
        if (db.Orders.Any(o => shows.Any(s => s.Id == o.ShowtimeId)))
            return (false, "No se puede eliminar: este cine tiene boletos vendidos.");

        db.Showtimes.RemoveRange(shows);
        db.Theaters.Remove(theater);
        db.SaveChanges();
        return (true, "");
    }

    // =====================================================================
    // Administración: dulcería
    // =====================================================================

    public void SaveSnack(Snack snack)
    {
        using var db = Db();
        if (snack.Id > 0 && db.Snacks.Any(s => s.Id == snack.Id))
        {
            db.Snacks.Update(snack);
        }
        else
        {
            snack.Id = 0;
            db.Snacks.Add(snack);
        }
        db.SaveChanges();
    }

    /// <summary>
    /// Elimina un producto. Si ya se vendió, solo se desactiva para que los
    /// comprobantes anteriores sigan mostrando su nombre.
    /// </summary>
    public string DeleteSnack(int id)
    {
        using var db = Db();
        var snack = db.Snacks.Find(id);
        if (snack == null) return "El producto no existe.";

        if (db.OrderItems.Any(i => i.SnackId == id))
        {
            snack.Active = false;
            db.SaveChanges();
            return "El producto ya tiene ventas, así que se desactivó en lugar de eliminarse.";
        }

        db.Snacks.Remove(snack);
        db.SaveChanges();
        return "Producto eliminado.";
    }
}
