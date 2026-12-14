using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ProjectV.Tests
{
    internal sealed class TestWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup>
        where TStartup : class
    {
        public Dictionary<string, string?> Settings { get; } = new()
        {
            ["JwtOptions:SecretKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["JwtOptions:Issuer"] = "projectv-tests",
            ["JwtOptions:Audience"] = "projectv-client",
            ["UserServiceOptions:ShouldCreateSystemUser"] = "false",
            ["UserServiceOptions:CanUseSystemUserToAuthenticate"] = "false",
        };

        public Action<IServiceCollection>? ConfigureServices { get; init; }

        public TestWebApplicationFactory()
        {
            ClientOptions.BaseAddress = new Uri("https://localhost");
            ClientOptions.AllowAutoRedirect = false;
        }

        protected override IHostBuilder CreateHostBuilder()
        {
            // Run the real Startup without the entry point that registers a live Telegram webhook.
            return Host.CreateDefaultBuilder()
                .ConfigureWebHostDefaults(builder => builder.UseStartup<TStartup>());
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(Settings));
            if (ConfigureServices is not null)
            {
                builder.ConfigureTestServices(ConfigureServices);
            }
        }
    }
}
