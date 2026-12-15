using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class RefreshSessionTests : RefreshSessionScenarioBaseTest
    {
        public RefreshSessionTests()
        {
        }

        [Fact]
        public async Task Login_RegisteredUser_StoresAndReturnsBothConfiguredLifetimes()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var options = Lifetimes;

            // Act.
            using var response = await LoginAsync(AccountPassword);

            // Assert.
            var login = await ReadTokensAsync(response);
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
            using var response = await LoginAsync(AccountPassword);

            // Assert.
            var second = await ReadTokensAsync(response);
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
            using var tokens = CreateTokenServiceWithEviction();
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
            using var tokens = CreateTokenServiceWithFailedDelete();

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
            using var tokens = CreateTokenServiceWithEviction();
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
            Authorize(current.AccessToken.Token);
            using var logout = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertNoStoredSessionAsync(userId);
            using var logoutReplay = await RefreshAsync(userId, current);
            await AssertNotFoundAsync(logoutReplay);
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
            Authorize(login.AccessToken.Token);

            // Act.
            using var response = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await Tokens.FindByIdAsync(original.Id) is null).Should().BeTrue();
            await AssertNoStoredSessionAsync(userId);
            using var replay = await RefreshAsync(userId, login);
            await AssertNotFoundAsync(replay);
        }

        [Fact]
        public async Task Logout_RetryAfterAnotherLogin_KeepsTheNewSession()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var first = await SignInAsync();
            Authorize(first.AccessToken.Token);
            using var logout = await CommunicationApi.LogoutAsync(Client);
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            Authorize(null);
            var second = await SignInAsync();
            Authorize(first.AccessToken.Token);

            // Act.
            using var retry = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            retry.StatusCode.Should().Be(HttpStatusCode.OK);
            Authorize(null);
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
            Authorize(login.AccessToken.Token);

            // Act.
            using var logout = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertNoStoredSessionAsync(userId);
            using var replacementReplay = await RefreshAsync(userId, replacement);
            await AssertNotFoundAsync(replacementReplay);
        }

        [Fact]
        public async Task Logout_StoreEvictsTokenDuringDelete_SucceedsAndClearsTheLink()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            var sessionId = (await GetStoredTokenAsync(userId)).SessionId;
            using var tokens = CreateTokenServiceWithEviction();
            var users = CreateUserService(tokens);

            // Act.
            var result = await users.LogoutAsync(userId, sessionId);

            // Assert.
            result.Success.Should().BeTrue();
            await AssertNoStoredSessionAsync(userId);
            using var replay = await RefreshAsync(userId, login);
            await AssertNotFoundAsync(replay);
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
            Authorize(login.AccessToken.Token);

            // Act.
            using var logout = await CommunicationApi.LogoutAsync(Client);
            using var repeated = await CommunicationApi.LogoutAsync(Client);

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            repeated.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertNoStoredSessionAsync(userId);
            using var replay = await RefreshAsync(userId, login);
            await AssertNotFoundAsync(replay);
            (await GetStoredTokenAsync(otherId)).Id.Should().Be(otherToken.Id);
            Authorize(null);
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
            var service = TokenService;

            // Act.
            var deleted = await service.DeleteRefreshTokenAsync(userId);
            var repeated = await service.DeleteRefreshTokenAsync(userId);

            // Assert.
            deleted.Should().BeTrue();
            repeated.Should().BeFalse();
            await AssertNoStoredSessionAsync(userId);
            using var replay = await RefreshAsync(userId, login);
            await AssertNotFoundAsync(replay);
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
            Authorize(login.AccessToken.Token);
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
            await ExpireAsync(stored);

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
            var responses = await AwaitResponsesAsync(RefreshAsync(userId, login), RefreshAsync(userId, login));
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
            using var first = CreateRequestScope();
            using var second = CreateRequestScope();

            // Act.
            var firstService = ResolveTokenService(first);
            var secondService = ResolveTokenService(second);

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
            var timeout = TimeSpan.FromSeconds(10);
            using var tokens = PauseTokenDeletion(timeout, out var deletion);
            var users = CreateUserService(tokens);

            // Act.
            var refresh = tokens.RefreshTokensAsync(request);
            Task<LogoutResponse> logout;
            bool logoutWaited;
            using (deletion)
            {
                await deletion.Started.WaitAsync(timeout);
                logout = users.LogoutAsync(userId, sessionId);
                logoutWaited = !logout.IsCompleted;
            }

            await Task.WhenAll(refresh, logout).WaitAsync(timeout);
            var replacement = await refresh;
            var result = await logout;

            // Assert.
            logoutWaited.Should().BeTrue();
            replacement.Success.Should().BeTrue();
            result.Success.Should().BeTrue();
            await AssertNoStoredSessionAsync(userId);
            using var replacementReplay = await RefreshAsync(userId, replacement);
            await AssertNotFoundAsync(replacementReplay);
        }

        [Fact]
        public async Task Logout_ConcurrentRefresh_LeavesNoSessionToReplay()
        {
            // Arrange.
            var userId = await RegisterUserAsync();
            var login = await SignInAsync();
            Authorize(login.AccessToken.Token);

            // Act.
            var responses = await AwaitResponsesAsync(RefreshAsync(userId, login), CommunicationApi.LogoutAsync(Client));
            using var refresh = responses[0];
            using var logout = responses[1];

            // Assert.
            logout.StatusCode.Should().Be(HttpStatusCode.OK);
            await AssertNoStoredSessionAsync(userId);
            using var replay = await RefreshAsync(userId, login);
            await AssertNotFoundAsync(replay);
            if (refresh.IsSuccessStatusCode)
            {
                var replacement = await ReadTokensAsync(refresh);
                await AssertNoStoredSessionAsync(userId);
                using var replacementReplay = await RefreshAsync(userId, replacement);
                await AssertNotFoundAsync(replacementReplay);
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

        private async Task AssertNoStoredSessionAsync(UserId userId)
        {
            ((await Users.GetByIdAsync(userId)).RefreshToken is null).Should().BeTrue();
            (await Tokens.FindByUserIdAsync(userId) is null).Should().BeTrue();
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
