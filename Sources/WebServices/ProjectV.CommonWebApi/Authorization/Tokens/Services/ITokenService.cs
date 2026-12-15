using System;
using System.Threading.Tasks;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.CommonWebApi.Authorization.Tokens.Services
{
    // https://codingsonata.com/apply-jwt-access-tokens-and-refresh-tokens-in-asp-net-core-web-api-6/
    public interface ITokenService
    {
        Task<TokensHolder?> GenerateTokensAsync(UserId userId);

        Task<TokenResponse> RefreshTokensAsync(RefreshTokenRequest request);

        Task<ValidateRefreshTokenResponse> ValidateRefreshTokenAsync(RefreshTokenRequest refreshTokenRequest);

        /// <summary>
        /// Returns true only when this call removes a refresh token.
        /// </summary>
        Task<bool> DeleteRefreshTokenAsync(UserId userId);

        /// <summary>
        /// Ends only the named session. A repeat logout succeeds if the user still exists.
        /// </summary>
        Task<bool> EndSessionAsync(UserId userId, Guid sessionId);
    }
}
