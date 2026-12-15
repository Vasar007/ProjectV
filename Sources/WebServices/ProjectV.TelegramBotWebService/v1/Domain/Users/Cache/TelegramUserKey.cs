namespace ProjectV.TelegramBotWebService.v1.Domain.Users.Cache
{
    public readonly record struct TelegramUserKey(long ChatId, long? UserId);
}
