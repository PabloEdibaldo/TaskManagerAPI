-- =============================================================
--  TaskManager API — Script de Inicialización de Base de Datos
--  Compatible con MySQL 8.0+
--  Ejecutar como usuario con permisos de CREATE DATABASE
-- =============================================================

-- Crear base de datos
CREATE DATABASE IF NOT EXISTS taskmanager_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE taskmanager_db;

-- =============================================================
-- Tabla: Usuarios
-- =============================================================
CREATE TABLE IF NOT EXISTS Usuarios (
    Id          INT           NOT NULL AUTO_INCREMENT,
    Nombre      VARCHAR(100)  NOT NULL,
    Email       VARCHAR(150)  NOT NULL,
    Password    VARCHAR(255)  NOT NULL,  -- BCrypt hash
    Rol         VARCHAR(20)   NOT NULL DEFAULT 'User',  -- 'Admin' | 'User'
    Activo      TINYINT(1)    NOT NULL DEFAULT 1,
    FechaCreacion DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaActualizacion DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT PK_Usuarios PRIMARY KEY (Id),
    CONSTRAINT UQ_Usuarios_Email UNIQUE (Email),
    CONSTRAINT CHK_Usuarios_Rol CHECK (Rol IN ('Admin', 'User'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- =============================================================
-- Tabla: Tareas
-- =============================================================
CREATE TABLE IF NOT EXISTS Tareas (
    Id              INT           NOT NULL AUTO_INCREMENT,
    Titulo          VARCHAR(200)  NOT NULL,
    Descripcion     TEXT          NULL,
    FechaVencimiento DATE         NULL,
    Estado          VARCHAR(30)   NOT NULL DEFAULT 'Pendiente',  -- 'Pendiente' | 'EnProgreso' | 'Completada'
    UsuarioId       INT           NOT NULL,
    FechaCreacion   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FechaActualizacion DATETIME   NULL ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT PK_Tareas PRIMARY KEY (Id),
    CONSTRAINT FK_Tareas_Usuarios FOREIGN KEY (UsuarioId)
        REFERENCES Usuarios(Id) ON DELETE RESTRICT,
    CONSTRAINT CHK_Tareas_Estado CHECK (Estado IN ('Pendiente', 'EnProgreso', 'Completada'))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Índice para filtrado frecuente
CREATE INDEX IF NOT EXISTS IDX_Tareas_UsuarioId ON Tareas(UsuarioId);
CREATE INDEX IF NOT EXISTS IDX_Tareas_Estado    ON Tareas(Estado);

-- =============================================================
-- Procedimiento Almacenado: sp_GetTareasByFiltros
-- Parámetros:
--   p_UsuarioId  INT    NULL → filtra por usuario (NULL = todos)
--   p_Estado     VARCHAR NULL → filtra por estado  (NULL = todos)
--   p_Pagina     INT         → número de página (1-based)
--   p_TamanoPag  INT         → registros por página
-- =============================================================
DROP PROCEDURE IF EXISTS sp_GetTareasByFiltros;

DELIMITER $$

CREATE PROCEDURE sp_GetTareasByFiltros(
    IN p_UsuarioId  INT,
    IN p_Estado     VARCHAR(30),
    IN p_Pagina     INT,
    IN p_TamanoPag  INT
)
BEGIN
    DECLARE v_Offset INT DEFAULT 0;

    -- Validaciones básicas
    IF p_Pagina < 1   THEN SET p_Pagina   = 1;  END IF;
    IF p_TamanoPag < 1 THEN SET p_TamanoPag = 10; END IF;

    SET v_Offset = (p_Pagina - 1) * p_TamanoPag;

    -- Conteo total para paginación (devuelve primera fila con total)
    SELECT
        t.Id,
        t.Titulo,
        t.Descripcion,
        t.FechaVencimiento,
        t.Estado,
        t.UsuarioId,
        u.Nombre    AS UsuarioNombre,
        u.Email     AS UsuarioEmail,
        t.FechaCreacion,
        t.FechaActualizacion,
        COUNT(*) OVER() AS TotalRegistros
    FROM Tareas t
    INNER JOIN Usuarios u ON t.UsuarioId = u.Id
    WHERE
        (p_UsuarioId IS NULL OR t.UsuarioId = p_UsuarioId)
        AND (p_Estado IS NULL OR p_Estado = '' OR t.Estado = p_Estado)
    ORDER BY t.FechaCreacion DESC
    LIMIT p_TamanoPag OFFSET v_Offset;
END$$

DELIMITER ;

-- =============================================================
-- Datos de Prueba (Seed Data)
-- Contraseñas: Admin123! y User123! — hasheadas con BCrypt cost=12
-- Los hashes a continuación son ejemplos; el sistema los regenera al hacer register.
-- =============================================================
INSERT INTO Usuarios (Nombre, Email, Password, Rol) VALUES
(
    'Administrador',
    'admin@taskmanager.com',
    '$2a$12$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.',  -- Admin123!
    'Admin'
),
(
    'Juan Pérez',
    'juan@taskmanager.com',
    '$2a$12$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.',  -- Admin123!
    'User'
),
(
    'María López',
    'maria@taskmanager.com',
    '$2a$12$92IXUNpkjO0rOQ5byMi.Ye4oKoEa3Ro9llC/.og/at2uheWG/igi.',  -- Admin123!
    'User'
);

INSERT INTO Tareas (Titulo, Descripcion, FechaVencimiento, Estado, UsuarioId) VALUES
('Configurar servidor de producción', 'Instalar y configurar Nginx + SSL', '2026-06-01', 'Pendiente', 1),
('Revisar pull requests pendientes', 'Hay 5 PRs esperando revisión en GitHub', '2026-05-15', 'EnProgreso', 2),
('Escribir documentación técnica', 'Documentar la API con OpenAPI 3.0', '2026-05-20', 'Pendiente', 2),
('Refactorizar módulo de pagos', 'Separar en capas correctamente', '2026-06-10', 'Completada', 3),
('Implementar pruebas de integración', 'Cubrir el 80% del código crítico', '2026-06-30', 'Pendiente', 3);
