using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    internal sealed record PollingUpdate(int Id, long ChatId, string? Text, long? SenderId = null, bool Edited = false)
    {
        public object ToPayload()
        {
            var message = new
            {
                message_id = Edited ? 1 : Id + 1000,
                date = StubTelegramApi.MessageDate,
                chat = new { id = ChatId, type = SenderId is null ? "private" : "group" },
                from = SenderId is null ? null : new { id = SenderId, first_name = "Test", is_bot = false },
                text = Text,
            };
            return Edited
                ? new { update_id = Id, edited_message = message }
                : new { update_id = Id, message };
        }
    }
}
