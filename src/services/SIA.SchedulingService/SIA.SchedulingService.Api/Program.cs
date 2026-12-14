using System.Text.Json.Serialization;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SIA.BuildingBlocks.Messaging.Outbox;
using SIA.BuildingBlocks.WebApi.ExceptionHandling;
using SIA.SchedulingService.Api.OpenApi;
using SIA.SchedulingService.Api.Security;
using SIA.SchedulingService.Application.Common.Services.AcademicLoadProposals;
using SIA.SchedulingService.Application.Common.Services.AcademicLoads;
using SIA.SchedulingService.Application.Interfaces;
using SIA.SchedulingService.Application.Interfaces.DataStores;
using SIA.SchedulingService.Application.Interfaces.ExternalServices;
using SIA.SchedulingService.Application.Interfaces.Queries;
using SIA.SchedulingService.Application.UseCases.AcademicLoadProposals;
using SIA.SchedulingService.Application.UseCases.AcademicLoads;
using SIA.SchedulingService.Application.UseCases.AcademicOfferings;
using SIA.SchedulingService.Application.UseCases.Buildings;
using SIA.SchedulingService.Application.UseCases.Classrooms;
using SIA.SchedulingService.Application.UseCases.ClassroomTypes;
using SIA.SchedulingService.Application.UseCases.ClassSchedules;
using SIA.SchedulingService.Application.UseCases.Groups;
using SIA.SchedulingService.Application.UseCases.Subjects;
using SIA.SchedulingService.Application.UseCases.SupportActivities;
using SIA.SchedulingService.Application.UseCases.SupportSchedules;
using SIA.SchedulingService.Application.UseCases.Teachers;
using SIA.SchedulingService.Application.UseCases.TeachingSupportHours;
using SIA.SchedulingService.Infrastructure.ExternalServices;
using SIA.SchedulingService.Infrastructure.MessageBus;
using SIA.SchedulingService.Infrastructure.MessageBus.Consumers.ReviewProcesses;
using SIA.SchedulingService.Infrastructure.Persistence.Contexts;
using SIA.SchedulingService.Infrastructure.Persistence.DataStores;
using SIA.SchedulingService.Infrastructure.MessageBus.Consumers.Subjects;
using SIA.SchedulingService.Infrastructure.Persistence.Queries;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
  .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSchemeTransformer>();
    options.AddOperationTransformer<AuthOperationTransformer>();
});

builder.Services.AddSiaExceptionHandling();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var signingKey = builder.Configuration["Token:SigningKey"]
            ?? throw new InvalidOperationException(
                "No se configuró Token:SigningKey.");

        var issuer = builder.Configuration["Token:Issuer"]
            ?? throw new InvalidOperationException(
                "No se configuró Token:Issuer.");

        var audience = builder.Configuration["Token:Audience"]
            ?? throw new InvalidOperationException(
                "No se configuró Token:Audience.");

        var signingKeyBytes = Convert.FromBase64String(signingKey);

        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = issuer,
            ValidAudience = audience,

            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),

            NameClaimType = "email",
            RoleClaimType = "role",

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor(); 

builder.Services.AddTransient<BearerTokenPropagationHandler>(); 

// Configuración de base de datos
builder.Services.AddDbContext<SchedulingDbContext>(options =>
{
  var connectionString = builder.Configuration
      .GetConnectionString("SchedulingDatabase");

  options.UseSqlServer(connectionString);
});

// Configuración de RabbitMQ (Bus de mensajes)
builder.Services.AddMassTransit(configurator =>
{
  configurator.AddConsumer<ApprovedConsumer>();
  configurator.AddConsumer<CorrectionRequiredConsumer>();

  configurator.AddConsumer<SubjectCreatedConsumer>();
  configurator.AddConsumer<SubjectUpdatedConsumer>();
  configurator.AddConsumer<SubjectDeletedConsumer>();
  configurator.AddConsumer<SubjectRestoredConsumer>();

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

      rabbitMq.ReceiveEndpoint("sia-scheduling-proposal-approved-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<ApprovedConsumer>(context);
      });

      rabbitMq.ReceiveEndpoint("sia-scheduling-proposal-correction-required-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<CorrectionRequiredConsumer>(context);
      });

      rabbitMq.ReceiveEndpoint("sia-scheduling-subject-created-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<SubjectCreatedConsumer>(context);
      });

      rabbitMq.ReceiveEndpoint("sia-scheduling-subject-updated-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<SubjectUpdatedConsumer>(context);
      });

      rabbitMq.ReceiveEndpoint("sia-scheduling-subject-deleted-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<SubjectDeletedConsumer>(context);
      });

      rabbitMq.ReceiveEndpoint("sia-scheduling-subject-restored-v1", endpoint =>
      {
          endpoint.ConfigureConsumer<SubjectRestoredConsumer>(context);
      });
  });
});

