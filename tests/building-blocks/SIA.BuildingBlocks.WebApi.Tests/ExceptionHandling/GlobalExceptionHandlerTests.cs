using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SIA.BuildingBlocks.Application.Exceptions;
using SIA.BuildingBlocks.WebApi.ExceptionHandling;

namespace SIA.BuildingBlocks.WebApi.Tests.ExceptionHandling;

public sealed class GlobalExceptionHandlerTests
{
  [Theory]
  [MemberData(nameof(MappedExceptions))]
  public async Task TryHandleAsync_ShouldMapExceptionToProblemDetails(Exception exception, int expectedStatus, string expectedType)
  {
    var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
    var httpContext = CreateHttpContext();

    var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(expectedStatus, httpContext.Response.StatusCode);

    using var problem = await ReadBodyAsync(httpContext);
    Assert.Equal(expectedStatus, problem.RootElement.GetProperty("status").GetInt32());
    Assert.Equal(expectedType, problem.RootElement.GetProperty("type").GetString());
  }

  [Fact]
  public async Task TryHandleAsync_WithBadGatewayException_ShouldExposeItsMessage()
  {
    var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
    var httpContext = CreateHttpContext();

    await handler.TryHandleAsync(httpContext, new TestBadGatewayException(), CancellationToken.None);

    using var problem = await ReadBodyAsync(httpContext);
    Assert.Equal(TestBadGatewayException.DefaultMessage, problem.RootElement.GetProperty("detail").GetString());
  }

  public static TheoryData<Exception, int, string> MappedExceptions() => new()
  {
    { new TestBadGatewayException(), StatusCodes.Status502BadGateway, "https://sia/errors/bad-gateway" },
    { new TestServiceUnavailableException(), StatusCodes.Status503ServiceUnavailable, "https://sia/errors/service-unavailable" },
    { new TestNotFoundException(), StatusCodes.Status404NotFound, "https://sia/errors/not-found" },
    { new TestConflictException(), StatusCodes.Status409Conflict, "https://sia/errors/conflict" },
    { new InvalidOperationException("sin mapear"), StatusCodes.Status500InternalServerError, "https://sia/errors/internal-server-error" }
  };

  private static DefaultHttpContext CreateHttpContext()
  {
    var httpContext = new DefaultHttpContext();
    httpContext.Response.Body = new MemoryStream();
    httpContext.Request.Path = "/api/test";

    return httpContext;
  }

  private static async Task<JsonDocument> ReadBodyAsync(HttpContext httpContext)
  {
    httpContext.Response.Body.Position = 0;

    return await JsonDocument.ParseAsync(httpContext.Response.Body);
  }

  private sealed class TestBadGatewayException() : BadGatewayException(DefaultMessage)
  {
    public const string DefaultMessage = "El servicio dependiente respondió de forma inválida.";
  }

  private sealed class TestServiceUnavailableException() : ServiceUnavailableException("El servicio dependiente no está disponible.");

  private sealed class TestNotFoundException() : NotFoundException("No encontrado.");

  private sealed class TestConflictException() : ConflictException("Conflicto.");
}
