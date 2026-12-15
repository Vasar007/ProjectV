using System.Diagnostics.CodeAnalysis;
using ProjectV.Models.WebServices.Requests;

namespace ProjectV.TelegramBotWebService.v1.Domain.Users.Cache
{
    public interface ITelegramUserCache
    {
        void StartRequest(TelegramUserKey user);

        bool TryGetRequest(TelegramUserKey user, [MaybeNullWhen(false)] out StartJobParamsRequest jobParams);

        bool TryCancelRequest(TelegramUserKey user);

        bool TryTakeRequest(TelegramUserKey user, StartJobParamsRequest request);
    }
}
