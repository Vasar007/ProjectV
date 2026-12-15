using System;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;

namespace ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Authentication
{
    /// <summary>
    /// Runs the real store with a test action at the point of deletion.
    /// </summary>
    internal sealed class StubRefreshTokenInfoService : IRefreshTokenInfoService
    {
        private readonly IRefreshTokenInfoService _store;
        private readonly Func<RefreshTokenId, Task<int>> _delete;

        public StubRefreshTokenInfoService(
            IRefreshTokenInfoService store,
            Func<RefreshTokenId, Task<int>> delete)
        {
            _store = store.ThrowIfNull(nameof(store));
            _delete = delete.ThrowIfNull(nameof(delete));
        }

        public Task<int> AddAsync(RefreshTokenInfo info)
        {
            return _store.AddAsync(info);
        }

        public Task<RefreshTokenInfo?> FindByIdAsync(RefreshTokenId id)
        {
            return _store.FindByIdAsync(id);
        }

        public Task<RefreshTokenInfo> GetByIdAsync(RefreshTokenId id)
        {
            return _store.GetByIdAsync(id);
        }

        public Task<RefreshTokenInfo?> FindByUserIdAsync(UserId userId)
        {
            return _store.FindByUserIdAsync(userId);
        }

        public Task<int> UpdateAsync(RefreshTokenInfo info)
        {
            return _store.UpdateAsync(info);
        }

        public Task<int> DeleteAsync(RefreshTokenId id)
        {
            return _delete(id);
        }
    }
}