var outboxOptions = new OutboxOptions();
builder.Configuration.GetSection("Outbox").Bind(outboxOptions);
builder.Services.AddSingleton(outboxOptions);

builder.Services.AddSingleton(SchedulingOutboxRegistry.Create());

builder.Services.AddScoped<IOutboxStore, OutboxStore>();
builder.Services.AddScoped<IOutboxEventPublisher, MassTransitOutboxEventPublisher>();
builder.Services.AddHostedService<OutboxPublisherService>();

//TenantId
builder.Services.AddScoped<ITenantContext, TenantContext>();

// DataStores y Queries
builder.Services.AddScoped<IBuildingDataStore, BuildingDataStore>();
builder.Services.AddScoped<IBuildingQueries, BuildingQueries>();

builder.Services.AddScoped<IGroupDataStore, GroupDataStore>();
builder.Services.AddScoped<IGroupQueries, GroupQueries>();

builder.Services.AddScoped<IAcademicLoadDataStore, AcademicLoadDataStore>();
builder.Services.AddScoped<IAcademicLoadQueries, AcademicLoadQueries>();

builder.Services.AddScoped<IAcademicOfferingDataStore, AcademicOfferingDataStore>();
builder.Services.AddScoped<IAcademicOfferingQueries, AcademicOfferingQueries>();

builder.Services.AddScoped<ITeachingSupportHoursDataStore, TeachingSupportHoursDataStore>();
builder.Services.AddScoped<ITeachingSupportHoursQueries, TeachingSupportHoursQueries>();

builder.Services.AddScoped<IClassroomLabDataStore, ClassroomLabDataStore>();
builder.Services.AddScoped<IClassroomLabQueries, ClassroomLabQueries>();

builder.Services.AddScoped<IClassroomTypeDataStore, ClassroomTypeDataStore>();
builder.Services.AddScoped<IClassroomTypeQueries, ClassroomTypeQueries>();

builder.Services.AddScoped<ISupportScheduleDataStore, SupportScheduleDataStore>();
builder.Services.AddScoped<ISupportScheduleQueries, SupportScheduleQueries>();

builder.Services.AddScoped<IClassScheduleDataStore, ClassScheduleDataStore>();
builder.Services.AddScoped<IClassScheduleQueries, ClassScheduleQueries>();

builder.Services.AddScoped<ISupportActivityDataStore, SupportActivityDataStore>();
builder.Services.AddScoped<ISupportActivityQueries, SupportActivityQueries>();

builder.Services.AddScoped<AcademicLoadClassHoursCalculator>();
builder.Services.AddScoped<AcademicLoadSupportHoursCalculator>();
builder.Services.AddScoped<IProposalDataStore, ProposalDataStore>();
builder.Services.AddScoped<ProposalValidator>();

builder.Services.AddScoped<ISubjectDataStore, SubjectDataStore>();


// UseCases: Buildings
builder.Services.AddScoped<CreateBuildingUseCase>();
builder.Services.AddScoped<UpdateBuildingUseCase>();
builder.Services.AddScoped<DeactivateBuildingUseCase>();
builder.Services.AddScoped<ActivateBuildingUseCase>();
builder.Services.AddScoped<GetBuildingByIdUseCase>();

// UseCases: Groups
builder.Services.AddScoped<CreateGroupUseCase>();
builder.Services.AddScoped<UpdateGroupUseCase>();
builder.Services.AddScoped<DeactivateGroupUseCase>();
builder.Services.AddScoped<ActivateGroupUseCase>();
builder.Services.AddScoped<GetGroupByIdUseCase>();

//UseCases: AcademicOffering
builder.Services.AddScoped<CreateAcademicOfferingUseCase>();
builder.Services.AddScoped<UpdateAcademicOfferingUseCase>();
builder.Services.AddScoped<DeactivateAcademicOfferingUseCase>();
builder.Services.AddScoped<ActivateAcademicOfferingUseCase>();
builder.Services.AddScoped<GetAcademicOfferingByIdUseCase>();

// UseCases: AcademicLoad
builder.Services.AddScoped<CreateAcademicLoadUseCase>();
builder.Services.AddScoped<UpdateAcademicLoadUseCase>();
builder.Services.AddScoped<DeactivateAcademicLoadUseCase>();
builder.Services.AddScoped<ActivateAcademicLoadUseCase>();
builder.Services.AddScoped<GetAcademicLoadByIdUseCase>();
builder.Services.AddScoped<GetApprovedByTeacherUseCase>();

