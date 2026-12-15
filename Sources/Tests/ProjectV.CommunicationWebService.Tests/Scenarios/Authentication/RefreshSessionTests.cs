using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProjectV.CommonWebApi.Authorization.Tokens.Services;
using ProjectV.CommonWebApi.Authorization.Users.Services;
using ProjectV.CommonWebApi.Models.Options;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Authentication;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class RefreshSessionTests : ScenarioBaseTest
    {
        private IRefreshTokenInfoService Tokens => Factory.Services.GetRequiredService<IRefreshTokenInfoService>();
        private IUserInfoService Users => Factory.Services.GetRequiredService<IUserInfoService>();

        public RefreshSessionTests()
            : base(allowSignup: true)
        {
        }

        [Fact]
        public async Task Login_RegisteredUser_StoresAndReturnsBothConfiguredLifetimes()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var options = Factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

            // Act.
            var login = await SignInAsync();

            // Assert.
            var stored = await GetStoredTokenAsync(userId);
            var expectedExpiry = stored.CreationTimeUtc.Add(options.RefreshTokenExpirationTimeout);
            stored.ExpiryDateUtc.Should().Be(expectedExpiry);
            login.RefreshToken.ExpiryDateUtc.Should().Be(expectedExpiry);
            login.AccessToken.ExpiryDateUtc.Should().Be(stored.CreationTimeUtc.Add(options.AccessTokenExpirationTimeout));
        }

        [Fact]
        public async Task Login_SecondLogin_ReplacesTheFirstSessionAndAllowsRefreshByName()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var first = await SignInAsync();
            var original = await GetStoredTokenAsync(userId);

            // Act.
            var second = await SignInAsync();

            // Assert.
            var current = await GetStoredTokenAsync(userId);
            current.Id.Should().NotBe(original.Id);
            (await Tokens.FindByIdAsync(original.Id) is null).Should().BeTrue();
            using var replay = await RefreshAsync(userId, first);
            await AssertInvalidTokenAsync(replay);
            using var refresh = await CommunicationApi.RefreshTokenAsync(Client, null, second.RefreshToken.Token, AccountName);
            await ReadTokensAsync(refresh);
        }

        [Fact]
        public async Task Login_StoreEvictsTokenDuringDelete_IssuesAUsableSession()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            await SignInAsync();
            var original = await GetStoredTokenAsync(userId);
            using var tokens = CreateTokenService(EvictOnDeleteAsync);
            var users = CreateUserService(tokens);
            var request = new LoginRequest { UserName = AccountName, Password = AccountPassword };

            // Act.
            var login = await users.LoginAsync(request);

            // Assert.
            login.Success.Should().BeTrue();
            (await Tokens.FindByIdAsync(original.Id) is null).Should().BeTrue();
            using var refresh = await RefreshAsync(userId, login);
            await ReadTokensAsync(refresh);
        }

        [Fact]
        public async Task Login_DeleteLeavesTokenInStore_RejectsReplacement()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var original = await SignInAsync();
            using var tokens = CreateTokenService(_ => Task.FromResult(0));

            // Act.
            var replacement = await tokens.GenerateTokensAsync(userId);

            // Assert.
            (replacement is null).Should().BeTrue();
            using var refresh = await RefreshAsync(userId, original);
            await ReadTokensAsync(refresh);
        }

        [Fact]
        public async Task RefreshToken_StoreEvictsTokenDuringDelete_RejectsReplacement()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            using var tokens = CreateTokenService(EvictOnDeleteAsync);
            var request = new RefreshTokenRequest { UserId = userId.Value, RefreshToken = login.RefreshToken.Token };

            // Act.
            var result = await tokens.RefreshTokensAsync(request);

            // Assert.
            result.Success.Should().BeFalse();
            result.ErrorCode.Should().Be(ResponseErrorCodes.InvalidRefreshToken);
            (await Tokens.FindByUserIdAsync(userId) is null).Should().BeTrue();
        }

        [Fact]
        public async Task RefreshToken_ValidId_RotatesOnceAndLogoutRevokesTheReplacement()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();

            // Act.
            using var refresh = await RefreshAsync(userId, login);
            var replacement = await ReadTokensAsync(refresh);
            using var replay = await RefreshAsync(userId, login);

            // Assert.
            await AssertInvalidTokenAsync(replay);

            // Act.
            using var next = await RefreshAsync(userId, replacement);
            var current = await ReadTokensAsync(next);
            Authorize(current);
            using var logout = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertRevokedAsync(userId, current);
            var fresh = await SignInAsync();
            using var renewed = await RefreshAsync(userId, fresh);
            await ReadTokensAsync(renewed);
        }

        [Fact]
        public async Task Logout_BearerFromLogin_ClearsTheUserLinkAndDeletesTheToken()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var original = await GetStoredTokenAsync(userId);
            Authorize(login);

            // Act.
            using var response = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await Tokens.FindByIdAsync(original.Id) is null).Should().BeTrue();
            await AssertRevokedAsync(userId, login);
        }

        [Fact]
        public async Task Logout_RetryAfterAnotherLogin_KeepsTheNewSession()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var first = await SignInAsync();
            Authorize(first);
            using var logout = await CommunicationApi.LogoutAsync(Client);
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            Client.DefaultRequestHeaders.Authorization = null;
            var second = await SignInAsync();
            Authorize(first);

            // Act.
            using var retry = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            retry.StatusCode.Should().Be(HttpStatusCode.OK);
            Client.DefaultRequestHeaders.Authorization = null;
            using var refresh = await RefreshAsync(userId, second);
            await ReadTokensAsync(refresh);
        }

        [Fact]
        public async Task Logout_OriginalBearerAfterRefresh_RevokesTheReplacement()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            using var refresh = await RefreshAsync(userId, login);
            var replacement = await ReadTokensAsync(refresh);
            Authorize(login);

            // Act.
            using var logout = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertRevokedAsync(userId, replacement);
        }

        [Fact]
        public async Task Logout_StoreEvictsTokenDuringDelete_SucceedsAndClearsTheLink()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var sessionId = (await GetStoredTokenAsync(userId)).SessionId;
            using var tokens = CreateTokenService(EvictOnDeleteAsync);
            var users = CreateUserService(tokens);

            // Act.
            var result = await users.LogoutAsync(userId, sessionId);

            // Assert.
            result.Success.Should().BeTrue();
            await AssertRevokedAsync(userId, login);
        }

        [Fact]
        public async Task Logout_TwoUsersOnTheSameHost_RevokesOnlyTheSignedOutSession()
        {
            // Arrange.
            const string otherName = "second-user";
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var otherId = await RegisterUserAsync(otherName);
            var otherLogin = await SignInAsync(otherName);
            var otherToken = await GetStoredTokenAsync(otherId);
            Authorize(login);

            // Act.
            using var logout = await CommunicationApi.LogoutAsync(Client);
            using var repeated = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            repeated.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertRevokedAsync(userId, login);
            (await GetStoredTokenAsync(otherId)).Id.Should().Be(otherToken.Id);
            Client.DefaultRequestHeaders.Authorization = null;
            using var refresh = await RefreshAsync(otherId, otherLogin);
            await ReadTokensAsync(refresh);
            (await GetStoredTokenAsync(otherId)).Id.Should().NotBe(otherToken.Id);
        }

        [Fact]
        public async Task DeleteRefreshToken_ExistingSession_ReportsOnlyTheFirstDeletion()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var service = Factory.Services.GetRequiredService<ITokenService>();

            // Act.
            var deleted = await service.DeleteRefreshTokenAsync(userId);
            var repeated = await service.DeleteRefreshTokenAsync(userId);

            // Assert.
            deleted.Should().BeTrue();
            repeated.Should().BeFalse();
            await AssertRevokedAsync(userId, login);
        }

        [Fact]
        public async Task RefreshToken_NoUserDetails_ReturnsBadRequest()
        {
            // Arrange.
            await RegisterUserAsync();
            var login = await SignInAsync();

            // Act.
            using var response = await CommunicationApi.RefreshTokenAsync(Client, null, login.RefreshToken.Token);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            await AssertErrorAsync(
                response,
                ResponseErrorCodes.MissingRefreshTokenDetails,
                ResponseErrorMessages.MissingRefreshTokenDetails
            );
        }

        [Fact]
        public async Task RefreshToken_UnknownId_DoesNotFallBackToAValidName()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var unknownId = Guid.NewGuid();

            // Act.
            using var response = await CommunicationApi.RefreshTokenAsync(Client, unknownId, login.RefreshToken.Token, AccountName);

            // Assert.
            await AssertNotFoundAsync(response);
            using var valid = await RefreshAsync(userId, login);
            await ReadTokensAsync(valid);
        }

        [Fact]
        public async Task RefreshToken_ConflictingName_RejectsTheRequestAndKeepsTheSession()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            const string otherUser = "different-user";

            // Act.
            using var conflict = await CommunicationApi.RefreshTokenAsync(
                Client,
                userId.Value,
                login.RefreshToken.Token,
                otherUser
            );

            // Assert.
            await AssertNotFoundAsync(conflict);
            using var valid = await CommunicationApi.RefreshTokenAsync(
                Client,
                Guid.Empty,
                login.RefreshToken.Token,
                AccountName
            );
            await ReadTokensAsync(valid);
        }

        [Fact]
        public async Task RefreshToken_DeletedUser_CannotRefreshOrLogOut()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            Authorize(login);
            (await Users.DeleteAsync(userId)).Should().Be(1);

            // Act.
            using var refresh = await RefreshAsync(userId, login);
            using var logout = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            await AssertNotFoundAsync(refresh);
            logout.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            await AssertErrorAsync(logout, ResponseErrorCodes.LogoutFailed, ResponseErrorMessages.LogoutFailed);
        }

        [Fact]
        public async Task RefreshToken_ExpiredSession_RejectsTheCorrectToken()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var stored = await GetStoredTokenAsync(userId);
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

            // Act.
            using var response = await RefreshAsync(userId, login);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            await AssertErrorAsync(response, ResponseErrorCodes.RefreshTokenExpired, ResponseErrorMessages.RefreshTokenExpired);
            (await GetStoredTokenAsync(userId)).Id.Should().Be(stored.Id);
        }

        [Fact]
        public async Task RefreshToken_StoreEvictsSession_ClearsTheLinkAndAllowsAnotherLogin()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var stored = await GetStoredTokenAsync(userId);
            await MakeStaleAsync(stored);

            // Act.
            using var response = await RefreshAsync(userId, login);

            // Assert.
            await AssertNotFoundAsync(response);
            (await Tokens.FindByIdAsync(stored.Id) is null).Should().BeTrue();
            ((await Users.GetByIdAsync(userId)).RefreshToken is null).Should().BeTrue();
            var fresh = await SignInAsync();
            using var renewed = await RefreshAsync(userId, fresh);
            await ReadTokensAsync(renewed);
        }

        [Fact]
        public async Task RefreshToken_ConcurrentRequests_OnlyOneCanReplaceTheSession()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();

            // Act.
            var responses = await Task.WhenAll(RefreshAsync(userId, login), RefreshAsync(userId, login));
            using var first = responses[0];
            using var second = responses[1];

            // Assert.
            var winner = await ReadTokensAsync(first.IsSuccessStatusCode ? first : second);
            await AssertInvalidTokenAsync(first.IsSuccessStatusCode ? second : first);
            using var next = await RefreshAsync(userId, winner);
            await ReadTokensAsync(next);
        }

        [Fact]
        public void TokenService_DifferentRequestScopes_ShareTheSameInstance()
        {
            // Arrange.
            using var first = Factory.Services.CreateScope();
            using var second = Factory.Services.CreateScope();

            // Act.
            var firstService = first.ServiceProvider.GetRequiredService<ITokenService>();
            var secondService = second.ServiceProvider.GetRequiredService<ITokenService>();

            // Assert.
            secondService.Should().BeSameAs(firstService);
        }

        [Fact]
        public async Task Logout_DuringRefreshDeletion_WaitsAndRevokesTheReplacement()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var sessionId = (await GetStoredTokenAsync(userId)).SessionId;
            var request = new RefreshTokenRequest { UserId = userId.Value, RefreshToken = login.RefreshToken.Token };
            var deleting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var resume = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var timeout = TimeSpan.FromSeconds(10);
            using var tokens = CreateTokenService(async id =>
            {
                deleting.TrySetResult(true);
                await resume.Task.WaitAsync(timeout);
                return await Tokens.DeleteAsync(id);
            });
            var users = CreateUserService(tokens);

            // Act.
            var refresh = tokens.RefreshTokensAsync(request);
            await deleting.Task.WaitAsync(timeout);
            var logout = users.LogoutAsync(userId, sessionId);
            var logoutWaited = !logout.IsCompleted;
            resume.SetResult(true);
            var replacement = await refresh.WaitAsync(timeout);
            var result = await logout.WaitAsync(timeout);

            // Assert.
            logoutWaited.Should().BeTrue();
            replacement.Success.Should().BeTrue();
            result.Success.Should().BeTrue();
            await AssertRevokedAsync(userId, replacement);
        }

        [Fact]
        public async Task Logout_ConcurrentRefresh_LeavesNoSessionToReplay()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            Authorize(login);

            // Act.
            var responses = await Task.WhenAll(RefreshAsync(userId, login), CommunicationApi.LogoutAsync(Client));
            using var refresh = responses[0];
            using var logout = responses[1];

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertRevokedAsync(userId, login);
            if (refresh.IsSuccessStatusCode)
            {
                var replacement = await ReadTokensAsync(refresh);
                await AssertRevokedAsync(userId, replacement);
            }
            else
            {
                refresh.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
                var error = await refresh.Content.ReadFromJsonAsync<TokenResponse>();
                error.Should().NotBeNull();
                error!.ErrorCode.Should().BeOneOf(ResponseErrorCodes.RefreshTokenNotFound, ResponseErrorCodes.InvalidRefreshToken);
                (error.AccessToken is null && error.RefreshToken is null).Should().BeTrue();
            }
        }

        #region Helper Methods

        private UserService CreateUserService(ITokenService tokens)
        {
            return ActivatorUtilities.CreateInstance<UserService>(Factory.Services, tokens);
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

        private async Task MakeStaleAsync(RefreshTokenInfo stored)
        {
            var lifetime = Factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value.RefreshTokenExpirationTimeout;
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

        private async Task<TokenResponse> SignInAsync(string userName = AccountName)
        {
            using var login = await LoginAsync(AccountPassword, userName);
            return await ReadTokensAsync(login);
        }

        private static async Task<TokenResponse> ReadTokensAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<TokenResponse>();
            result.Should().NotBeNull();
            (result!.AccessToken?.Token).Should().NotBeNullOrWhiteSpace();
            (result.RefreshToken?.Token).Should().NotBeNullOrWhiteSpace();
            return result;
        }

        private async Task<RefreshTokenInfo> GetStoredTokenAsync(UserId userId)
        {
            var stored = await Tokens.FindByUserIdAsync(userId);
            stored.Should().NotBeNull();
            stored!.UserId.Should().Be(userId);
            ((await Users.GetByIdAsync(userId)).RefreshToken?.Id).Should().Be(stored.Id);
            return stored;
        }

        private Task<HttpResponseMessage> RefreshAsync(UserId userId, TokenResponse session)
        {
            return CommunicationApi.RefreshTokenAsync(Client, userId.Value, session.RefreshToken.Token);
        }

        private void Authorize(TokenResponse session)
        {
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                CommunicationApi.BearerScheme,
                session.AccessToken.Token
            );
        }

        private async Task AssertRevokedAsync(UserId userId, TokenResponse session)
        {
            ((await Users.GetByIdAsync(userId)).RefreshToken is null).Should().BeTrue();
            (await Tokens.FindByUserIdAsync(userId) is null).Should().BeTrue();
            using var replay = await RefreshAsync(userId, session);
            await AssertNotFoundAsync(replay);
        }

        private static async Task AssertNotFoundAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            await AssertErrorAsync(response, ResponseErrorCodes.RefreshTokenNotFound, ResponseErrorMessages.RefreshTokenNotFound);
        }

        private static async Task AssertInvalidTokenAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            await AssertErrorAsync(response, ResponseErrorCodes.InvalidRefreshToken, ResponseErrorMessages.InvalidRefreshToken);
        }

        private static async Task AssertErrorAsync(HttpResponseMessage response, string code, string message)
        {
            var error = await response.Content.ReadFromJsonAsync<TokenResponse>();
            error.Should().NotBeNull();
            error!.ErrorCode.Should().Be(code);
            error.ErrorMessage.Should().Be(message);
            (error.AccessToken is null).Should().BeTrue();
            (error.RefreshToken is null).Should().BeTrue();
        }

        #endregion
    }
}
