using System.Net.Http;
using Acolyte.Assertions;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using ProjectV.Configuration.Options;
using ProjectV.Core.Net.Polly;

namespace ProjectV.Core.Net.Http
{
    public static class HttpClientBuilderExtensions
    {
        public static IHttpClientBuilder AddHttpOptions(
           this IHttpClientBuilder builder, HttpClientOptions options)
        {
            builder.ThrowIfNull(nameof(builder));
            options.ThrowIfNull(nameof(options));

            return builder
                .ConfigurePrimaryHttpMessageHandlerWithOptions(options)
                .AddHttpErrorPoliciesWithOptions(options)
                .AddHttpMessageHandlersWithOptions(options); // Common handlers should be placed after Polly ones!
        }

        public static IHttpClientBuilder AddHttpMessageHandlersWithOptions(
           this IHttpClientBuilder builder, HttpClientOptions options)
        {
            builder.ThrowIfNull(nameof(builder));
            options.ThrowIfNull(nameof(options));

            return builder
                .AddHttpMessageHandler(() => new HttpClientTimeoutHandler(options));
        }

        public static IHttpClientBuilder ConfigurePrimaryHttpMessageHandlerWithOptions(
           this IHttpClientBuilder builder, HttpClientOptions options)
        {
            builder.ThrowIfNull(nameof(builder));
            options.ThrowIfNull(nameof(options));

            return builder
                .ConfigurePrimaryHttpMessageHandler(() => options.ConfigureHandlerWithOptions());
        }

        /// <summary>
        /// Configures common project error policy for HTTP client.
        /// </summary>
        /// <param name="builder">The <see cref="IHttpClientBuilder" />.</param>
        /// <param name="options">The client options.</param>
        /// <returns>
        /// An <see cref="IHttpClientBuilder" /> that can be used to configure the client.
        /// </returns>
        /// <remarks>
        /// A job can start before its response fails. Job submissions opt out of both retry policies.
        /// </remarks>
        public static IHttpClientBuilder AddHttpErrorPoliciesWithOptions(
            this IHttpClientBuilder builder, HttpClientOptions options)
        {
            builder.ThrowIfNull(nameof(builder));
            options.ThrowIfNull(nameof(options));

            var transient = HttpPolicyExtensions.HandleTransientHttpError().WaitAndRetryWithOptionsAsync(options);
            var timeout = PolicyCreator.WaitAndRetryWithOptionsOnTimeoutExceptionAsync(options);
            var noRetry = Policy.NoOpAsync<HttpResponseMessage>();

            return builder
                .AddPolicyHandler(request => request.AllowsAutomaticRetries() ? transient : noRetry)
                .AddPolicyHandler(request => request.AllowsAutomaticRetries() ? timeout : noRetry);
        }
    }
}
