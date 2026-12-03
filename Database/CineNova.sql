/* =====================================================================
   CineNova - Script de base de datos (SQL Server)
   ---------------------------------------------------------------------
   Crea la base "CineNova", sus tablas, relaciones y datos iniciales.

   Cómo ejecutarlo:
     1. Abrí SQL Server Management Studio y conectate a tu servidor
        (por ejemplo "(localdb)\MSSQLLocalDB").
     2. Abrí este archivo y presioná F5 (Ejecutar).

   ⚠ Si la base ya existe, el script BORRA y vuelve a crear las tablas,
     así que se pierden las compras registradas.

   Las funciones (horarios) no se insertan aquí: la aplicación las genera
   automáticamente para los próximos 7 días al iniciar.

   Usuario administrador: admin@cinenova.local / Admin123!
   ===================================================================== */

IF DB_ID(N'CineNova') IS NULL
    CREATE DATABASE CineNova;
GO

USE CineNova;
GO

-- Necesario para el índice filtrado y las columnas JSON (SSMS ya lo trae activado; sqlcmd no).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------
   Eliminar tablas anteriores (en orden inverso a sus dependencias)
   --------------------------------------------------------------------- */
DROP VIEW  IF EXISTS dbo.vw_VentasPorPelicula;
DROP VIEW  IF EXISTS dbo.vw_OcupacionFunciones;
DROP TABLE IF EXISTS dbo.OrderItems;
DROP TABLE IF EXISTS dbo.OrderSeats;
DROP TABLE IF EXISTS dbo.Orders;
DROP TABLE IF EXISTS dbo.Showtimes;
DROP TABLE IF EXISTS dbo.Users;
DROP TABLE IF EXISTS dbo.Snacks;
DROP TABLE IF EXISTS dbo.Theaters;
DROP TABLE IF EXISTS dbo.Movies;
GO

