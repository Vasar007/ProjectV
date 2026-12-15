using System;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProjectV.CommonWebApi.Authorization.Tokens.Services;
using ProjectV.CommonWebApi.Authorization.Users.Services;
using ProjectV.CommonWebApi.Models.Options;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Authentication;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    public abstract class RefreshSessionScenarioBaseTest : ScenarioBaseTest
    {
        protected IRefreshTokenInfoService Tokens => Factory.Services.GetRequiredService<IRefreshTokenInfoService>();
        protected IUserInfoService Users => Factory.Services.GetRequiredService<IUserInfoService>();
        protected ITokenService TokenService => Factory.Services.GetRequiredService<ITokenService>();
        protected JwtOptions Lifetimes => Factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

        protected RefreshSessionScenarioBaseTest()
        {
        }

        protected IServiceScope CreateRequestScope()
        {
            return Factory.Services.CreateScope();
        }

        protected static ITokenService ResolveTokenService(IServiceScope scope)
        {
            return scope.ServiceProvider.GetRequiredService<ITokenService>();
        }

        protected TokenService CreateTokenServiceWithEviction()
        {
            return CreateTokenService(EvictOnDeleteAsync);
        }

        protected TokenService CreateTokenServiceWithFailedDelete()
        {
            return CreateTokenService(_ => Task.FromResult(0));
        }

        private protected TokenService PauseTokenDeletion(TimeSpan timeout, out TokenDeletionPause pause)
        {
            pause = new TokenDeletionPause(Tokens, timeout);
            return CreateTokenService(pause.DeleteAsync);
        }

        protected UserService CreateUserService(ITokenService tokens)
        {
            return ActivatorUtilities.CreateInstance<UserService>(Factory.Services, tokens);
        }

        protected async Task ExpireAsync(RefreshTokenInfo stored)
        {
            var expired = new RefreshTokenInfo(
                stored.Id,
                stored.UserId,
                stored.TokenHash,
                stored.TokenSalt,
                stored.CreationTimeUtc,
                stored.CreationTimeUtc
            )
            {
                SessionId = stored.SessionId,
            };
            (await Tokens.UpdateAsync(expired)).Should().Be(1);
        }

        protected async Task MakeStaleAsync(RefreshTokenInfo stored)
        {
            var lifetime = Lifetimes.RefreshTokenExpirationTimeout;
            var stale = new RefreshTokenInfo(
                stored.Id,
                stored.UserId,
                stored.TokenHash,
                stored.TokenSalt,
                stored.CreationTimeUtc.Subtract(lifetime).AddSeconds(-1),
                stored.ExpiryDateUtc
            )
            {
                SessionId = stored.SessionId,
            };
            (await Tokens.UpdateAsync(stale)).Should().Be(1);
        }

        protected async Task<RefreshTokenInfo> GetStoredTokenAsync(UserId userId)
        {
            var stored = await Tokens.FindByUserIdAsync(userId);
            stored.Should().NotBeNull();
            stored!.UserId.Should().Be(userId);
            ((await Users.GetByIdAsync(userId)).RefreshToken?.Id).Should().Be(stored.Id);
            return stored;
        }

        protected Task<HttpResponseMessage> RefreshAsync(UserId userId, TokenResponse session)
        {
            return CommunicationApi.RefreshTokenAsync(Client, userId.Value, session.RefreshToken.Token);
        }

        protected static async Task<HttpResponseMessage[]> AwaitResponsesAsync(
            Task<HttpResponseMessage> first,
            Task<HttpResponseMessage> second
        )
        {
            try
            {
                return await Task.WhenAll(first, second);
            }
            catch
            {
                if (first.IsCompletedSuccessfully)
                {
                    (await first).Dispose();
                }

                if (second.IsCompletedSuccessfully)
                {
                    (await second).Dispose();
                }

                throw;
            }
        }

        private TokenService CreateTokenService(Func<RefreshTokenId, Task<int>> delete)
        {
            var store = new StubRefreshTokenInfoService(Tokens, delete);
            return ActivatorUtilities.CreateInstance<TokenService>(Factory.Services, store);
        }

        private async Task<int> EvictOnDeleteAsync(RefreshTokenId id)
        {
            await MakeStaleAsync(await Tokens.GetByIdAsync(id));
            var deleted = await Tokens.DeleteAsync(id);
            deleted.Should().Be(0);
            return deleted;
        }
    }
}
