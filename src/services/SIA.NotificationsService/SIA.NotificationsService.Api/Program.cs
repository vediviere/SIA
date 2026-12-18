using MassTransit;
using Microsoft.EntityFrameworkCore;
using SIA.NotificationsService.Application.Interfaces.DataStores;
using SIA.NotificationsService.Infrastructure.MessageBus.Consumers;
using SIA.NotificationsService.Infrastructure.Persistence;
using SIA.NotificationsService.Infrastructure.Persistence.DataStores;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<NotificationsDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("NotificationsDatabase")
        ?? throw new InvalidOperationException("No se configuró la conexión NotificationsDatabase.");

    options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure());
});

builder.Services.AddScoped<INotificationStore, NotificationStore>();
builder.Services.AddScoped<IDivisionHeadReferenceStore, DivisionHeadReferenceStore>();
builder.Services.AddScoped<IPersonAccountReferenceStore, PersonAccountReferenceStore>();

builder.Services.AddMassTransit(configurator =>
{
    configurator.AddConsumer<AcademicLoadApprovedConsumer>();
    configurator.AddConsumer<DivisionHeadCreatedConsumer>();
    configurator.AddConsumer<PersonAccountLinkedConsumer>();
    configurator.AddConsumer<PersonAccountUnlinkedConsumer>();

    configurator.UsingRabbitMq((context, rabbitMq) =>
    {
        var host = GetRequiredRabbitMqSetting(builder.Configuration, "Host");
        var virtualHost = GetRequiredRabbitMqSetting(builder.Configuration, "VirtualHost");
        var username = GetRequiredRabbitMqSetting(builder.Configuration, "Username");
        var password = GetRequiredRabbitMqSetting(builder.Configuration, "Password");

        rabbitMq.Host(host, virtualHost, hostConfigurator =>
        {
            hostConfigurator.Username(username);
            hostConfigurator.Password(password);
        });

        rabbitMq.ReceiveEndpoint("sia-notifications-academic-load-approved-v1", endpoint =>
        {
            endpoint.ConfigureConsumer<AcademicLoadApprovedConsumer>(context);
        });

        rabbitMq.ReceiveEndpoint("sia-notifications-division-head-created-v1", endpoint =>
        {
            endpoint.ConfigureConsumer<DivisionHeadCreatedConsumer>(context);
        });

        rabbitMq.ReceiveEndpoint("sia-notifications-person-account-linked-v1", endpoint =>
        {
            endpoint.ConfigureConsumer<PersonAccountLinkedConsumer>(context);
        });

        rabbitMq.ReceiveEndpoint("sia-notifications-person-account-unlinked-v1", endpoint =>
        {
            endpoint.ConfigureConsumer<PersonAccountUnlinkedConsumer>(context);
        });
    });
});

static string GetRequiredRabbitMqSetting(IConfiguration configuration, string settingName)
{
    var value = configuration[$"RabbitMq:{settingName}"];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"No se configuró correctamente RabbitMq:{settingName}; el valor no puede estar vacío ni contener solo espacios.");
    }

    return value;
}

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        service = "SIA.NotificationsService.Api",
        status = "Healthy"
    });
});

app.Run();