/* ---------------------------------------------------------------------
   Películas
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Movies (
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Movies PRIMARY KEY,
    Title       NVARCHAR(180) NOT NULL,
    Genre       NVARCHAR(80)  NOT NULL CONSTRAINT DF_Movies_Genre      DEFAULT N'',
    Synopsis    NVARCHAR(MAX) NOT NULL CONSTRAINT DF_Movies_Synopsis   DEFAULT N'',
    Poster      NVARCHAR(500) NOT NULL CONSTRAINT DF_Movies_Poster     DEFAULT N'',
    Backdrop    NVARCHAR(500) NOT NULL CONSTRAINT DF_Movies_Backdrop   DEFAULT N'',
    Cast        NVARCHAR(500) NOT NULL CONSTRAINT DF_Movies_Cast       DEFAULT N'',
    Director    NVARCHAR(120) NOT NULL CONSTRAINT DF_Movies_Director   DEFAULT N'',
    TrailerUrl  NVARCHAR(300) NOT NULL CONSTRAINT DF_Movies_TrailerUrl DEFAULT N'',
    Status      NVARCHAR(30)  NOT NULL CONSTRAINT DF_Movies_Status     DEFAULT N'En cartelera',
    ReleaseDate DATE          NULL,
    Minutes     INT           NOT NULL,
    Rating      NVARCHAR(10)  NOT NULL CONSTRAINT DF_Movies_Rating     DEFAULT N'',
    CONSTRAINT CK_Movies_Status  CHECK (Status IN (N'Próximamente', N'En estreno', N'En cartelera', N'Fuera de cartelera')),
    CONSTRAINT CK_Movies_Minutes CHECK (Minutes BETWEEN 1 AND 600)
);
GO

/* ---------------------------------------------------------------------
   Cines (Formats y Services guardan listas en formato JSON)
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Theaters (
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Theaters PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    City        NVARCHAR(60)  NOT NULL,
    Address     NVARCHAR(250) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL CONSTRAINT DF_Theaters_Description DEFAULT N'',
    Hours       NVARCHAR(120) NOT NULL CONSTRAINT DF_Theaters_Hours       DEFAULT N'',
    Email       NVARCHAR(150) NOT NULL CONSTRAINT DF_Theaters_Email       DEFAULT N'',
    Image       NVARCHAR(500) NOT NULL CONSTRAINT DF_Theaters_Image       DEFAULT N'',
    Rooms       INT           NOT NULL CONSTRAINT DF_Theaters_Rooms       DEFAULT 4,
    Formats     NVARCHAR(MAX) NOT NULL CONSTRAINT DF_Theaters_Formats     DEFAULT N'["2D"]',
    Services    NVARCHAR(MAX) NOT NULL CONSTRAINT DF_Theaters_Services    DEFAULT N'[]',
    MapQuery    NVARCHAR(250) NOT NULL CONSTRAINT DF_Theaters_MapQuery    DEFAULT N'',
    CONSTRAINT CK_Theaters_Rooms    CHECK (Rooms BETWEEN 1 AND 40),
    CONSTRAINT CK_Theaters_Formats  CHECK (ISJSON(Formats) = 1),
    CONSTRAINT CK_Theaters_Services CHECK (ISJSON(Services) = 1)
);
GO

/* ---------------------------------------------------------------------
   Funciones (horarios)
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Showtimes (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Showtimes PRIMARY KEY,
    MovieId   INT           NOT NULL CONSTRAINT FK_Showtimes_Movies   REFERENCES dbo.Movies(Id),
    TheaterId INT           NOT NULL CONSTRAINT FK_Showtimes_Theaters REFERENCES dbo.Theaters(Id),
    Room      NVARCHAR(50)  NOT NULL,
    Format    NVARCHAR(20)  NOT NULL CONSTRAINT DF_Showtimes_Format DEFAULT N'2D',
    Starts    DATETIME2(0)  NOT NULL,
    Price     DECIMAL(10,2) NOT NULL,
    CONSTRAINT CK_Showtimes_Price  CHECK (Price > 0),
    CONSTRAINT CK_Showtimes_Format CHECK (Format IN (N'2D', N'3D', N'Nova VIP', N'Nova MAX'))
);
GO

CREATE INDEX IX_Showtimes_Movie_Starts   ON dbo.Showtimes (MovieId, Starts);
CREATE INDEX IX_Showtimes_Theater_Starts ON dbo.Showtimes (TheaterId, Starts);
GO

/* ---------------------------------------------------------------------
   Dulcería
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Snacks (
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Snacks PRIMARY KEY,
    Name        NVARCHAR(80)  NOT NULL,
    Category    NVARCHAR(20)  NOT NULL,
    Description NVARCHAR(300) NOT NULL CONSTRAINT DF_Snacks_Description DEFAULT N'',
    Price       DECIMAL(10,2) NOT NULL,
    Emoji       NVARCHAR(8)   NOT NULL CONSTRAINT DF_Snacks_Emoji  DEFAULT N'🍿',
    Image       NVARCHAR(500) NOT NULL CONSTRAINT DF_Snacks_Image  DEFAULT N'',
    Active      BIT           NOT NULL CONSTRAINT DF_Snacks_Active DEFAULT 1,
    CONSTRAINT CK_Snacks_Price    CHECK (Price > 0),
    CONSTRAINT CK_Snacks_Category CHECK (Category IN (N'Combos', N'Palomitas', N'Bebidas', N'Snacks'))
);
GO

/* ---------------------------------------------------------------------
   Usuarios
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Admin        BIT           NOT NULL CONSTRAINT DF_Users_Admin   DEFAULT 0,
    Created      DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_Created DEFAULT SYSDATETIME(),
    -- Confirmación del correo: la cuenta se activa con el enlace enviado por Gmail.
    EmailConfirmed        BIT           NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 0,
    ConfirmationTokenHash NVARCHAR(64)  NULL,  -- SHA-256 del código; el código real solo viaja en el correo
    ConfirmationExpires   DATETIME2(0)  NULL
);
GO

-- Solo puede existir UN administrador: índice único filtrado sobre Admin = 1.
CREATE UNIQUE INDEX UQ_Users_SingleAdmin ON dbo.Users (Admin) WHERE Admin = 1;
GO

/* ---------------------------------------------------------------------
   Compras
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Orders (
    Id         NVARCHAR(10)  NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    UserId     INT           NOT NULL CONSTRAINT FK_Orders_Users     REFERENCES dbo.Users(Id),
    ShowtimeId INT           NOT NULL CONSTRAINT FK_Orders_Showtimes REFERENCES dbo.Showtimes(Id),
    Coupon     NVARCHAR(20)  NOT NULL CONSTRAINT DF_Orders_Coupon  DEFAULT N'',
    Total      DECIMAL(10,2) NOT NULL,
    Created    DATETIME2(0)  NOT NULL CONSTRAINT DF_Orders_Created DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Orders_Total CHECK (Total >= 0)
);
GO

CREATE INDEX IX_Orders_UserId     ON dbo.Orders (UserId);
CREATE INDEX IX_Orders_ShowtimeId ON dbo.Orders (ShowtimeId);
GO

/* Butacas de cada compra.
   La restricción UQ_OrderSeats_Showtime_Seat impide, a nivel de base de datos,
   que la misma butaca se venda dos veces para la misma función. */
