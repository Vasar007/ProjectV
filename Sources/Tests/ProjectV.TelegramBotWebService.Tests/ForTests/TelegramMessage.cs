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
    }
}
