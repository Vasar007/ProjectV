using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectV.CommonWebApi.Authorization.Tokens.Services;
using ProjectV.CommonWebApi.Authorization.Users.Services;
using ProjectV.CommonWebApi.Controllers;
using ProjectV.CommonWebApi.Models.Extensions;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.CommunicationWebService.v1.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public sealed class UsersController : ProjectVApiControllerBase
    {
        private readonly IUserService _userService;
        private readonly ITokenService _tokenService;


        public UsersController(
            IUserService userService,
            ITokenService tokenService)
        {
            _userService = userService.ThrowIfNull(nameof(userService));
            _tokenService = tokenService.ThrowIfNull(nameof(tokenService));
        }

        [HttpPost]
        [Route("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login(LoginRequest loginRequest)
        {
            var validation = ModelState.ValidateModel();
            if (!validation.IsValid)
            {
                string? error = validation.Error;
                if (string.IsNullOrWhiteSpace(error))
                    error = ResponseErrorMessages.MissingLoginDetails;

                return BadRequest(new TokenResponse
                {
                    ErrorMessage = error,
                    ErrorCode = ResponseErrorCodes.MissingLoginDetails,
                });
            }

            var loginResponse = await _userService.LoginAsync(loginRequest);
            if (!loginResponse.Success)
            {
                return Unauthorized(loginResponse);
            }

            return Ok(loginResponse);
        }

        [HttpPost]
        [Route("refresh_token")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RefreshToken(RefreshTokenRequest refreshTokenRequest)
        {
            var validation = ModelState.ValidateModel();
            if (!validation.IsValid || !refreshTokenRequest.HasAnyUserInfo())
            {
                string? error = validation.Error;
                if (string.IsNullOrWhiteSpace(error))
                    error = ResponseErrorMessages.MissingRefreshTokenDetails;

                return BadRequest(new SignupResponse
                {
                    ErrorMessage = error,
                    ErrorCode = ResponseErrorCodes.MissingRefreshTokenDetails,
                });
            }

            var tokenResponse = await _tokenService.RefreshTokensAsync(refreshTokenRequest);
            if (!tokenResponse.Success)
            {
                return UnprocessableEntity(new ValidateRefreshTokenResponse
                {
                    ErrorCode = tokenResponse.ErrorCode,
                    ErrorMessage = tokenResponse.ErrorMessage,
                });
            }

            return Ok(new
            {
                tokenResponse.AccessToken,
                tokenResponse.RefreshToken
            });
        }

        [HttpPost]
        [Route("signup")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Signup(SignupRequest signupRequest)
        {
            var validation = ModelState.ValidateModel();
            if (!validation.IsValid)
            {
                string? error = validation.Error;
                if (string.IsNullOrWhiteSpace(error))
                    error = ResponseErrorMessages.MissingSignupDetails;

                return BadRequest(new SignupResponse
                {
                    ErrorMessage = error,
                    ErrorCode = ResponseErrorCodes.MissingSignupDetails,
                });
            }

            var signupResponse = await _userService.SignupAsync(signupRequest);
            if (!signupResponse.Success)
            {
                return UnprocessableEntity(signupResponse);
            }

            return Ok(signupResponse);
        }

        [HttpPost]
        [Authorize]
        [Route("logout")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Logout()
        {
            var userId = Uid;
            if (!userId.IsSpecified ||
                !Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sid)?.Value, out var sessionId) ||
                sessionId == Guid.Empty)
            {
                return Unauthorized();
            }

            var logout = await _userService.LogoutAsync(userId, sessionId);
            if (!logout.Success)
            {
                return UnprocessableEntity(logout);
            }

            return Ok();
        }
    }
}
