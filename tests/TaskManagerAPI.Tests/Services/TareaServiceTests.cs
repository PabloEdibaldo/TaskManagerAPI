using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagerAPI.DTOs.Tareas;
using TaskManagerAPI.Models;
using TaskManagerAPI.Repositories.Interfaces;
using TaskManagerAPI.Services;
using TaskManagerAPI.Services.Interfaces;
using Xunit;

namespace TaskManagerAPI.Tests.Services;

/// <summary>
/// Suite de pruebas unitarias para <see cref="TareaService"/>.
/// Utiliza Moq para aislar las dependencias externas (repositorios) y
/// FluentAssertions para afirmaciones expresivas.
/// </summary>
public class TareaServiceTests
{
    // -------------------------------------------------------
    // Fixtures compartidos
    // -------------------------------------------------------
    private readonly Mock<ITareaRepository>    _tareaRepoMock   = new();
    private readonly Mock<IUsuarioRepository>  _usuarioRepoMock = new();
    private readonly Mock<ILogger<TareaService>> _loggerMock    = new();

    private TareaService CrearServicio() =>
        new(_tareaRepoMock.Object, _usuarioRepoMock.Object, _loggerMock.Object);

    // -------------------------------------------------------
    // Test 1: ObtenerPorFiltrosAsync — usuario normal solo ve sus tareas
    // -------------------------------------------------------
    [Fact]
    public async Task ObtenerPorFiltrosAsync_UsuarioNormal_SoloVeSusPropiasTareas()
    {
        // Arrange
        const int usuarioId = 5;
        var filtros  = new TareaFiltrosDto { Pagina = 1, TamanoPag = 10 };
        var esperado = new List<TareaResponseDto>
        {
            new() { Id = 1, UsuarioId = usuarioId, Titulo = "Tarea A", Estado = EstadoTarea.Pendiente }
        };

        _tareaRepoMock
            .Setup(r => r.ObtenerPorFiltrosSpAsync(It.Is<TareaFiltrosDto>(f => f.UsuarioId == usuarioId)))
            .ReturnsAsync((esperado, 1));

        var service = CrearServicio();

        // Act
        var resultado = await service.ObtenerPorFiltrosAsync(filtros, usuarioId, "User");

        // Assert
        resultado.Total.Should().Be(1);
        resultado.Items.Should().HaveCount(1);
        resultado.Items.First().UsuarioId.Should().Be(usuarioId);

        // Verificar que el filtro se forzó al usuarioId actual
        _tareaRepoMock.Verify(
            r => r.ObtenerPorFiltrosSpAsync(It.Is<TareaFiltrosDto>(f => f.UsuarioId == usuarioId)),
            Times.Once);
    }

    // -------------------------------------------------------
    // Test 2: ObtenerPorFiltrosAsync — Admin puede ver todas las tareas
    // -------------------------------------------------------
    [Fact]
    public async Task ObtenerPorFiltrosAsync_Admin_PuedeFiltrarPorCualquierUsuario()
    {
        // Arrange
        const int adminId    = 1;
        const int targetId   = 3;
        var filtros = new TareaFiltrosDto { UsuarioId = targetId, Pagina = 1, TamanoPag = 10 };
        var esperado = new List<TareaResponseDto>
        {
            new() { Id = 2, UsuarioId = targetId, Titulo = "Tarea B", Estado = EstadoTarea.EnProgreso }
        };

        _tareaRepoMock
            .Setup(r => r.ObtenerPorFiltrosSpAsync(It.Is<TareaFiltrosDto>(f => f.UsuarioId == targetId)))
            .ReturnsAsync((esperado, 1));

        var service = CrearServicio();

        // Act
        var resultado = await service.ObtenerPorFiltrosAsync(filtros, adminId, "Admin");

        // Assert
        resultado.Items.Should().ContainSingle(t => t.UsuarioId == targetId);
        _tareaRepoMock.Verify(
            r => r.ObtenerPorFiltrosSpAsync(It.Is<TareaFiltrosDto>(f => f.UsuarioId == targetId)),
            Times.Once);
    }

