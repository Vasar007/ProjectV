using System;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.CommonWebApi.Authorization.Tokens.Generators;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.CommonWebApi.Authorization.Tokens.Services
{
    public sealed class TokenService : ITokenService, IDisposable
    {
        // All gateway requests share this service. Keep hashing outside the lock.
        private readonly SemaphoreSlim _sessionLock = new(1, 1);
        private readonly ITokenGenerator _tokenGenerator;
        private readonly IPasswordManager _passwordManager;
        private readonly IUserInfoService _userInfoService;
        private readonly IRefreshTokenInfoService _refreshTokenInfoService;


        public TokenService(
            ITokenGenerator tokenGenerator,
            IPasswordManager passwordManager,
            IUserInfoService userInfoService,
            IRefreshTokenInfoService refreshTokenInfoService)
        {
            _tokenGenerator = tokenGenerator.ThrowIfNull(nameof(tokenGenerator));
            _passwordManager = passwordManager.ThrowIfNull(nameof(passwordManager));
            _userInfoService = userInfoService.ThrowIfNull(nameof(userInfoService));
            _refreshTokenInfoService = refreshTokenInfoService.ThrowIfNull(nameof(refreshTokenInfoService));
        }

        #region ITokenService Implementation

        public Task<TokensHolder?> GenerateTokensAsync(UserId userId)
        {
            return GenerateTokensAsync(userId, expected: null);
        }

        public async Task<TokenResponse> RefreshTokensAsync(RefreshTokenRequest request)
        {
            var current = await FindTokenAsync(request);
            var validation = ValidateRefreshToken(request, current);
            if (!validation.Success)
            {
                return new TokenResponse
                {
                    ErrorCode = validation.ErrorCode,
                    ErrorMessage = validation.ErrorMessage,
                };
            }

            var tokens = await GenerateTokensAsync(validation.ConvertedUserId, current);
            if (tokens is null)
            {
                return new TokenResponse
                {
                    ErrorCode = ResponseErrorCodes.InvalidRefreshToken,
                    ErrorMessage = ResponseErrorMessages.InvalidRefreshToken,
                };
            }

            return new TokenResponse
            {
                Success = true,
                AccessToken = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken,
            };
        }

        public Task<bool> DeleteRefreshTokenAsync(UserId userId)
        {
            return DeleteRefreshTokenAsync(userId, sessionId: null);
        }

        public Task<bool> EndSessionAsync(UserId userId, Guid sessionId)
        {
            return DeleteRefreshTokenAsync(userId, sessionId);
        }

        public async Task<ValidateRefreshTokenResponse> ValidateRefreshTokenAsync(
            RefreshTokenRequest refreshTokenRequest)
        {
            var current = await FindTokenAsync(refreshTokenRequest);
            return ValidateRefreshToken(refreshTokenRequest, current);
        }

        #endregion

        public void Dispose()
        {
            _sessionLock.Dispose();
        }

        private async Task<TokensHolder?> GenerateTokensAsync(UserId userId, RefreshTokenInfo? expected)
        {
            var utcNow = DateTime.UtcNow;

            var sessionId = expected?.SessionId ?? Guid.NewGuid();
            var accessToken = await _tokenGenerator.GenerateAccessTokenAsync(userId, sessionId, utcNow);
            var refreshToken = await _tokenGenerator.GenerateRefreshTokenAsync(utcNow);

            var salt = _passwordManager.GetSecureSalt();
            var password = Password.Wrap(refreshToken.Token);

            var refreshTokenHashed = _passwordManager.HashUsingPbkdf2(password, salt);

            var refreshTokenInfo = new RefreshTokenInfo(
                id: RefreshTokenId.Create(),
                userId: userId,
                tokenHash: refreshTokenHashed,
                tokenSalt: Convert.ToBase64String(salt),
                creationTimeUtc: utcNow,
                expiryDateUtc: refreshToken.ExpiryDateUtc
            )
            {
                SessionId = sessionId,
            };

            await _sessionLock.WaitAsync();
            try
            {
                if (await _userInfoService.FindByIdAsync(userId) is null)
                {
                    return null;
                }

                // Only replace the session that passed validation.
                var current = await _refreshTokenInfoService.FindByUserIdAsync(userId);
                if (expected is not null &&
                    (current?.Id != expected.Id || current.ExpiryDateUtc <= DateTime.UtcNow))
                {
                    return null;
                }

                if (current is not null && !await RemoveTokenAsync(current, allowEviction: expected is null))
                {
                    return null;
                }

                return await _refreshTokenInfoService.AddAsync(refreshTokenInfo) > 0
                    ? new TokensHolder(accessToken, refreshToken)
                    : null;
            }
            finally
            {
                _sessionLock.Release();
            }
        }

        private async Task<bool> DeleteRefreshTokenAsync(UserId userId, Guid? sessionId)
        {
            await _sessionLock.WaitAsync();
            try
            {
                var current = await _refreshTokenInfoService.FindByUserIdAsync(userId);
                if (current is null)
                {
                    return sessionId.HasValue && await _userInfoService.FindByIdAsync(userId) is not null;
                }

                // A logout retry from an earlier login must leave the new session intact.
                if (sessionId.HasValue && current.SessionId != sessionId.Value)
                {
                    return true;
                }

                return await RemoveTokenAsync(current, allowEviction: sessionId.HasValue);
            }
            finally
            {
                _sessionLock.Release();
            }
        }

        private async Task<bool> RemoveTokenAsync(RefreshTokenInfo current, bool allowEviction)
        {
            int deleted = await _refreshTokenInfoService.DeleteAsync(current.Id);
            if (deleted != 0 || !allowEviction)
            {
                return deleted > 0;
            }

            // The time-based store can evict the token between lookup and deletion.
            return await _refreshTokenInfoService.FindByIdAsync(current.Id) is null &&
                await _refreshTokenInfoService.FindByUserIdAsync(current.UserId) is null &&
                await _userInfoService.FindByIdAsync(current.UserId) is not null;
        }

        private async Task<RefreshTokenInfo?> FindTokenAsync(RefreshTokenRequest request)
        {
            request.ThrowIfNull(nameof(request));
            if (!request.HasAnyUserInfo())
            {
                return null;
            }

            var id = request.UserId.GetValueOrDefault();
            var user = id != Guid.Empty
                ? await _userInfoService.FindByIdAsync(UserId.Wrap(id))
                : await _userInfoService.FindByUserNameAsync(UserName.Wrap(request.UserName!));
            if (user is null ||
                (!string.IsNullOrWhiteSpace(request.UserName) && user.UserName != UserName.Wrap(request.UserName)))
            {
                return null;
            }

            await _sessionLock.WaitAsync();
            try
            {
                return await _refreshTokenInfoService.FindByUserIdAsync(user.Id);
            }
            finally
            {
                _sessionLock.Release();
            }
        }

        private ValidateRefreshTokenResponse ValidateRefreshToken(
            RefreshTokenRequest refreshTokenRequest, RefreshTokenInfo? refreshToken)
        {
            if (refreshToken is null)
            {
                return new ValidateRefreshTokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.RefreshTokenNotFound,
                    ErrorCode = ResponseErrorCodes.RefreshTokenNotFound,
                };
            }

            if (string.IsNullOrWhiteSpace(refreshTokenRequest.RefreshToken) ||
                !MatchesToken(refreshTokenRequest.RefreshToken, refreshToken))
            {
                return new ValidateRefreshTokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.InvalidRefreshToken,
                    ErrorCode = ResponseErrorCodes.InvalidRefreshToken,
                };
            }

            if (refreshToken.ExpiryDateUtc <= DateTime.UtcNow)
            {
                return new ValidateRefreshTokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.RefreshTokenExpired,
                    ErrorCode = ResponseErrorCodes.RefreshTokenExpired,
                };
            }

            return new ValidateRefreshTokenResponse
            {
                Success = true,
                UserId = refreshToken.UserId.Value
            };
        }

        private bool MatchesToken(string token, RefreshTokenInfo stored)
        {
            var hash = _passwordManager.HashUsingPbkdf2(Password.Wrap(token), Convert.FromBase64String(stored.TokenSalt));
            return stored.TokenHash == hash;
        }
    }
}
