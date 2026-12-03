/* =====================================================================
   CineNova - Actualización 02: confirmación de correo y un solo administrador
   ---------------------------------------------------------------------
   Ejecutalo UNA vez sobre una base creada con la versión anterior de
   CineNova.sql. NO borra datos. (Si creás la base desde cero con el
   CineNova.sql actual, este script no hace falta.)
   ===================================================================== */

USE CineNova;
GO

-- Necesario para crear el índice filtrado (SSMS ya lo trae activado; sqlcmd no).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Columnas para confirmar el correo.
IF COL_LENGTH('dbo.Users', 'EmailConfirmed') IS NULL
    ALTER TABLE dbo.Users ADD EmailConfirmed BIT NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 0;
IF COL_LENGTH('dbo.Users', 'ConfirmationTokenHash') IS NULL
    ALTER TABLE dbo.Users ADD ConfirmationTokenHash NVARCHAR(64) NULL;
IF COL_LENGTH('dbo.Users', 'ConfirmationExpires') IS NULL
    ALTER TABLE dbo.Users ADD ConfirmationExpires DATETIME2(0) NULL;
GO

-- 2. Las cuentas que ya existían se consideran confirmadas.
UPDATE dbo.Users SET EmailConfirmed = 1 WHERE ConfirmationTokenHash IS NULL;
GO

-- 3. Un solo administrador: se conserva el de menor Id y el resto pasa a cliente.
UPDATE dbo.Users
SET Admin = 0
WHERE Admin = 1 AND Id <> (SELECT MIN(Id) FROM dbo.Users WHERE Admin = 1);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Users_SingleAdmin' AND object_id = OBJECT_ID('dbo.Users'))
    CREATE UNIQUE INDEX UQ_Users_SingleAdmin ON dbo.Users (Admin) WHERE Admin = 1;
GO

SELECT Id, Name, Email, Admin, EmailConfirmed FROM dbo.Users ORDER BY Id;
GO