    // -------------------------------------------------------
    // Test 3: ObtenerPorIdAsync — lanza excepción si tarea no existe
    // -------------------------------------------------------
    [Fact]
    public async Task ObtenerPorIdAsync_TareaNoExiste_LanzaKeyNotFoundException()
    {
        // Arrange
        _tareaRepoMock
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<int>()))
            .ReturnsAsync((Tarea?)null);

        var service = CrearServicio();

        // Act
        Func<Task> act = () => service.ObtenerPorIdAsync(999, 1, "Admin");

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*999*");
    }

    // -------------------------------------------------------
    // Test 4: ObtenerPorIdAsync — usuario normal no puede ver tarea ajena
    // -------------------------------------------------------
    [Fact]
    public async Task ObtenerPorIdAsync_UsuarioNormal_NoVeTareaAjena_LanzaUnauthorized()
    {
        // Arrange
        var tareaAjena = new Tarea
        {
            Id        = 10,
            Titulo    = "Tarea Ajena",
            UsuarioId = 99,   // pertenece a otro usuario
            Estado    = EstadoTarea.Pendiente,
            Usuario   = new Usuario { Id = 99, Nombre = "Otro", Email = "otro@test.com" }
        };

        _tareaRepoMock
            .Setup(r => r.ObtenerPorIdAsync(10))
            .ReturnsAsync(tareaAjena);

        var service = CrearServicio();

        // Act: usuario Id=5 intenta ver tarea de usuario Id=99
        Func<Task> act = () => service.ObtenerPorIdAsync(10, usuarioIdActual: 5, "User");

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*permiso*");
    }

    // -------------------------------------------------------
    // Test 5: CrearAsync — usuario normal no puede asignar tarea a otro usuario
    // -------------------------------------------------------
    [Fact]
    public async Task CrearAsync_UsuarioNormal_SeAutoAsignaLaTarea()
    {
        // Arrange
        const int usuarioId = 7;
        var dto = new TareaCreateDto
        {
            Titulo    = "Mi nueva tarea",
            UsuarioId = 99  // intenta asignar a otro (será ignorado para User)
        };

        Tarea? tareaGuardada = null;
        _tareaRepoMock
            .Setup(r => r.CrearAsync(It.IsAny<Tarea>()))
            .Callback<Tarea>(t => { tareaGuardada = t; t.Id = 1; })
            .ReturnsAsync((Tarea t) => t);

        // Configurar ObtenerPorIdAsync para la recarga post-creación
        _tareaRepoMock
            .Setup(r => r.ObtenerPorIdAsync(1))
            .ReturnsAsync(() => new Tarea
            {
                Id        = 1,
                Titulo    = dto.Titulo,
                UsuarioId = usuarioId,
                Estado    = EstadoTarea.Pendiente,
                Usuario   = new Usuario { Id = usuarioId, Nombre = "Juan", Email = "juan@test.com" }
            });

        var service = CrearServicio();

        // Act
        var resultado = await service.CrearAsync(dto, usuarioId, "User");

        // Assert
        tareaGuardada.Should().NotBeNull();
        tareaGuardada!.UsuarioId.Should().Be(usuarioId, "un User no puede asignar tareas a otros usuarios");
        resultado.UsuarioId.Should().Be(usuarioId);
        resultado.Estado.Should().Be(EstadoTarea.Pendiente);
    }

    // -------------------------------------------------------
    // Test 6: EliminarAsync — lanza excepción si tarea no existe
    // -------------------------------------------------------
    [Fact]
    public async Task EliminarAsync_TareaNoExiste_LanzaKeyNotFoundException()
    {
        // Arrange
        _tareaRepoMock
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<int>()))
            .ReturnsAsync((Tarea?)null);

        var service = CrearServicio();

        // Act
        Func<Task> act = () => service.EliminarAsync(404);

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*404*");

        _tareaRepoMock.Verify(r => r.EliminarAsync(It.IsAny<Tarea>()), Times.Never);
    }

    // -------------------------------------------------------
    // Test 7: ActualizarAsync — valida estado inválido
    // -------------------------------------------------------
    [Fact]
    public async Task ActualizarAsync_EstadoInvalido_LanzaArgumentException()
    {
        // Arrange
        var tareaExistente = new Tarea
        {
            Id        = 5,
            Titulo    = "Tarea existente",
            UsuarioId = 1,
            Estado    = EstadoTarea.Pendiente,
            Usuario   = new Usuario { Id = 1, Nombre = "Admin", Email = "admin@test.com" }
        };

        _tareaRepoMock
            .Setup(r => r.ObtenerPorIdAsync(5))
            .ReturnsAsync(tareaExistente);

        var dto = new TareaUpdateDto { Estado = "EstadoInvalido" };
        var service = CrearServicio();

        // Act
        Func<Task> act = () => service.ActualizarAsync(5, dto, 1, "Admin");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Estado inválido*");
    }
}
