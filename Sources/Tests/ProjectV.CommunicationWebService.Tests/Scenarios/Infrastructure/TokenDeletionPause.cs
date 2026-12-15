using System;
using System.Threading.Tasks;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.Models.Authorization.Tokens;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    /// <summary>
    /// Pause deletion while the test starts logout. Disposal lets the store continue.
    /// </summary>
    internal sealed class TokenDeletionPause : IDisposable
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _resume = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly IRefreshTokenInfoService _store;
        private readonly TimeSpan _timeout;

        public Task Started => _started.Task;

        public TokenDeletionPause(IRefreshTokenInfoService store, TimeSpan timeout)
        {
            _store = store;
            _timeout = timeout;
        }

        public async Task<int> DeleteAsync(RefreshTokenId id)
        {
            _started.TrySetResult();
            await _resume.Task.WaitAsync(_timeout);
            return await _store.DeleteAsync(id);
        }

        public void Dispose()
        {
            _resume.TrySetResult();
        }
    }
}
