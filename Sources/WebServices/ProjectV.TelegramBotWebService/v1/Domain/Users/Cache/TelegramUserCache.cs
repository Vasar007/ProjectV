using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Acolyte.Assertions;
using ProjectV.Models.WebServices.Requests;

namespace ProjectV.TelegramBotWebService.v1.Domain.Users.Cache
{
    public sealed class TelegramUserCache : ITelegramUserCache
    {
        private readonly ConcurrentDictionary<TelegramUserKey, StartJobParamsRequest> _cache = new();


        public TelegramUserCache()
        {
        }

        #region ITelegramUserCache Implementation

        public void StartRequest(TelegramUserKey user)
        {
            _cache[user] = new StartJobParamsRequest();
        }

        public bool TryGetRequest(TelegramUserKey user, [MaybeNullWhen(false)] out StartJobParamsRequest jobParams)
        {
            return _cache.TryGetValue(user, out jobParams);
        }

        public bool TryCancelRequest(TelegramUserKey user)
        {
            return _cache.TryRemove(user, out _);
        }

        public bool TryTakeRequest(TelegramUserKey user, StartJobParamsRequest request)
        {
            request.ThrowIfNull(nameof(request));
            return _cache.TryRemove(KeyValuePair.Create(user, request));
        }

        #endregion
    }
}