CREATE TABLE dbo.OrderSeats (
    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderSeats PRIMARY KEY,
    OrderId    NVARCHAR(10) NOT NULL CONSTRAINT FK_OrderSeats_Orders    REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    ShowtimeId INT          NOT NULL CONSTRAINT FK_OrderSeats_Showtimes REFERENCES dbo.Showtimes(Id),
    Seat       NVARCHAR(3)  NOT NULL,
    CONSTRAINT UQ_OrderSeats_Showtime_Seat UNIQUE (ShowtimeId, Seat)
);
GO

/* Productos de dulcería de cada compra (con el precio al momento de la venta). */
CREATE TABLE dbo.OrderItems (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId   NVARCHAR(10)  NOT NULL CONSTRAINT FK_OrderItems_Orders REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    SnackId   INT           NOT NULL CONSTRAINT FK_OrderItems_Snacks REFERENCES dbo.Snacks(Id),
    Quantity  INT           NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity BETWEEN 1 AND 20)
);
GO

CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems (OrderId);
GO

/* =====================================================================
   Datos iniciales
   ===================================================================== */
-- PelÃ­culas
SET IDENTITY_INSERT dbo.Movies ON;
INSERT INTO dbo.Movies (Id, Title, Genre, Synopsis, Poster, Backdrop, Cast, Director, TrailerUrl, Status, ReleaseDate, Minutes, Rating) VALUES
(1, N'Horizonte Infinito', N'Ciencia ficción', N'Una expedición descubre un misterio en los confines del universo.', N'https://images.unsplash.com/photo-1446776811953-b23d57bd21aa?w=700', N'https://images.unsplash.com/photo-1446776811953-b23d57bd21aa?w=1800', N'Lucía Ferrer, Tomás Reyes, Andrés Vega', N'Elena Marín', N'', N'En estreno', NULL, 132, N'B');
INSERT INTO dbo.Movies (Id, Title, Genre, Synopsis, Poster, Backdrop, Cast, Director, TrailerUrl, Status, ReleaseDate, Minutes, Rating) VALUES
(2, N'La Última Noche', N'Suspenso', N'Una ciudad guarda un secreto que despierta al anochecer.', N'https://images.unsplash.com/photo-1519608487953-e999c86e7455?w=700', N'https://images.unsplash.com/photo-1519608487953-e999c86e7455?w=1800', N'Carla Duarte, Iván Ortega', N'Martín Solís', N'', N'En cartelera', NULL, 109, N'C');
INSERT INTO dbo.Movies (Id, Title, Genre, Synopsis, Poster, Backdrop, Cast, Director, TrailerUrl, Status, ReleaseDate, Minutes, Rating) VALUES
(3, N'Reinos Perdidos', N'Aventura', N'Una travesía hacia una civilización olvidada.', N'https://images.unsplash.com/photo-1464822759023-fed622ff2c3b?w=700', N'https://images.unsplash.com/photo-1464822759023-fed622ff2c3b?w=1800', N'Diego Paz, Valeria Cruz, Hugo León', N'Sofía Rivas', N'', N'En cartelera', NULL, 124, N'A');
INSERT INTO dbo.Movies (Id, Title, Genre, Synopsis, Poster, Backdrop, Cast, Director, TrailerUrl, Status, ReleaseDate, Minutes, Rating) VALUES
(4, N'Luces de la Ciudad', N'Drama', N'Dos destinos se cruzan en una ciudad llena de historias.', N'https://images.unsplash.com/photo-1519501025264-65ba15a82390?w=700', N'https://images.unsplash.com/photo-1519501025264-65ba15a82390?w=1800', N'Mariana Soto, Pablo Ríos', N'Rafael Núñez', N'', N'En cartelera', NULL, 98, N'B');
INSERT INTO dbo.Movies (Id, Title, Genre, Synopsis, Poster, Backdrop, Cast, Director, TrailerUrl, Status, ReleaseDate, Minutes, Rating) VALUES
(5, N'Michael', N'Drama,Bibliografia', N'La historia de los comienzos del Rey del Pop 
Conoce el lado humano jamas visto de la leyenda ', N'https://m.media-amazon.com/images/M/MV5BNzllNmRlN2EtMDQyOC00ODJjLTg4OWQtZDNmNGU3YzlkNjc1XkEyXkFqcGc@._V1_QL75_UX190_CR0,0,190,281_.jpg', N'https://www.nme.com/wp-content/uploads/2026/02/michael_film_poster.jpg', N'Jaafar Jackson', N'Antonie Fuqua', N'https://youtu.be/AuYmKbtnmEA?si=OLuhK7Wt7zfX5VO2', N'Próximamente', '2026-04-23', 130, N'+10');
SET IDENTITY_INSERT dbo.Movies OFF;
GO

-- Cines
SET IDENTITY_INSERT dbo.Theaters ON;
INSERT INTO dbo.Theaters (Id, Name, City, Address, Description, Hours, Email, Image, Rooms, Formats, Services, MapQuery) VALUES
(1, N'CineNova Galerías', N'Managua', N'Centro Comercial Galerías Santo Domingo, 3.er nivel, Carretera a Masaya km 7', N'Nuestro complejo insignia: salas de lujo, butacas reclinables y la mejor experiencia VIP de la ciudad.', N'Lunes a domingo · 1:00 p. m. – 11:30 p. m.', N'galerias@cinenova.local', N'https://images.unsplash.com/photo-1517604931442-7e0c8ed2963c?w=1200', 8, N'["2D","3D","Nova VIP"]', N'["Butacas reclinables","Estacionamiento","Accesibilidad","Dulcería premium"]', N'Galerías Santo Domingo, Managua, Nicaragua');
INSERT INTO dbo.Theaters (Id, Name, City, Address, Description, Hours, Email, Image, Rooms, Formats, Services, MapQuery) VALUES
(2, N'CineNova Metrocentro', N'Managua', N'Centro Comercial Metrocentro, planta alta, Rotonda Rubén Darío', N'En el corazón de Managua, con la pantalla gigante Nova MAX y sonido envolvente.', N'Lunes a domingo · 12:30 p. m. – 11:00 p. m.', N'metrocentro@cinenova.local', N'https://images.unsplash.com/photo-1595769816263-9b910be24d5f?w=1200', 6, N'["2D","3D","Nova MAX"]', N'["Pantalla gigante","Sonido envolvente","Accesibilidad","Estacionamiento"]', N'Metrocentro, Managua, Nicaragua');
INSERT INTO dbo.Theaters (Id, Name, City, Address, Description, Hours, Email, Image, Rooms, Formats, Services, MapQuery) VALUES
(3, N'CineNova Plaza', N'Masaya', N'Plaza comercial frente al Parque Central de Masaya', N'El cine de la familia en Masaya: precios accesibles y estrenos cada semana.', N'Martes a domingo · 2:00 p. m. – 10:30 p. m.', N'plaza@cinenova.local', N'https://images.unsplash.com/photo-1536440136628-849c177e76a1?w=1200', 4, N'["2D","3D"]', N'["Precios familiares","Accesibilidad","Dulcería"]', N'Parque Central, Masaya, Nicaragua');
SET IDENTITY_INSERT dbo.Theaters OFF;
GO

-- DulcerÃ­a
SET IDENTITY_INSERT dbo.Snacks ON;
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(1, N'Palomitas grandes', N'Palomitas', N'Recién hechas, con mantequilla o naturales. Tamaño grande para compartir.', 120, N'🍿', N'/img/combos/palomitas.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(2, N'Refresco grande', N'Bebidas', N'Bebida gaseosa de 32 oz con hielo. Sabor a elección.', 65, N'🥤', N'/img/combos/refresco.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(3, N'Nachos con queso', N'Snacks', N'Totopos crujientes con queso fundido y jalapeños.', 110, N'🧀', N'/img/combos/nachos.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(4, N'Combo pareja', N'Combos', N'1 palomitas grandes + 2 refrescos grandes. Ideal para dos.', 270, N'🍿', N'/img/combos/combo-pareja.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(5, N'Combo individual', N'Combos', N'1 palomitas medianas + 1 refresco grande.', 170, N'🍿', N'/img/combos/combo-individual.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(6, N'Combo familiar', N'Combos', N'2 palomitas grandes + 1 nachos + 4 refrescos medianos.', 420, N'🍿', N'/img/combos/combo-familiar.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(7, N'Hot dog clásico', N'Snacks', N'Pan suave, salchicha jumbo, mostaza y kétchup.', 95, N'🌭', N'/img/combos/hot-dog.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(8, N'Dulces surtidos', N'Snacks', N'Chocolates y gomitas para acompañar tu película.', 60, N'🍬', N'/img/combos/dulces.svg', 1);
INSERT INTO dbo.Snacks (Id, Name, Category, Description, Price, Emoji, Image, Active) VALUES
(9, N'Agua purificada', N'Bebidas', N'Botella de 600 ml.', 40, N'💧', N'/img/combos/agua.svg', 1);
SET IDENTITY_INSERT dbo.Snacks OFF;
GO

-- Usuarios (las contraseÃ±as estÃ¡n cifradas con el PasswordHasher de ASP.NET Core)
SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (Id, Name, Email, PasswordHash, Admin, Created) VALUES
(1, N'Administrador', N'admin@cinenova.local', N'AQAAAAIAAYagAAAAELzIRqd310wLNirKcXGnwaImqVmURNHBLjn4o3zynHkTIEDAYqVQUY4LQB34HdIPBQ==', 1, '2026-11-30T10:14:16');
SET IDENTITY_INSERT dbo.Users OFF;
GO

-- El administrador no necesita confirmar su correo.
UPDATE dbo.Users SET EmailConfirmed = 1 WHERE Admin = 1;
GO

/* =====================================================================
   Vistas para reportes
   ===================================================================== */

-- Boletos vendidos y total recaudado por película.
CREATE VIEW dbo.vw_VentasPorPelicula AS
SELECT
    m.Id,
    m.Title                        AS Pelicula,
    COUNT(o.Id)                    AS Compras,
    ISNULL(SUM(b.Cantidad), 0)     AS Boletos,
    ISNULL(SUM(o.Total), 0)        AS Total
FROM dbo.Movies m
LEFT JOIN dbo.Showtimes sh ON sh.MovieId = m.Id
LEFT JOIN dbo.Orders o     ON o.ShowtimeId = sh.Id
LEFT JOIN (SELECT OrderId, COUNT(*) AS Cantidad
           FROM dbo.OrderSeats
           GROUP BY OrderId) b ON b.OrderId = o.Id
GROUP BY m.Id, m.Title;
GO

-- Ocupación de cada función (80 butacas por sala).
CREATE VIEW dbo.vw_OcupacionFunciones AS
SELECT
    sh.Id                    AS FuncionId,
    m.Title                  AS Pelicula,
    t.Name                   AS Cine,
    sh.Room                  AS Sala,
    sh.Format                AS Formato,
    sh.Starts                AS Inicio,
    COUNT(s.Id)              AS Vendidas,
    80 - COUNT(s.Id)         AS Disponibles,
    CAST(COUNT(s.Id) * 100.0 / 80 AS DECIMAL(5,1)) AS PorcentajeOcupacion
FROM dbo.Showtimes sh
JOIN dbo.Movies m          ON m.Id = sh.MovieId
JOIN dbo.Theaters t        ON t.Id = sh.TheaterId
LEFT JOIN dbo.OrderSeats s ON s.ShowtimeId = sh.Id
GROUP BY sh.Id, m.Title, t.Name, sh.Room, sh.Format, sh.Starts;
GO

/* =====================================================================
   Consultas de ejemplo (seleccioná una y presioná F5)
   ---------------------------------------------------------------------
   SELECT * FROM dbo.Movies;
   SELECT * FROM dbo.vw_VentasPorPelicula ORDER BY Boletos DESC;
   SELECT * FROM dbo.vw_OcupacionFunciones WHERE Inicio > SYSDATETIME() ORDER BY Inicio;

   -- Detalle de una compra con sus butacas y productos:
   SELECT o.Id, u.Name, m.Title, sh.Starts, s.Seat
   FROM dbo.Orders o
   JOIN dbo.Users u       ON u.Id = o.UserId
   JOIN dbo.Showtimes sh  ON sh.Id = o.ShowtimeId
   JOIN dbo.Movies m      ON m.Id = sh.MovieId
   JOIN dbo.OrderSeats s  ON s.OrderId = o.Id;

   -- Cines con sus formatos (columna JSON):
   SELECT t.Name, f.value AS Formato
   FROM dbo.Theaters t CROSS APPLY OPENJSON(t.Formats) f;
   ===================================================================== */
