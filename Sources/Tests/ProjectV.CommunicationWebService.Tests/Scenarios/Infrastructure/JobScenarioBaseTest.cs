using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http;
using ProjectV.Configuration.Options;
using ProjectV.Core.Services.Clients;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Tests.Web;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    public abstract class JobScenarioBaseTest : ScenarioBaseTest
    {
        private const string ClientName = "job-tests";
        private const string Http = "ProjectVServiceOptions:HttpClient:";
        private const string Api = "ProjectVServiceOptions:RestApi:";

        private protected StubJobHandler Jobs => Factory.Services.GetRequiredService<StubJobHandler>();
        protected CommunicationServiceClient JobClient => Factory.Services.GetRequiredService<CommunicationServiceClient>();
        protected HttpClientOptions HttpOptions =>
            Factory.Services.GetRequiredService<IOptions<ProjectVServiceOptions>>().Value.HttpClient;

        protected JobScenarioBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings =
                {
                    ["UserServiceOptions:AllowSignup"] = "true",
                    [Http + "HttpClientDefaultName"] = ClientName,
                    [Http + "ShouldDisposeHttpClient"] = "true",
                    [Http + "RetryCountOnFailed"] = "3",
                    [Http + "RetryTimeoutOnFailed"] = "00:00:00",
                    [Http + "RetryTimeoutOnAuth"] = "00:00:00",
                    [Http + "HttpHandlerTimeout"] = "00:00:00.200",
                    [Http + "TimeoutOnRequest"] = "00:00:02",
                    [Api + "CommunicationServiceBaseAddress"] = "https://gateway.test",
                    [Api + "CommunicationServiceLoginApiUrl"] = StubJobHandler.LoginPath,
                    [Api + "CommunicationServiceRequestApiUrl"] = CommunicationApi.RequestsPath,
                    [Api + "ConfigurationServiceBaseAddress"] = "https://configuration.test",
                    [Api + "ConfigurationServiceApiUrl"] = StubJobHandler.ConfigurationPath,
                    [Api + "ProcessingServiceBaseAddress"] = "https://processing.test",
                    [Api + "ProcessingServiceApiUrl"] = "/processing",
                },
                ConfigureServices = services =>
                {
                    services.AddSingleton<StubJobHandler>();
                    services.AddSingleton(CreateClient);
                    services.AddHttpClient(ClientName)
                        .ConfigurePrimaryHttpMessageHandler(provider => provider.GetRequiredService<StubJobHandler>());
                },
            };
        }

        protected async Task SignInForJobAsync()
        {
            await RegisterUserAsync();
            var login = await SignInAsync();
            Authorize(login.AccessToken.Token);
        }

        private static CommunicationServiceClient CreateClient(IServiceProvider services)
        {
            var factory = services.GetRequiredService<IHttpClientFactory>();
            var options = services.GetRequiredService<IOptions<ProjectVServiceOptions>>().Value;
            var user = new UserServiceOptions
            {
                CanUseSystemUserToAuthenticate = true,
                SystemUserName = AccountName,
                SystemUserPassword = AccountPassword,
            };
            return new CommunicationServiceClient(factory, options, user);
        }

        protected static StartJobParamsRequest CreateJob()
        {
            return new StartJobParamsRequest
            {
                ThingNames = ["First", "Second"],
                Requirements = new ConfigRequirements(
                    input: [],
                    services: ["Tmdb"],
                    appraisals: [],
                    output: []
                ),
            };
        }
    }
}