//TeachingSupportHours
builder.Services.AddScoped<CreateTeachingSupportHoursUseCase>();
builder.Services.AddScoped<UpdateTeachingSupportHoursUseCase>();
builder.Services.AddScoped<DeactivateTeachingSupportHoursUseCase>();
builder.Services.AddScoped<ActivateTeachingSupportHoursUseCase>();
builder.Services.AddScoped<GetTeachingSupportHoursByIdUseCase>();

// UseCases: ClassroomTypes
builder.Services.AddScoped<CreateClassroomTypeUseCase>();
builder.Services.AddScoped<UpdateClassroomTypeUseCase>();
builder.Services.AddScoped<SoftDeleteClassroomTypeUseCase>();
builder.Services.AddScoped<RestoreClassroomTypeUseCase>();

// UseCases: ClassroomLabs
builder.Services.AddScoped<CreateClassroomLabUseCase>();
builder.Services.AddScoped<UpdateClassroomLabUseCase>();
builder.Services.AddScoped<SoftDeleteClassroomLabUseCase>();
builder.Services.AddScoped<RestoreClassroomLabUseCase>();

// UseCases: SupportSchedules
builder.Services.AddScoped<CreateSupportScheduleUseCase>();
builder.Services.AddScoped<UpdateSupportScheduleUseCase>();
builder.Services.AddScoped<SoftDeleteSupportScheduleUseCase>();
builder.Services.AddScoped<RestoreSupportScheduleUseCase>();

// UseCases: ClassSchedules
builder.Services.AddScoped<CreateClassScheduleUseCase>();
builder.Services.AddScoped<UpdateClassScheduleUseCase>();
builder.Services.AddScoped<SoftDeleteClassScheduleUseCase>();
builder.Services.AddScoped<RestoreClassScheduleUseCase>();

// UseCases: SupportActivity
builder.Services.AddScoped<CreateSupportActivityUseCase>();
builder.Services.AddScoped<UpdateSupportActivityUseCase>();
builder.Services.AddScoped<SoftDeleteSupportActivityUseCase>();
builder.Services.AddScoped<RestoreSupportActivityUseCase>();

builder.Services.AddScoped<ApplySubjectCreatedUseCase>();
builder.Services.AddScoped<ApplySubjectUpdatedUseCase>();
builder.Services.AddScoped<ApplySubjectDeletedUseCase>();
builder.Services.AddScoped<ApplySubjectRestoredUseCase>();

// UseCases: AcademicLoadProposals
builder.Services.AddScoped<CreateUseCase>();
builder.Services.AddScoped<SubmitForReviewUseCase>();

// UseCase de propuesta aprobado y para coreccion
builder.Services.AddScoped<ApplyApprovedUseCase>();
builder.Services.AddScoped<ApplyCorrectionUseCase>();

// UseCases: Tutores de Grupos
builder.Services.AddScoped<IAcademicLoadGroupDataStore, AcademicLoadGroupDataStore>();
builder.Services.AddScoped<IAcademicLoadGroupQueries, AcademicLoadGroupQueries>();



// ExternalServices: AcademicStaffService
//builder.Services.AddHttpClient<IAcademicStaffServiceClient, AcademicStaffServiceClient>(client =>
//{
//    var baseUrl = builder.Configuration["Services:AcademicStaffService"]
//        ?? throw new InvalidOperationException("No se configuró Services:AcademicStaffService.");

//    client.BaseAddress = new Uri(baseUrl);
//});


builder.Services.AddHttpClient<IAcademicStaffServiceClient, AcademicStaffServiceClient>(client =>
{
    var baseUrl = builder.Configuration["Services:AcademicStaffService"]
        ?? throw new InvalidOperationException("No se configuró Services:AcademicStaffService.");

    client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<BearerTokenPropagationHandler>();


builder.Services.AddScoped<GetCandidateTeachersUseCase>();
builder.Services.AddScoped<ValidateTeacherEligibilityUseCase>();

var app = builder.Build();

app.UseSiaExceptionHandling();

if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();

  app.UseSwaggerUI(options =>
  {
    options.SwaggerEndpoint(
          "/openapi/v1.json",
          "SIA SchedulingService API v1");
  });
}

app.UseHttpsRedirection();

/////////
app.UseAuthentication();
app.UseAuthorization();
////////

app.MapControllers();

app.MapGet("/health", () =>
{
  return Results.Ok(new
  {
    service = "SIA.SchedulingService.Api",
    status = "Healthy"
  });
});

//app.UseSiaExceptionHandling();

app.Run();
