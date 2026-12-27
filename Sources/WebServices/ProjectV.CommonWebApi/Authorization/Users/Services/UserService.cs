using System;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Microsoft.Extensions.Options;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.CommonWebApi.Authorization.Tokens.Services;
using ProjectV.Configuration;
using ProjectV.Configuration.Options;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.CommonWebApi.Authorization.Users.Services
{
    public sealed class UserService : IUserService
    {
        // All gateway requests share this service. Keep hashing outside the lock.
        private readonly SemaphoreSlim _signupLock = new(1, 1);
        private readonly UserServiceOptions _userServiceOptions;
        private readonly ITokenService _tokenService;
        private readonly IPasswordManager _passwordManager;
        private readonly IUserInfoService _userInfoService;


        public UserService(
            IOptions<UserServiceOptions> userServiceOptions,
            ITokenService tokenService,
            IPasswordManager passwordManager,
            IUserInfoService userInfoService)
        {
            _userServiceOptions = userServiceOptions.GetCheckedValue();
            _tokenService = tokenService.ThrowIfNull(nameof(tokenService));
            _passwordManager = passwordManager.ThrowIfNull(nameof(passwordManager));
            _userInfoService = userInfoService.ThrowIfNull(nameof(userInfoService));

            // Create system user if needed.
            _ = FindOrCreateSystemUserAsync();
        }

        #region IUserService Implementation

        public async Task<SignupResponse> SignupAsync(SignupRequest signupRequest)
        {
            if (!_userServiceOptions.AllowSignup)
            {
                return new SignupResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.SignupDisabled,
                    ErrorCode = ResponseErrorCodes.SignupDisabled,
                };
            }

            UserInfo? existingUser = await _userInfoService.FindByUserNameAsync(
                UserName.Wrap(signupRequest.UserName)
            );

            if (existingUser is not null)
            {
                return CreateUserNameTakenResponse();
            }

            var password = Password.Wrap(signupRequest.Password);
            var confirmPassword = Password.Wrap(signupRequest.ConfirmPassword);

            if (password != confirmPassword)
            {
                return new SignupResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.PasswordMismatch,
                    ErrorCode = ResponseErrorCodes.PasswordMismatch,
                };
            }

            if (!_passwordManager.EnsurePasswordIsStrong(password))
            {
                return new SignupResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.WeakPassword,
                    ErrorCode = ResponseErrorCodes.WeakPassword,
                };
            }

            var userName = UserName.Wrap(signupRequest.UserName);
            UserInfo user = CreateUser(userName, password, signupRequest.Timestamp);

            int? addCounter = await AddUserWithFreeNameAsync(user);

            if (addCounter is null)
            {
                return CreateUserNameTakenResponse();
            }

            if (addCounter >= 0)
            {
                return new SignupResponse
                {
                    Success = true,
                    UserId = user.Id.Value,
                    UserName = user.UserName.Value
                };
            }

            return new SignupResponse
            {
                Success = false,
                ErrorMessage = ResponseErrorMessages.UserSaveFailed,
                ErrorCode = ResponseErrorCodes.UserSaveFailed,
            };
        }

        public async Task<TokenResponse> LoginAsync(LoginRequest loginRequest)
        {
            UserInfo? user = await _userInfoService.FindByUserNameAsync(
                UserName.Wrap(loginRequest.UserName)
            );

            if (user is null)
            {
                return new TokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.UserNameNotFound,
                    ErrorCode = ResponseErrorCodes.UserNameNotFound,
                };
            }

            var loginPassword = Password.Wrap(loginRequest.Password);
            var loginPasswordHash = _passwordManager.HashUsingPbkdf2(
                loginPassword, Convert.FromBase64String(user.PasswordSalt)
            );

            if (user.Password != loginPasswordHash)
            {
                return new TokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.InvalidPassword,
                    ErrorCode = ResponseErrorCodes.InvalidPassword,
                };
            }

            TokensHolder? token = await Task.Run(() => _tokenService.GenerateTokensAsync(user.Id));
            if (token is null)
            {
                return new TokenResponse
                {
                    Success = false,
                    ErrorMessage = ResponseErrorMessages.TokenGenerationFailed,
                    ErrorCode = ResponseErrorCodes.TokenGenerationFailed,
                };
            }

            return new TokenResponse
            {
                Success = true,
                AccessToken = token.AccessToken,
                RefreshToken = token.RefreshToken
            };
        }

        public async Task<LogoutResponse> LogoutAsync(UserId userId, Guid sessionId)
        {
            if (await _tokenService.EndSessionAsync(userId, sessionId))
            {
                return new LogoutResponse
                {
                    Success = true
                };
            }

            return new LogoutResponse
            {
                Success = false,
                ErrorMessage = ResponseErrorMessages.LogoutFailed,
                ErrorCode = ResponseErrorCodes.LogoutFailed,
            };
        }

        #endregion

        public async Task<UserInfo?> FindOrCreateSystemUserAsync()
        {
            if (!_userServiceOptions.ShouldCreateSystemUser)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(_userServiceOptions.SystemUserName) ||
                string.IsNullOrWhiteSpace(_userServiceOptions.SystemUserPassword))
            {
                throw new InvalidOperationException(
                    "Failed to create system user: no data specified."
                );
            }

            var systemUserName = UserName.Wrap(_userServiceOptions.SystemUserName);
            var systemUserPassword = Password.Wrap(_userServiceOptions.SystemUserPassword);

            UserInfo? systemUser = await _userInfoService.FindByUserNameAsync(systemUserName);
            if (systemUser is not null)
            {
                return systemUser;
            }

            UserInfo createdUser = CreateUser(systemUserName, systemUserPassword, DateTime.UtcNow);
            int addCounter = await _userInfoService.AddAsync(createdUser);

            if (addCounter >= 0)
            {
                return createdUser;
            }

            throw new InvalidOperationException("Failed to save system user.");
        }

        /// <summary>
        /// Adds the user, or returns <see langword="null" /> if another sign-up took the name first.
        /// </summary>
        private async Task<int?> AddUserWithFreeNameAsync(UserInfo user)
        {
            await _signupLock.WaitAsync();
            try
            {
                UserInfo? existingUser = await _userInfoService.FindByUserNameAsync(user.UserName);
                if (existingUser is not null)
                {
                    return null;
                }

                return await _userInfoService.AddAsync(user);
            }
            finally
            {
                _signupLock.Release();
            }
        }

        private static SignupResponse CreateUserNameTakenResponse()
        {
            return new SignupResponse
            {
                Success = false,
                ErrorMessage = ResponseErrorMessages.UserNameTaken,
                ErrorCode = ResponseErrorCodes.UserNameTaken,
            };
        }

        private UserInfo CreateUser(UserName userName, Password password, DateTime timestamp)
        {
            var salt = _passwordManager.GetSecureSalt();
            var passwordHash = _passwordManager.HashUsingPbkdf2(password, salt);

            return new UserInfo(
                id: UserId.Create(),
                userName: userName,
                password: passwordHash,
                passwordSalt: Convert.ToBase64String(salt),
                creationTimeUtc: timestamp.ToUniversalTime(),
                active: true, // You can save is false and send confirmation email to the user, then once the user confirms the email you can make it true.
                refreshToken: null
            );
        }
    }
}
