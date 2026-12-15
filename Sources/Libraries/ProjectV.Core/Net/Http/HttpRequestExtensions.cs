using System;
using System.Net.Http;
using System.Net.Http.Formatting;
using Acolyte.Assertions;

namespace ProjectV.Core.Net.Http
{
    public static class HttpRequestExtensions
    {
        private static readonly string TimeoutPropertyKey = "RequestTimeout";
        private static HttpRequestOptionsKey<TimeSpan?> TimeoutPropertyStrongKey => new(TimeoutPropertyKey);
        private static readonly HttpRequestOptionsKey<bool> DisableRetriesKey = new("ProjectV.DisableRetries");

        public static HttpRequestMessage WithoutAutomaticRetries(this HttpRequestMessage request)
        {
            request.ThrowIfNull(nameof(request));

            request.Options.Set(DisableRetriesKey, true);
            return request;
        }

        internal static bool AllowsAutomaticRetries(this HttpRequestMessage request)
        {
            return !request.Options.TryGetValue(DisableRetriesKey, out bool disabled) || !disabled;
        }

        public static void SetTimeout(this HttpRequestMessage request, TimeSpan? timeout)
        {
            request.ThrowIfNull(nameof(request));

            request.Options.Set(TimeoutPropertyStrongKey, timeout);
        }

        public static TimeSpan? FindTimeout(this HttpRequestMessage request)
        {
            request.ThrowIfNull(nameof(request));

            if (request.Options.TryGetValue(TimeoutPropertyStrongKey, out var timeout))
            {
                return timeout;
            }

            return null;
        }

        public static HttpRequestMessage AsJson<TValue>(this HttpRequestMessage request,
            TValue value)
            where TValue : class
        {
            request.ThrowIfNull(nameof(request));

            request.Content = new ObjectContent<TValue>(value, new JsonMediaTypeFormatter());
            return request;
        }
    }
}
