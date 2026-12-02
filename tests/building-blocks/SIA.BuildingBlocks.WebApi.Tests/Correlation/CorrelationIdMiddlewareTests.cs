using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using SIA.BuildingBlocks.WebApi.Correlation;

namespace SIA.BuildingBlocks.WebApi.Tests.Correlation;

public sealed class CorrelationIdMiddlewareTests
{
  [Fact]
  public async Task InvokeAsync_WithValidHeader_ShouldReuseItAndReturnItInResponse()
  {
    var correlationId = Guid.NewGuid();
    var (context, responseFeature) = CreateContext(correlationId.ToString());
    Guid? seenByNext = null;
    var middleware = new CorrelationIdMiddleware(httpContext =>
    {
      seenByNext = httpContext.GetCorrelationId();
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context);
    await responseFeature.StartAsync();

    Assert.Equal(correlationId, seenByNext);
    Assert.Equal(correlationId.ToString(), context.TraceIdentifier);
    Assert.Equal(correlationId.ToString(), context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
  }

  [Theory]
  [InlineData(null)]
  [InlineData("no-es-un-guid")]
  [InlineData("00000000-0000-0000-0000-000000000000")]
  public async Task InvokeAsync_WithMissingOrInvalidHeader_ShouldGenerateNewCorrelationId(string? headerValue)
  {
    var (context, responseFeature) = CreateContext(headerValue);
    Guid? seenByNext = null;
    var middleware = new CorrelationIdMiddleware(httpContext =>
    {
      seenByNext = httpContext.GetCorrelationId();
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context);
    await responseFeature.StartAsync();

    Assert.NotNull(seenByNext);
    Assert.NotEqual(Guid.Empty, seenByNext.Value);
    Assert.Equal(seenByNext.Value.ToString(), context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
  }

  [Fact]
  public void GetCorrelationId_WithoutMiddleware_ShouldResolveOnceAndKeepIt()
  {
    var correlationId = Guid.NewGuid();
    var (context, _) = CreateContext(correlationId.ToString());

    Assert.Equal(correlationId, context.GetCorrelationId());
    Assert.Equal(correlationId, context.GetCorrelationId());
  }

  [Fact]
  public void GetCorrelationId_WithoutMiddlewareOrHeader_ShouldReturnTheSameGeneratedValue()
  {
    var (context, _) = CreateContext(null);

    var first = context.GetCorrelationId();

    Assert.NotEqual(Guid.Empty, first);
    Assert.Equal(first, context.GetCorrelationId());
  }

  private static (DefaultHttpContext Context, TestResponseFeature ResponseFeature) CreateContext(string? correlationHeader)
  {
    var context = new DefaultHttpContext();
    var responseFeature = new TestResponseFeature();
    context.Features.Set<IHttpResponseFeature>(responseFeature);

    if (correlationHeader is not null)
    {
      context.Request.Headers[CorrelationIdMiddleware.HeaderName] = correlationHeader;
    }

    return (context, responseFeature);
  }

  private sealed class TestResponseFeature : HttpResponseFeature
  {
    private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];

    public override void OnStarting(Func<object, Task> callback, object state)
    {
      _onStarting.Add((callback, state));
    }

    public async Task StartAsync()
    {
      for (var index = _onStarting.Count - 1; index >= 0; index--)
      {
        await _onStarting[index].Callback(_onStarting[index].State);
      }
    }
  }
}
