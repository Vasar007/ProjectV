using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Microsoft.Extensions.Options;
using ProjectV.Building;
using ProjectV.Configuration;
using ProjectV.Logging;
using ProjectV.Models.WebServices.Requests;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Properties;
using ProjectV.TelegramBotWebService.v1.Domain.Bot;
using ProjectV.TelegramBotWebService.v1.Domain.Receivers;
using ProjectV.TelegramBotWebService.v1.Domain.Text;
using ProjectV.TelegramBotWebService.v1.Domain.Users.Cache;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace ProjectV.TelegramBotWebService.v1.Domain.Handlers
{
    public sealed class BotMessageHandler : IBotHandler<Message>
    {
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<BotMessageHandler>();

        private readonly IBotService _botService;
        private readonly IProcessingResponseReceiver _responseReceiver;
        private readonly ITelegramUserCache _userCache;
        private readonly ITelegramTextProcessor _textProcessor;

        private readonly TelegramBotWebServiceOptions _options;

        private string StartCommand => _options.Bot.Commands.StartCommand;
        private string ServicesCommand => _options.Bot.Commands.ServicesCommand;
        private string RequestCommand => _options.Bot.Commands.RequestCommand;
        private string CancelCommand => _options.Bot.Commands.CancelCommand;
        private string HelpCommand => _options.Bot.Commands.HelpCommand;


        public BotMessageHandler(
            IBotService botService,
            IProcessingResponseReceiver responseReceiver,
            ITelegramUserCache userCache,
            ITelegramTextProcessor textProcessor,
            IOptions<TelegramBotWebServiceOptions> options)
        {
            _botService = botService.ThrowIfNull(nameof(botService));
            _responseReceiver = responseReceiver.ThrowIfNull(nameof(responseReceiver));
            _userCache = userCache.ThrowIfNull(nameof(userCache));
            _textProcessor = textProcessor.ThrowIfNull(nameof(textProcessor));
            _options = options.GetCheckedValue();
        }

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _responseReceiver.Dispose();

            _disposed = true;
        }

        #endregion

        #region IBotCommandHandler Implementation

        public async Task ProcessAsync(Message message, CancellationToken cancellationToken)
        {
            _logger.Info($"Received Message from {message.Chat.Id}.");

            if (message.Text is null)
            {
                _logger.Warn("Message does not contain text.");
                return;
            }

            IReadOnlyList<string> data = _textProcessor.ParseAsSeparateLines(message.Text);

            string command = _textProcessor.ParseCommand(data[0]);
            var user = new TelegramUserKey(message.Chat.Id, message.From?.Id);

            Task responseTask = command switch
            {
                _ when IsCommand(StartCommand, command) => SendResponseToStartCommand(message.Chat.Id, cancellationToken),

                _ when IsCommand(ServicesCommand, command) => SendResponseToServicesCommand(message.Chat.Id, cancellationToken),

                _ when IsCommand(RequestCommand, command) => SendResponseToRequestCommand(user, cancellationToken),

                _ when IsCommand(CancelCommand, command) => SendResponseToCancelCommand(user, cancellationToken),

                _ when IsCommand(HelpCommand, command) => SendResponseToHelpCommand(message.Chat.Id, cancellationToken),

                _ => TryHandleContinuation(user, data, cancellationToken)
            };

            await responseTask;
        }

        #endregion

        private static bool IsCommand(string expectedCommand, string actualCommand)
        {
            return StringComparer.Ordinal.Equals(expectedCommand, actualCommand);
        }

        private async Task SendResponseToStartCommand(long chatId,
            CancellationToken cancellationToken)
        {
            _logger.Info($"Processes {StartCommand} command.");

            await _botService.SendMessageAsync(
                chatId: chatId,
                text: Messages.HelloMessage,
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken
            );
        }

        private async Task SendResponseToHelpCommand(long chatId,
            CancellationToken cancellationToken)
        {
            _logger.Info($"Processes {HelpCommand} command.");

            await _botService.SendMessageAsync(
                chatId: chatId,
                text: Messages.HelpMessage,
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken
            );
        }

        private async Task SendResponseToServicesCommand(long chatId,
            CancellationToken cancellationToken)
        {
            _logger.Info($"Processes {ServicesCommand} command.");

            await _botService.SendMessageAsync(
                chatId: chatId,
                text: "Available services: " +
                $"{string.Join(", ", ConfigContract.AvailableBeautifiedServices)}.",
                cancellationToken: cancellationToken
            );
        }

        private async Task SendResponseToRequestCommand(TelegramUserKey user,
            CancellationToken cancellationToken)
        {
            _logger.Info($"Processes {RequestCommand} command.");

            _userCache.StartRequest(user);

            ReplyKeyboardMarkup? replyKeyboard = new[]
            {
                ConfigContract.AvailableBeautifiedServices.ToArray(),
                new[] { CancelCommand }
            };

            await _botService.SendMessageAsync(
                chatId: user.ChatId,
                text: "Enter service name.",
                replyMarkup: replyKeyboard,
                cancellationToken: cancellationToken
            );
        }

        private async Task ContinueRequestCommandWithService(long chatId, string serviceName,
            StartJobParamsRequest requestParams, CancellationToken cancellationToken)
        {
            string userInput = _textProcessor.TrimNewLineSeparator(serviceName);
            _logger.Info($"Continue process {RequestCommand} command with service {userInput}.");

            ReplyKeyboardMarkup? replyKeyboard = new[]
            {
                ConfigContract.AvailableBeautifiedServices.ToArray(),
                new[] { CancelCommand }
            };

            if (!ConfigContract.ContainsService(serviceName))
            {
                await _botService.SendMessageAsync(
                    chatId: chatId,
                    text: "Invalid service name. Please, try again.",
                    replyMarkup: replyKeyboard,
                    cancellationToken: cancellationToken
                );
                return;
            }

            serviceName = ConfigContract.GetProperServiceName(serviceName);
            requestParams.Requirements = CreateRequirements(serviceName, $"{serviceName}Common");

            string message = _textProcessor.JoinWithNewLineLSeparator(new[]
            {
                $"Enter data for {serviceName}. Please, use this format:",
                "thingName1",
                "thingName2"
            });

            await _botService.SendMessageAsync(
                chatId: chatId,
                text: message,
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken
            );
        }

        private async Task ContinueRequestCommandWithData(TelegramUserKey user, IReadOnlyList<string> data,
            StartJobParamsRequest jobParams, CancellationToken cancellationToken)
        {
            _logger.Info($"Continue process {RequestCommand} command with data.");

            await _botService.SendMessageAsync(
                chatId: user.ChatId,
                text: "Send request to process data. Return later to see results.",
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken
            );

            // A new request or a cancellation can arrive while the bot sends the reply.
            if (_userCache.TryTakeRequest(user, jobParams))
            {
                jobParams.ThingNames = data.ToList();
                _ = _responseReceiver.ScheduleRequestAsync(_botService, user.ChatId, jobParams, cancellationToken);
            }
        }

        private async Task SendResponseToCancelCommand(TelegramUserKey user,
            CancellationToken cancellationToken)
        {
            _logger.Info($"Processes {CancelCommand} command.");

            string message;
            if (_userCache.TryCancelRequest(user))
            {
                message = "Cancel the operation.";
            }
            else
            {
                message = "No request to cancel.";
            }

            await _botService.SendMessageAsync(
                chatId: user.ChatId,
                text: message,
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken
            );
        }

        private async Task SendResponseToInvalidMessage(long chatId)
        {
            _logger.Info("Processes invalid message.");

            await _botService.SendMessageAsync(
                chatId: chatId,
                text: $"Invalid message. See usage at {HelpCommand} command.",
                replyMarkup: new ReplyKeyboardRemove()
            );
        }

        private async Task TryHandleContinuation(TelegramUserKey user, IReadOnlyList<string> data,
            CancellationToken cancellationToken)
        {
            if (!_userCache.TryGetRequest(user, out StartJobParamsRequest? jobData))
            {
                await SendResponseToInvalidMessage(user.ChatId);
                return;
            }

            if (jobData.Requirements is null)
            {
                string serviceName = data[0];
                await ContinueRequestCommandWithService(user.ChatId, serviceName, jobData, cancellationToken);
                return;
            }

            await ContinueRequestCommandWithData(user, data, jobData, cancellationToken);
        }

        private static ConfigRequirements CreateRequirements(string serviceName,
            string appraisalName)
        {
            serviceName.ThrowIfNullOrEmpty(nameof(serviceName));
            appraisalName.ThrowIfNullOrEmpty(nameof(appraisalName));

            var requirementsCreator = new RequirementsCreator();

            requirementsCreator.AddServiceRequirement(serviceName);
            requirementsCreator.AddAppraisalRequirement(appraisalName);

            return requirementsCreator.GetResult();
        }
    }
}
