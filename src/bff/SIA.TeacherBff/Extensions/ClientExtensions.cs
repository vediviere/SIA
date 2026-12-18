using SIA.TeacherBff.Clients.Documents;
using SIA.TeacherBff.Clients.Scheduling;
using SIA.TeacherBff.Clients.Staff;
using SIA.TeacherBff.Configuration;
using SIA.TeacherBff.Infrastructure.Http;

namespace SIA.TeacherBff.Extensions;

public static class ClientExtensions
{
  public static IServiceCollection AddClients(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddTransient<RequestContextHandler>();

    AddClient(services, configuration, ServiceConfig.Academic);
    AddClient(services, configuration, ServiceConfig.Staff);
    AddClient(services, configuration, ServiceConfig.Scheduling);

    var documentsUrl = ServiceConfig.GetUrl(configuration, ServiceConfig.Documents);

    services.AddHttpClient<IDocumentsClient, DocumentsClient>(client =>
    {
      client.BaseAddress = documentsUrl;
      client.Timeout = TimeSpan.FromSeconds(30);
    }).AddHttpMessageHandler<RequestContextHandler>();

    return services;
  }

  private static void AddClient(IServiceCollection services, IConfiguration configuration, string name)
  {
    var url = ServiceConfig.GetUrl(configuration, name);

    services.AddHttpClient(name, client =>
    {
      client.BaseAddress = url;
      client.Timeout = TimeSpan.FromSeconds(30);
    }).AddHttpMessageHandler<RequestContextHandler>();

    var staffUrl = ServiceConfig.GetUrl(configuration, ServiceConfig.Staff);
    services.AddHttpClient<IStaffProfileClient, StaffProfileClient>(client =>
    {
        client.BaseAddress = staffUrl;
        client.Timeout = TimeSpan.FromSeconds(30);
    }).AddHttpMessageHandler<RequestContextHandler>();

    var schedulingUrl = ServiceConfig.GetUrl(configuration, ServiceConfig.Scheduling);
    services.AddHttpClient<ISchedulingClient, SchedulingClient>(client =>
    {
        client.BaseAddress = schedulingUrl;
        client.Timeout = TimeSpan.FromSeconds(30);
    }).AddHttpMessageHandler<RequestContextHandler>();
   }
}
