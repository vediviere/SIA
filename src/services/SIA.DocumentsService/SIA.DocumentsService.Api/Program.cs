using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Inbox;
using SIA.BuildingBlocks.WebApi.ExceptionHandling;
using SIA.BuildingBlocks.WebApi.Tenancy;
using SIA.DocumentsService.Application.Interfaces.DataStores;
using SIA.DocumentsService.Application.Interfaces.Documents;
using SIA.DocumentsService.Application.Interfaces.Queries;
using SIA.DocumentsService.Infrastructure.Documents;
using SIA.DocumentsService.Application.UseCases.Documents;
using SIA.DocumentsService.Application.UseCases.Letterheads;
using SIA.DocumentsService.Application.UseCases.References;
using SIA.DocumentsService.Infrastructure.MessageBus.Consumers.References;
using SIA.DocumentsService.Infrastructure.Persistence.Contexts;
using SIA.DocumentsService.Infrastructure.Persistence.DataStores;
using SIA.DocumentsService.Infrastructure.Persistence.Queries;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var signingKey = builder.Configuration["Token:SigningKey"]
    ?? throw new InvalidOperationException("Token:SigningKey no está configurado.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Token:Issuer"],
            ValidAudience = builder.Configuration["Token:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(signingKey)),
            NameClaimType = "email",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton(TimeProvider.System);

// Tenant actual y filtro global de tenant (ADR-03).
builder.Services.AddSiaCurrentTenant();

builder.Services.AddDbContext<DocumentsDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DocumentsDatabase")
        ?? throw new InvalidOperationException("No se configuró ConnectionStrings:DocumentsDatabase.");

    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure();
    });

    options.AddInterceptors(new TenantWriteGuardInterceptor());
});

builder.Services.AddScoped<IInboxStore, InboxStore>();

// Generación del PDF con MigraDoc 6.2.4 y foto de datos en JSON (ADR-04, secciones 2 y 7).
builder.Services.AddSingleton<IAcademicLoadDocumentRenderer, MigraDocAcademicLoadRenderer>();
builder.Services.AddSingleton<IDocumentDataSerializer, DocumentDataJsonSerializer>();
builder.Services.AddScoped<IDocumentDataStore, DocumentDataStore>();
builder.Services.AddScoped<IDocumentQueries, DocumentQueries>();
builder.Services.AddScoped<RegisterAcademicLoadDocumentUseCase>();
builder.Services.AddScoped<RenderDocumentUseCase>();
builder.Services.AddScoped<GetDocumentsUseCase>();
builder.Services.AddScoped<DownloadDocumentUseCase>();

// Membretes por tenant y vigencia (ADR-04, sección 2.2).
builder.Services.AddScoped<ILetterheadDataStore, LetterheadDataStore>();
builder.Services.AddScoped<ILetterheadQueries, LetterheadQueries>();
builder.Services.AddScoped<CreateLetterheadUseCase>();
builder.Services.AddScoped<GetLetterheadsUseCase>();
builder.Services.AddScoped<GetLetterheadImageUseCase>();
builder.Services.AddScoped<GetLetterheadStatusUseCase>();

// Copias locales de datos de referencia (ADR-04, sección 6).
builder.Services.AddScoped<IReferenceDataStore, ReferenceDataStore>();
builder.Services.AddScoped<SyncPersonReferenceUseCase>();
builder.Services.AddScoped<SyncPersonAccountReferenceUseCase>();
builder.Services.AddScoped<SyncTeacherReferenceUseCase>();
builder.Services.AddScoped<SyncDivisionHeadReferenceUseCase>();
builder.Services.AddScoped<SyncAcademicPeriodReferenceUseCase>();
builder.Services.AddScoped<SyncEducationalProgramReferenceUseCase>();
builder.Services.AddScoped<SyncSubjectReferenceUseCase>();

builder.Services.AddMassTransit(configurator =>
{
    configurator.SetKebabCaseEndpointNameFormatter();

    // Cada consumidor fija el tenant del evento con TenantScope.
    configurator.AddConsumer<PersonReferenceConsumer>();
    configurator.AddConsumer<PersonAccountReferenceConsumer>();
    configurator.AddConsumer<TeacherReferenceConsumer>();
    configurator.AddConsumer<DivisionHeadReferenceConsumer>();
    configurator.AddConsumer<AcademicPeriodReferenceConsumer>();
    configurator.AddConsumer<EducationalProgramReferenceConsumer>();
    configurator.AddConsumer<SubjectReferenceConsumer>();

    configurator.UsingRabbitMq((context, rabbitMq) =>
    {
        var host = builder.Configuration["RabbitMq:Host"]
            ?? throw new InvalidOperationException("No se configuró RabbitMq:Host.");
        var virtualHost = builder.Configuration["RabbitMq:VirtualHost"]
            ?? throw new InvalidOperationException("No se configuró RabbitMq:VirtualHost.");
        var username = builder.Configuration["RabbitMq:Username"]
            ?? throw new InvalidOperationException("No se configuró RabbitMq:Username.");
        var password = builder.Configuration["RabbitMq:Password"]
            ?? throw new InvalidOperationException("No se configuró RabbitMq:Password.");

        rabbitMq.Host(host, virtualHost, hostConfigurator =>
        {
            hostConfigurator.Username(username);
            hostConfigurator.Password(password);
        });

        rabbitMq.UseConsumeFilter(typeof(InboxConsumeFilter<>), context);
        rabbitMq.ConfigureEndpoints(context);
    });
});

builder.Services.AddSiaExceptionHandling();

var app = builder.Build();

app.UseSiaExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SIA DocumentsService API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", async (DocumentsDbContext dbContext, CancellationToken cancellationToken) =>
{
    var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

    return canConnect
        ? Results.Ok(new { service = "SIA.DocumentsService.Api", status = "Healthy" })
        : Results.Json(new { service = "SIA.DocumentsService.Api", status = "Unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.Run();
