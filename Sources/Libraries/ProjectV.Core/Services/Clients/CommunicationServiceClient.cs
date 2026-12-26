using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Acolyte.Basic.Disposal;
using Acolyte.Common;
using Microsoft.Extensions.Options;
using ProjectV.Configuration;
using ProjectV.Configuration.Options;
using ProjectV.Core.Authorization.Tokens.Caches;
using ProjectV.Core.Authorization.Tokens.Clients;
using ProjectV.Core.Net.Http;
using ProjectV.Logging;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.Core.Services.Clients
{
    public sealed class CommunicationServiceClient : ICommunicationServiceClient
    {
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<CommunicationServiceClient>();

        private readonly ProjectVServiceOptions _serviceOptions;
        private readonly UserServiceOptions _userServiceOptions;

        private readonly HttpClient _client;
        private readonly bool _continueOnCapturedContext;
        private readonly ITokenClient _tokenClient;
        private readonly ITokenCache _tokenCache;

        private string BaseAddress => _serviceOptions.RestApi.CommunicationServiceBaseAddress;
        private string RequestApiUrl => _serviceOptions.RestApi.CommunicationServiceRequestApiUrl;
        private string LoginApiUrl => _serviceOptions.RestApi.CommunicationServiceLoginApiUrl;
        private HttpClientOptions HcOptions => _serviceOptions.HttpClient;


        public CommunicationServiceClient(
           IHttpClientFactory httpClientFactory,
           ProjectVServiceOptions serviceOptions,
           UserServiceOptions userServiceOptions)
        {
            httpClientFactory.ThrowIfNull(nameof(httpClientFactory));
            _serviceOptions = serviceOptions.ThrowIfNull(nameof(serviceOptions));
            _userServiceOptions = userServiceOptions.ThrowIfNull(nameof(userServiceOptions));

            try
            {
                _client = httpClientFactory.CreateClientWithOptions(BaseAddress, HcOptions);
                _continueOnCapturedContext = false;

                _tokenClient = new TokenClient(
                    _client,
                    LoginApiUrl,
                    HcOptions.ShouldDisposeHttpClient,
                    _continueOnCapturedContext
                );

                _tokenCache = new TokenCache(_tokenClient, _continueOnCapturedContext);
            }
            catch (Exception)
            {
                _client.DisposeClient(HcOptions);
                _tokenClient.DisposeSafe();
                throw;
            }
        }

        public CommunicationServiceClient(
            IHttpClientFactory httpClientFactory,
            IOptions<ProjectVServiceOptions> serivceSettings,
            IOptions<UserServiceOptions> userServiceSettings)
            : this(
                httpClientFactory,
                serivceSettings.GetCheckedValue(),
                userServiceSettings.GetCheckedValue()
            )
        {
        }

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _client.DisposeClient(HcOptions);
            _tokenClient.Dispose();

            _disposed = true;
        }

        #endregion

        #region ICommunicationProxyClient Implementation

        public async Task<Result<TokenResponse, ErrorResponse>> LoginAsync(LoginRequest login,
            CancellationToken cancellationToken = default)
        {
            login.ThrowIfNull(nameof(login));

            return await _tokenClient.LoginAsync(login, cancellationToken)
                .ConfigureAwait(_continueOnCapturedContext);
        }

        public async Task<Result<ProcessingResponse, ErrorResponse>> StartJobAsync(
            StartJobParamsRequest jobParams, CancellationToken cancellationToken = default)
        {
            jobParams.ThrowIfNull(nameof(jobParams));

            try
            {
                return await SubmitJobAsync(jobParams, cancellationToken).ConfigureAwait(_continueOnCapturedContext);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException ||
                ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                _logger.Error(ex, "Failed to receive the job response.");
                return Result.Error(new ErrorResponse
                {
                    ErrorCode = ResponseErrorCodes.ProcessingRequestFailed,
                    ErrorMessage = ResponseErrorMessages.ProcessingRequestFailed,
                });
            }
        }

        #endregion

        private async Task<Result<ProcessingResponse, ErrorResponse>> SubmitJobAsync(
            StartJobParamsRequest jobParams, CancellationToken cancellationToken)
        {
            string? rejectedToken = null;
            for (int attempt = 0; ; ++attempt)
            {
                var login = await GetTokensToRefreshAuthorization(
                    forceRefresh: attempt > 0,
                    cancellationToken
                ).ConfigureAwait(_continueOnCapturedContext);
                if (!login.IsSuccess)
                {
                    return Result.Error(login.Error!);
                }

                var access = login.Ok?.AccessToken;
                if (string.IsNullOrWhiteSpace(access?.Token) || access.ExpiryDateUtc <= DateTime.UtcNow ||
                    access.Token == rejectedToken)
                {
                    _logger.Warn(ResponseErrorMessages.InvalidAuthorizationTokens);
                    return Result.Error(new ErrorResponse
                    {
                        ErrorCode = ResponseErrorCodes.AuthorizationTokensUnavailable,
                        ErrorMessage = ResponseErrorMessages.InvalidAuthorizationTokens,
                    });
                }

                using var request = new HttpRequestMessage(HttpMethod.Post, RequestApiUrl)
                    .WithoutAutomaticRetries()
                    .AsJson(jobParams);
                // A job has one attempt, so it can use the time that other requests share between retries.
                request.SetTimeout(HcOptions.TimeoutOnRequest);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access.Token);

                using var response = await _client.SendAsync(request, cancellationToken)
                    .ConfigureAwait(_continueOnCapturedContext);
                if (response.StatusCode != HttpStatusCode.Unauthorized || attempt >= HcOptions.RetryCountOnAuth)
                {
                    return await response.ReadContentAsAsync<ProcessingResponse>(
                        _logger,
                        _continueOnCapturedContext,
                        cancellationToken
                    ).ConfigureAwait(_continueOnCapturedContext);
                }

                rejectedToken = access.Token;
                _logger.Warn("The service rejected the access token. Logging in again.");
                await Task.Delay(HcOptions.RetryTimeoutOnAuth, cancellationToken).ConfigureAwait(_continueOnCapturedContext);
            }
        }

        private async Task<Result<TokenResponse, ErrorResponse>> GetTokensToRefreshAuthorization(
            bool forceRefresh, CancellationToken cancellationToken)
        {
            // TODO: add option to login for user and use user's access token.
            if (!_userServiceOptions.CanUseSystemUserToAuthenticate)
            {
                string message = ResponseErrorMessages.SystemUserAuthenticationDisabled;
                _logger.Warn(message);

                var response = new ErrorResponse
                {
                    Success = false,
                    ErrorCode = ResponseErrorCodes.SystemUserAuthenticationDisabled,
                    ErrorMessage = message
                };
                return Result.Error(response);
            }

            if (string.IsNullOrWhiteSpace(_userServiceOptions.SystemUserName) ||
                string.IsNullOrWhiteSpace(_userServiceOptions.SystemUserPassword))
            {
                string message = ResponseErrorMessages.MissingSystemUser;
                _logger.Warn(message);

                var response = new ErrorResponse
                {
                    Success = false,
                    ErrorCode = ResponseErrorCodes.AuthorizationTokensUnavailable,
                    ErrorMessage = message
                };
                return Result.Error(response);
            }

            _logger.Info("Creating system user login to get authorization tokens.");
            var login = new LoginRequest
            {
                UserName = _userServiceOptions.SystemUserName,
                Password = _userServiceOptions.SystemUserPassword
            };

            return await _tokenCache.GetTokensAsync(login, forceRefresh, cancellationToken)
                .ConfigureAwait(_continueOnCapturedContext);
        }
    }
}
