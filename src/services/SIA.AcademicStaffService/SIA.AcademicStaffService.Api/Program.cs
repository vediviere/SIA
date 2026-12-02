using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authorization;
using SIA.AcademicStaffService.Api.Security;
using SIA.AcademicStaffService.Api.Security.ServiceKeys;
using SIA.AcademicStaffService.Application.Interfaces;
using SIA.AcademicStaffService.Application.Interfaces.DataStores;
using SIA.AcademicStaffService.Application.Interfaces.Queries;
using SIA.AcademicStaffService.Application.UseCases.Coordinators;
using SIA.AcademicStaffService.Application.UseCases.DivisionHeads;
using SIA.AcademicStaffService.Application.UseCases.Persons;
using SIA.AcademicStaffService.Application.UseCases.StaffProfiles;
using SIA.AcademicStaffService.Application.UseCases.Teachers;
using SIA.AcademicStaffService.Application.UseCases.TeacherCompetencies;
using SIA.AcademicStaffService.Contracts.IntegrationEvents;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Coordinators;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.DivisionHeads;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Persons;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.Teacher;
using SIA.AcademicStaffService.Contracts.IntegrationEvents.TeacherCompetency;
using SIA.AcademicStaffService.Infrastructure.Persistence.Contexts;
using SIA.AcademicStaffService.Infrastructure.Persistence.DataStores;
using SIA.AcademicStaffService.Infrastructure.Persistence.Queries;
using SIA.BuildingBlocks.Infrastructure.Tenancy;
using SIA.BuildingBlocks.Messaging.Outbox;
using SIA.BuildingBlocks.WebApi.ExceptionHandling;
using SIA.BuildingBlocks.WebApi.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var signingKey = builder.Configuration["Token:SigningKey"]
    ?? throw new InvalidOperationException("Token:SigningKey no está configurado.");
var signingKeyBytes = Convert.FromBase64String(signingKey);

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
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            NameClaimType = "email",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

var serviceKeyOptions = new ServiceKeyOptions();
builder.Configuration.GetSection(ServiceKeyOptions.SectionName).Bind(serviceKeyOptions);
serviceKeyOptions.GetActiveKeys();

builder.Services.AddSingleton(serviceKeyOptions);
builder.Services.AddSingleton<IAuthorizationHandler, IdentityServiceKeyHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.UsersManage, policy => policy.RequireClaim("permission", "Users.Manage"));
    options.AddPolicy(AuthorizationPolicies.IdentityServiceKey, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new IdentityServiceKeyRequirement()));
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token JWT. Escribe el token directamente sin la palabra 'Bearer'."
        };

        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Add(new OpenApiSecurityRequirement
        {
            { new OpenApiSecuritySchemeReference("Bearer", document), new List<string>() }
        });

        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<AcademicStaffDbContext>(options =>
{
    var connectionString = builder.Configuration
        .GetConnectionString("AcademicStaffDatabase");

    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure();
    });

    // Guarda de escritura del filtro de tenant (ADR-03).
    options.AddInterceptors(new TenantWriteGuardInterceptor());
});

builder.Services.AddMassTransit(configurator =>
{
    configurator.UsingRabbitMq((context, rabbitMq) =>
    {
        var host = builder.Configuration["RabbitMq:Host"]
            ?? throw new InvalidOperationException(
                "No se configuró RabbitMq:Host.");

        var virtualHost = builder.Configuration["RabbitMq:VirtualHost"]
            ?? throw new InvalidOperationException(
                "No se configuró RabbitMq:VirtualHost.");

        var username = builder.Configuration["RabbitMq:Username"]
            ?? throw new InvalidOperationException(
                "No se configuró RabbitMq:Username.");

        var password = builder.Configuration["RabbitMq:Password"]
            ?? throw new InvalidOperationException(
                "No se configuró RabbitMq:Password.");

        rabbitMq.Host(
            host,
            virtualHost,
            hostConfigurator =>
            {
                hostConfigurator.Username(username);
                hostConfigurator.Password(password);
            });
    });
});

var outboxOptions = new OutboxOptions();
builder.Configuration.GetSection("Outbox").Bind(outboxOptions);
builder.Services.AddSingleton(outboxOptions);

