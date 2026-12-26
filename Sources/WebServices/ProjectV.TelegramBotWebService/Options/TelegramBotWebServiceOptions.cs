using System.ComponentModel.DataAnnotations;
using Acolyte.Assertions;
using ProjectV.Configuration;

namespace ProjectV.TelegramBotWebService.Options
{
    public sealed class TelegramBotWebServiceOptions : IOptions
    {
        [Required]
        public BotOptions Bot { get; init; } = default!;

        [Required(AllowEmptyStrings = false)]
        public string ServiceApiUrl { get; init; } = default!;

        public TelegramBotWebServiceWorkingMode WorkingMode { get; init; } =
            TelegramBotWebServiceWorkingMode.Default;

        public bool IgnoreServiceSetupErrors { get; init; } = false;


        public TelegramBotWebServiceOptions()
        {
        }

        #region IOptions Implementation

        public void Validate()
        {
            Bot.ThrowIfNull(nameof(Bot));
            ServiceApiUrl.ThrowIfNullOrWhiteSpace(nameof(ServiceApiUrl));
            WorkingMode.ThrowIfUndefined(nameof(WorkingMode));

            Bot.Validate();
            if (!IsMode(TelegramBotWebServiceWorkingMode.PollingViaHostedService))
            {
                // Polling never registers a webhook, so it needs no webhook address.
                Bot.Webhook.Validate();
            }
        }

        #endregion

        public TelegramBotWebServiceWorkingMode GetWorkingModeForDefault()
        {
            return TelegramBotWebServiceWorkingMode.PollingViaHostedService;
        }

        public bool IsMode(TelegramBotWebServiceWorkingMode expectedMode)
        {
            expectedMode.ThrowIfUndefined(nameof(expectedMode));

            if (WorkingMode == TelegramBotWebServiceWorkingMode.Default)
            {
                return GetWorkingModeForDefault() == expectedMode;
            }

            return WorkingMode == expectedMode;
        }

        public string GetFullWebhookUrl()
        {
            var webhookUrl = Bot.Webhook.Url;
            var serviceApiUrl = GetServiceApiUrl();

            if (!webhookUrl.EndsWith('/') && !serviceApiUrl.StartsWith('/'))
            {
                // Append exactly one slash to the start of API URL.
                serviceApiUrl = $"/{serviceApiUrl}";
            }

            return $"{webhookUrl}{serviceApiUrl}";
        }

        public string GetServiceApiUrl()
        {
            if (Bot.Webhook.UseBotTokenInUrl)
            {
                return ConstructWebhookUrlWithBotToken();
            }

            return ConstructUrlWithServiceApi();
        }

        private string ConstructWebhookUrlWithBotToken()
        {
            var prefix = Bot.Webhook.BotApiUrl.Trim('/');
            return prefix.Length == 0 ? Bot.Token : $"{prefix}/{Bot.Token}";
        }

        private string ConstructUrlWithServiceApi()
        {
            var serviceApiUrl = ServiceApiUrl;
            if (serviceApiUrl.StartsWith('/'))
            {
                // Trim exactly one slash from the start.
                serviceApiUrl = serviceApiUrl[1..];
            }

            return serviceApiUrl;
        }
    }
}
