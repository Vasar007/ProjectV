using System;
using System.Buffers.Text;
using Acolyte.Assertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.CommonWebApi.Authorization.Tokens.Generators;
using ProjectV.CommonWebApi.Authorization.Tokens.Services;
using ProjectV.CommonWebApi.Authorization.Users.Services;
using ProjectV.CommonWebApi.Middleware.Extensions;
using ProjectV.CommonWebApi.Models.Options;
using ProjectV.CommonWebApi.Service.Extensions;
using ProjectV.CommunicationWebService.v1.Domain.Configuration;
using ProjectV.CommunicationWebService.v1.Domain.Processing;
using ProjectV.Configuration.Options;
using ProjectV.Core.DependencyInjection;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.DataAccessLayer.Services.Users;

namespace ProjectV.CommunicationWebService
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
            var jwtOptionsSecion = Configuration.GetSection(nameof(JwtOptions));
            var userServiceOptionsSection = Configuration.GetSection(nameof(UserServiceOptions));
            var jwtConfig = jwtOptionsSecion.GetChecked<JwtOptions>();
            var serviceOptions = serviceOptionsSection.GetChecked<ProjectVServiceOptions>();
            ValidateOptions(serviceOptions, jwtConfig, userServiceOptionsSection.Get<UserServiceOptions>());

            services.AddHttpClientWithOptions(serviceOptions.HttpClient);
            services.AddSingleton<IConfigurationReceiver, ConfigurationReceiver>();
            services.AddSingleton<IProcessingResponseReceiver, ProcessingResponseReceiver>();

            services.AddTransient<IPasswordManager, PasswordManager>();
            services.AddSingleton<IUserInfoService, InMemoryUserInfoService>();
            services.AddSingleton<IRefreshTokenInfoService, InMemoryRefreshTokenInfoService>(
                provider => new InMemoryRefreshTokenInfoService(
                    jwtConfig.RefreshTokenExpirationTimeout,
                    provider.GetRequiredService<IUserInfoService>()
                )
            );
            services.AddTransient<ITokenGenerator, TokenGenerator>();
            services.AddSingleton<ITokenService, TokenService>();
            services.AddSingleton<IUserService, UserService>();

            services
                .Configure<ProjectVServiceOptions>(serviceOptionsSection)
                .Configure<JwtOptions>(jwtOptionsSecion)
                .Configure<UserServiceOptions>(userServiceOptionsSection);

            services
                .AddMvc(mvcOptions => mvcOptions.EnableEndpointRouting = false)
                .AddNewtonsoftJson();

            services.AddApiVersioningByNamespaceConvention();

            // Register the Swagger generator, defining 1 or more Swagger documents.
            services.ConfigureSwaggerGenWithOpenApi(
                title: "ProjectV Communication API",
                description: "Public Web API to make requests to ThingAppriser service.",
                apiVersion: "v1"
            );

            services.AddJtwAuthentication(jwtConfig);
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
                c.SwaggerEndpoint("./swagger/v1/swagger.json", "ProjectV Communication API v1");
                c.RoutePrefix = string.Empty;
            });

            app.ConfigureCustomExceptionMiddleware();
            app.UseHttpsRedirection();

            app.UseRouting();
            app.UseCors();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

        // The bot uses the same options types with fewer values, so only the values of this service are required.
        private static void ValidateOptions(ProjectVServiceOptions serviceOptions, JwtOptions jwtOptions,
            UserServiceOptions? userServiceOptions)
        {
            serviceOptions.Validate();

            RestApiOptions restApi = serviceOptions.RestApi;
            EnsureWebAddress(
                restApi.ConfigurationServiceBaseAddress, nameof(restApi.ConfigurationServiceBaseAddress)
            );
            EnsureWebAddress(
                restApi.ProcessingServiceBaseAddress, nameof(restApi.ProcessingServiceBaseAddress)
            );
            restApi.ConfigurationServiceApiUrl.ThrowIfNullOrWhiteSpace(nameof(restApi.ConfigurationServiceApiUrl));
            restApi.ProcessingServiceApiUrl.ThrowIfNullOrWhiteSpace(nameof(restApi.ProcessingServiceApiUrl));

            userServiceOptions?.Validate();

            if (!Base64.IsValid(jwtOptions.SecretKey))
            {
                throw new ArgumentException(
                    "The secret key for tokens must be Base64 text.", nameof(jwtOptions.SecretKey)
                );
            }
        }

        private static void EnsureWebAddress(string? address, string optionName)
        {
            // On Linux, a path such as "/processing" is also an absolute URI.
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException(
                    "The address of the service must be an absolute HTTP or HTTPS URL.", optionName
                );
            }
        }
    }
}
