namespace CineNova.Models;

/// <summary>Datos de la página "Comprar boletos".</summary>
public class BookingSearchViewModel
{
    public List<Theater> Theaters { get; set; } = new();
    public List<Movie> Movies { get; set; } = new();
    public int? TheaterId { get; set; }
    public int? MovieId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public List<DateTime> Dates { get; set; } = new();

    /// <summary>Resultados: cada película con sus funciones agrupadas por cine.</summary>
    public List<(Movie Movie, List<(Theater Theater, List<Showtime> Shows)> Theaters)> Results { get; set; } = new();
}

/// <summary>Una compra con sus datos relacionados, para listados.</summary>
public class OrderRow
{
    public Order Order { get; set; } = null!;
    public UserRecord? User { get; set; }
    public Showtime? Show { get; set; }
    public Movie? Movie { get; set; }
    public Theater? Theater { get; set; }
}

/// <summary>Indicadores del panel de administración.</summary>
public class DashboardViewModel
{
    public decimal TotalSales { get; set; }
    public int TicketsSold { get; set; }
    public int OrdersCount { get; set; }
    public int UsersCount { get; set; }
    public int MoviesShowing { get; set; }
    public int UpcomingShows { get; set; }
    public decimal TicketSales { get; set; }
    public decimal SnackSales { get; set; }

    public List<(DateTime Day, decimal Total)> SalesByDay { get; set; } = new();
    public List<(Movie Movie, int Tickets, decimal Total)> TopMovies { get; set; } = new();
    public List<(Theater Theater, int Tickets, decimal Total)> SalesByTheater { get; set; } = new();
    public List<(Snack Snack, int Quantity)> TopSnacks { get; set; } = new();
    public List<OrderRow> RecentOrders { get; set; } = new();
}
