using System;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Acolyte.Common.Monads;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectV.CommonWebApi.Middleware.Extensions;
using ProjectV.CommonWebApi.Models.Options;
using ProjectV.CommonWebApi.Service.Extensions;
using ProjectV.CommonWebApi.Service.Setup;
using ProjectV.CommonWebApi.Service.Setup.Factories;
using ProjectV.Configuration.Options;
using ProjectV.Core.DependencyInjection;
using ProjectV.Core.Services.Clients;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.v1.Controllers;
using ProjectV.TelegramBotWebService.v1.Domain;
using ProjectV.TelegramBotWebService.v1.Domain.Bot;
using ProjectV.TelegramBotWebService.v1.Domain.Handlers;
using ProjectV.TelegramBotWebService.v1.Domain.Polling;
using ProjectV.TelegramBotWebService.v1.Domain.Polling.Handlers;
using ProjectV.TelegramBotWebService.v1.Domain.Receivers;
using ProjectV.TelegramBotWebService.v1.Domain.Service.Setup.Factories;
using ProjectV.TelegramBotWebService.v1.Domain.Services.Hosted;
using ProjectV.TelegramBotWebService.v1.Domain.Text;
using ProjectV.TelegramBotWebService.v1.Domain.Users.Cache;
using ProjectV.TelegramBotWebService.v1.Domain.Webhooks;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace ProjectV.TelegramBotWebService
{
    public sealed class Startup
    {
        public IConfiguration Configuration { get; }


        public Startup(
            IConfiguration configuration)
        {
            Configuration = configuration.ThrowIfNull(nameof(configuration));
        }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            var serviceOptionsSection = Configuration.GetSection(nameof(ProjectVServiceOptions));

            services.AddSingleton<IServiceSetupActionsFactory, TelegramBotWebServiceSetupActionsFactory>();
            services.AddSingleton<IServiceSetup, ServiceSetup>();
            services.AddHttpClientWithOptions(serviceOptionsSection.GetChecked<ProjectVServiceOptions>().HttpClient);
            services.AddTransient<ICommunicationServiceClient, CommunicationServiceClient>();

            services.AddSingleton<IBotService, BotService>();
            services.AddSingleton<ITelegramUserCache, TelegramUserCache>();
            services.AddTransient<ITelegramTextProcessor, TelegramTextProcessor>();
            services.AddTransient<IProcessingResponseReceiver, ProcessingResponseReceiver>();
            services.AddSingleton<IBotHandler<Message>, BotMessageHandler>();

            services.AddSingleton<IUpdateService, UpdateService>();

            services.AddSingleton<IBotWebhook, BotWebhook>();

            services.AddSingleton<IBotPollingUpdateHandler, BotPollingUpdateHandler>();
            services.AddSingleton<IBotPolling, BotPolling>();

            var jwtOptionsSecion = Configuration.GetSection(nameof(JwtOptions));
            var botWebServiceSecion = Configuration.GetSection(nameof(TelegramBotWebServiceOptions));
            services
                .Configure<ProjectVServiceOptions>(serviceOptionsSection)
                .Configure<JwtOptions>(jwtOptionsSecion)
                .Configure<TelegramBotWebServiceOptions>(botWebServiceSecion)
                .Configure<UserServiceOptions>(Configuration.GetSection(nameof(UserServiceOptions)));

            var botWebServiceOptions = botWebServiceSecion.GetChecked<TelegramBotWebServiceOptions>();
            // Delayed updates can still carry a token after the webhook URL changes.
            services.AddLogging(logging =>
            {
                logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
                logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
            });

            services
                .ApplyIf(
                    botWebServiceOptions.IsMode(TelegramBotWebServiceWorkingMode.WebhookViaHostedService),
                    x => x.AddHostedService(ConfigureWebhook.Create, botWebServiceOptions.IgnoreServiceSetupErrors)
                )
                .ApplyIf(
                    botWebServiceOptions.IsMode(TelegramBotWebServiceWorkingMode.PollingViaHostedService),
                    x => x.AddHostedService(PoolingProcessor.Create, botWebServiceOptions.IgnoreServiceSetupErrors)
                );

            services
                .AddMvc(mvcOptions => mvcOptions.EnableEndpointRouting = false)
                // The update types describe the Telegram format only through System.Text.Json attributes.
                .AddJsonOptions(jsonOptions => JsonBotAPI.Configure(jsonOptions.JsonSerializerOptions));

            services.AddApiVersioningByNamespaceConvention();

            // Register the Swagger generator, defining 1 or more Swagger documents.
            services.ConfigureSwaggerGenWithOpenApi(
               title: "ProjectV TelegramBot API",
               description: "Web API to interact with Telegram Bot.",
               apiVersion: "v1"
           );

            services.AddJtwAuthentication(jwtOptionsSecion.GetChecked<JwtOptions>());
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request 
        // pipeline.
        public void Configure(IApplicationBuilder app, IHostEnvironment env)
        {
            if (!env.IsDevelopment())
            {
                // The default HSTS value is 30 days. You may want to change this for production 
                // scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            // Enable middleware to serve generated Swagger as a JSON endpoint.
            app.UseSwagger();

            // Enable middleware to serve swagger-ui (HTML, JS, CSS, etc.), 
            // specifying the Swagger JSON endpoint.
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("./swagger/v1/swagger.json", "ProjectV TelegramBot API v1");
                c.RoutePrefix = string.Empty;
            });

            app.ConfigureCustomExceptionMiddleware();
            app.UseHttpsRedirection();

            ConfigureRouting(app);
            app.UseCors();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints => endpoints.MapControllers());
        }

        private static void ConfigureRouting(IApplicationBuilder app)
        {
            var options = app.ApplicationServices.GetRequiredService<IOptions<TelegramBotWebServiceOptions>>().Value;
            var controllerPath = new PathString("/api/v1/update");
            // Polling reads the updates itself, so no path can deliver them.
            PathString? webhookPath = options.IsMode(TelegramBotWebServiceWorkingMode.PollingViaHostedService)
                ? (PathString?) null
                : new PathString("/" + options.GetServiceApiUrl());
            var useToken = options.Bot.Webhook.UseBotTokenInUrl;
            if (!useToken && webhookPath == controllerPath)
            {
                app.UseRouting();
                return;
            }

            // Keep the public path out of route metadata and Swagger.
            var comparison = useToken ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            var matchedWebhook = new object();
            app.Use((context, next) =>
            {
                if (webhookPath is { } path &&
                    HttpMethods.IsPost(context.Request.Method) &&
                    context.Request.Path.Equals(path, comparison))
                {
                    context.Items[matchedWebhook] = true;
                    context.Request.Path = controllerPath;
                }

                return next(context);
            });

            app.UseRouting();

            // Block direct posts to every MVC alias of the update action.
            app.Use((context, next) =>
            {
                var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
                if (action?.ControllerTypeInfo == typeof(UpdateController) &&
                    action.ActionName == nameof(UpdateController.Post) &&
                    !context.Items.ContainsKey(matchedWebhook))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return Task.CompletedTask;
                }

                return next(context);
            });
        }
    }
}