builder.Services.AddSingleton(new OutboxEventRegistry()
    .Register<TeacherCreatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.TeacherCreatedV1)
    .Register<TeacherUpdatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.TeacherUpdatedV1)
    .Register<TeacherActivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.TeacherActivatedV1)
    .Register<TeacherDeactivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.TeacherDeactivatedV1)
    .Register<DivisionHeadCreatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.DivisionHeadCreatedV1)
    .Register<DivisionHeadActivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.DivisionHeadActivatedV1)
    .Register<DivisionHeadDeactivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.DivisionHeadDeactivatedV1)
    .Register<CoordinatorCreatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.CoordinatorCreatedV1)
    .Register<CoordinatorActivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.CoordinatorActivatedV1)
    .Register<CoordinatorDeactivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.CoordinatorDeactivatedV1)
    .Register<PersonCreatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonCreatedV1)
    .Register<PersonUpdatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonUpdatedV1)
    .Register<PersonActivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonActivatedV1)
    .Register<PersonDeactivatedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonDeactivatedV1)
    .Register<PersonAccountLinkedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonAccountLinkedV1)
    .Register<PersonAccountUnlinkedIntegrationEvent>(AcademicStaffIntegrationEventTypes.PersonAccountUnlinkedV1)
    .Register<TeacherCompetencyCreatedIntegrationEvent>("AcademicStaff.TeacherCompetency.Created.v1")
    .Register<TeacherCompetencyUpdatedIntegrationEvent>("AcademicStaff.TeacherCompetency.Updated.v1")
    .Register<TeacherCompetencyActivatedIntegrationEvent>("AcademicStaff.TeacherCompetency.Activated.v1")
    .Register<TeacherCompetencyDeactivatedIntegrationEvent>("AcademicStaff.TeacherCompetency.Deactivated.v1"));

builder.Services.AddScoped<IOutboxStore, OutboxStore>();
builder.Services.AddScoped<IOutboxEventPublisher, MassTransitOutboxEventPublisher>();
builder.Services.AddHostedService<OutboxPublisherService>();

builder.Services.AddScoped<ITeacherDataStore, TeacherDataStore>();
builder.Services.AddScoped<ITeacherQueries, TeacherQueries>();
builder.Services.AddScoped<CreateTeacherUseCase>();
builder.Services.AddScoped<UpdateTeacherUseCase>();
builder.Services.AddScoped<ActivateTeacherUseCase>();
builder.Services.AddScoped<DeactivateTeacherUseCase>();

builder.Services.AddScoped<IDivisionHeadDataStore, DivisionHeadDataStore>();
builder.Services.AddScoped<IDivisionHeadQueries, DivisionHeadQueries>();
builder.Services.AddScoped<CreateDivisionHeadUseCase>();
builder.Services.AddScoped<ActivateDivisionHeadUseCase>();
builder.Services.AddScoped<DeactivateDivisionHeadUseCase>();

builder.Services.AddScoped<IPersonDataStore, PersonDataStore>();
builder.Services.AddScoped<IPersonQueries, PersonQueries>();
builder.Services.AddScoped<IStaffProfileQueries, StaffProfileQueries>();
builder.Services.AddScoped<GetCurrentStaffProfileUseCase>();
builder.Services.AddScoped<CreatePersonUseCase>();
builder.Services.AddScoped<UpdatePersonUseCase>();
builder.Services.AddScoped<ActivatePersonUseCase>();
builder.Services.AddScoped<DeactivatePersonUseCase>();
builder.Services.AddScoped<LinkAccountUseCase>();
builder.Services.AddScoped<UnlinkAccountUseCase>();

builder.Services.AddScoped<ICoordinatorDataStore, CoordinatorDataStore>();
builder.Services.AddScoped<ICoordinatorQueries, CoordinatorQueries>();
builder.Services.AddScoped<CreateCoordinatorUseCase>();
builder.Services.AddScoped<ActivateCoordinatorUseCase>();
builder.Services.AddScoped<DeactivateCoordinatorUseCase>();

builder.Services.AddScoped<ITeacherCompetencyDataStore, TeacherCompetencyDataStore>();
builder.Services.AddScoped<CreateTeacherCompetencyUseCase>();
builder.Services.AddScoped<UpdateTeacherCompetencyUseCase>();
builder.Services.AddScoped<ActivateTeacherCompetencyUseCase>();
builder.Services.AddScoped<DeactivateTeacherCompetencyUseCase>();

builder.Services.AddSiaExceptionHandling();
builder.Services.AddSiaCurrentTenant();
builder.Services.AddScoped<ITenantContext, TenantContext>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "SIA.AcademicStaffService.Api");
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.UseSiaExceptionHandling();

app.Run();
