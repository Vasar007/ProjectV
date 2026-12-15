using System;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.DataAccessLayer.Services.Basic;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;

namespace ProjectV.DataAccessLayer.Services.Tokens
{
    public sealed class InMemoryRefreshTokenInfoService :
        InMemoryTimeBasedDataService<RefreshTokenId, RefreshTokenInfo>, IRefreshTokenInfoService, IDisposable
    {
        private readonly InMemoryUserInfoService _userInfoService;


        public InMemoryRefreshTokenInfoService(
            TimeSpan refreshTokenExpirationTimeout,
            IUserInfoService userInfoService)
            : base(refreshTokenExpirationTimeout)
        {
            userInfoService.ThrowIfNull(nameof(userInfoService));

            // We accept interface to allow DI inject object.
            if (userInfoService is not InMemoryUserInfoService inMemoryUserInfoService)
            {
                throw new ArgumentException(
                    "In-memory IUserInfoService expected.", nameof(userInfoService)
                );
            }

            _userInfoService = inMemoryUserInfoService;

            _userInfoService.OnAddAsync += AddTokenForUserIfNeededAsync;
            _userInfoService.OnUpdateAsync += UpdateTokenForUserIfNeededAsync;
            _userInfoService.OnDeleteAsync += DeleteTokenForUserIfNeededAsync;
        }

        #region IDisposable Members

        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _userInfoService.OnAddAsync -= AddTokenForUserIfNeededAsync;
            _userInfoService.OnUpdateAsync -= UpdateTokenForUserIfNeededAsync;
            _userInfoService.OnDeleteAsync -= DeleteTokenForUserIfNeededAsync;

            _disposed = true;
        }

        #endregion

        #region IRefreshTokenInfoService Implementation

        public override async Task<int> AddAsync(RefreshTokenInfo info)
        {
            info.ThrowIfNull(nameof(info));
            var user = await _userInfoService.FindByIdAsync(info.UserId);
            if (user is null || !_storage.TryAdd(info.Id, info))
            {
                return 0;
            }

            if (!_userInfoService.TrySetRefreshToken(user, info))
            {
                _storage.TryRemove(info.Id, out _);
                return 0;
            }

            if (user.RefreshToken is not null && user.RefreshToken.Id != info.Id)
            {
                _storage.TryRemove(user.RefreshToken.Id, out _);
            }

            return 1;
        }

        public override async Task<int> DeleteAsync(RefreshTokenId id)
        {
            if (!_storage.TryRemove(id, out var token))
            {
                return 0;
            }

            var user = await _userInfoService.FindByIdAsync(token.UserId);
            if (user?.RefreshToken?.Id == id)
            {
                _userInfoService.TrySetRefreshToken(user, null);
            }

            return 1;
        }

        public async Task<RefreshTokenInfo?> FindByUserIdAsync(UserId userId)
        {
            var user = await _userInfoService.FindByIdAsync(userId);
            if (user?.RefreshToken is null)
            {
                return null;
            }

            if (_storage.TryGetValue(user.RefreshToken.Id, out var token) && token.UserId == userId)
            {
                return token;
            }

            // The time-based store can evict a token without calling DeleteAsync.
            _userInfoService.TrySetRefreshToken(user, null);
            return null;
        }

        #endregion

        private async Task AddTokenForUserIfNeededAsync(UserInfo userInfo)
        {
            if (userInfo.RefreshToken is not null)
            {
                await AddAsync(userInfo.RefreshToken);
            }
        }

        private async Task UpdateTokenForUserIfNeededAsync(UserInfo userInfo)
        {
            if (userInfo.RefreshToken is not null)
            {
                await UpdateAsync(userInfo.RefreshToken);
            }
        }

        private async Task DeleteTokenForUserIfNeededAsync(UserInfo userInfo)
        {
            if (userInfo.RefreshToken is not null)
            {
                await DeleteAsync(userInfo.RefreshToken.Id);
            }
        }
    }
}
