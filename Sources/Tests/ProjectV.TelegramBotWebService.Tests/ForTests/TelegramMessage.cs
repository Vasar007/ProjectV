using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;

namespace ProjectV.TelegramBotWebService.Tests.ForTests
{
    internal sealed record TelegramMessage(long ChatId, string Text)
    {
        public object ToUpdate(int updateId = 1)
        {
            return new
            {
                update_id = updateId,
                message = new
                {
                    message_id = 12,
                    chat = new { id = ChatId, type = "private" },
                    text = Text,
                },
            };
        }

        /// <summary>
        /// Creates a private command with a numeric date, sender and command entity.
        /// </summary>
        public object ToCommandUpdate(int updateId, int messageId)
        {
            const string firstName = "Test";
            return new
            {
                update_id = updateId,
                message = new
                {
                    message_id = messageId,
                    from = new { id = ChatId, is_bot = false, first_name = firstName, language_code = "en" },
                    chat = new { id = ChatId, first_name = firstName, type = "private" },
                    date = StubTelegramApi.MessageDate,
                    text = Text,
                    entities = new[] { new { offset = 0, length = Text.Length, type = "bot_command" } },
                },
            };
        }
    }
}
