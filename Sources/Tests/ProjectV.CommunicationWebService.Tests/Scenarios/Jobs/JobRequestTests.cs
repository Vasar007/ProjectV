using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ProjectV.CommonWebApi.Models;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.CommunicationWebService.Tests.TestCases;
using ProjectV.Configuration.Options;
using ProjectV.Core.Services.Clients;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
using ProjectV.Tests.Web;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Jobs
{
    public sealed class JobRequestTests : ScenarioBaseTest
    {
        private const string ClientName = "job-tests";
        private const string HttpOptions = "ProjectVServiceOptions:HttpClient:";
        private const string Api = "ProjectVServiceOptions:RestApi:";
        private const string PrivateDetail = "private endpoint";
        private readonly StubJobHandler _handler = new();

        public JobRequestTests()
            : base(allowSignup: true)
        {
        }

        #region StartJobAsync Tests

        [Fact]
        public async Task StartJobAsync_RejectedToken_SendsTheNewBearerToken()
        {
            // Arrange.
            _handler.RespondAsync = _ => _handler.JobHeaders.Count == 1
                ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))
                : RespondAsync(HttpStatusCode.OK, new { Metadata = new { ResultStatus = "Ok" } });
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            result.IsSuccess.Should().BeTrue();
            (result.Ok?.Metadata.ResultStatus).Should().Be(ServiceStatus.Ok);
            _handler.Logins.Should().Be(2);
            _handler.JobPaths.Should().Equal(CommunicationApi.RequestsPath, CommunicationApi.RequestsPath);
            _handler.JobHeaders.Should().Equal($"Bearer {StubJobHandler.FirstToken}", $"Bearer {StubJobHandler.NewToken}");
        }

        [Fact]
        public async Task StartJobAsync_LoginAfterRejectionFails_ReturnsTheLoginErrorWithoutResubmitting()
        {
            // Arrange.
            _handler.RespondAsync = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            _handler.LoginAgainAsync = () => RespondAsync(HttpStatusCode.Unauthorized, new
            {
                ErrorCode = ResponseErrorCodes.InvalidPassword,
                ErrorMessage = ResponseErrorMessages.InvalidPassword,
            });
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission(expectedLogins: 2);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.InvalidPassword);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.InvalidPassword);
        }

        [Theory]
        [ClassData(typeof(UnusableTokenCases))]
        public async Task StartJobAsync_LoginReturnsNoUsableReplacement_DoesNotResubmit(string? token)
        {
            // Arrange.
            _handler.RespondAsync = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            _handler.LoginAgainAsync = () => RespondAsync(HttpStatusCode.OK, new
            {
                AccessToken = token is null ? null : new { Token = token, ExpiryDateUtc = DateTime.UtcNow.AddHours(1) },
            });
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission(expectedLogins: 2);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.AuthorizationTokensUnavailable);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.InvalidAuthorizationTokens);
        }

        [Theory]
        [ClassData(typeof(TransientStatusCases))]
        public async Task StartJobAsync_TransientResponse_ReturnsTheFirstError(HttpStatusCode status)
        {
            // Arrange.
            const string message = "Job result unavailable.";
            _handler.RespondAsync = _ => RespondAsync(status, new
            {
                ErrorCode = ResponseErrorCodes.ProcessingRequestFailed,
                ErrorMessage = message,
            });
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission();
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(message);
        }

        [Fact]
        public async Task StartJobAsync_Timeout_ReturnsAnErrorWithoutResubmitting()
        {
            // Arrange.
            _handler.RespondAsync = WaitForTimeoutAsync;
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission();
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.ProcessingRequestFailed);
        }

        [Fact]
        public async Task StartJobAsync_LostResponse_ReturnsASafeErrorWithoutResubmitting()
        {
            // Arrange.
            _handler.RespondAsync = _ => throw new HttpRequestException(PrivateDetail);
            using var client = CreateClient();

            // Act.
            var result = await client.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission();
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.ProcessingRequestFailed).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task StartJobAsync_CallerCancelsDuringSubmission_PropagatesCancellation()
        {
            // Arrange.
            using var source = new CancellationTokenSource();
            _handler.RespondAsync = token =>
            {
                source.Cancel();
                return Task.FromCanceled<HttpResponseMessage>(token);
            };
            using var client = CreateClient();

            // Act.
            var act = () => client.StartJobAsync(CreateJob(), source.Token);

            // Assert.
            await act.Should().ThrowAsync<OperationCanceledException>();
            AssertSingleSubmission();
        }

        #endregion

        #region ProcessJobRequest Tests

        [Fact]
        public async Task ProcessJobRequest_ConfigurationUnavailable_StopsBeforeProcessing()
        {
            // Arrange.
            var options = Factory.Services.GetRequiredService<IOptions<ProjectVServiceOptions>>().Value;
            _handler.ConfigureAsync = () => throw new HttpRequestException(PrivateDetail);

            // Act.
            var error = await SubmitJobAsync(expectProcessing: false);

            // Assert.
            _handler.ConfigurationRequests.Should().Be(1 + options.HttpClient.RetryCountOnFailed);
            error.ErrorCode.Should().Be(ResponseErrorCodes.ConfigurationRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.MissingConfiguration).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task ProcessJobRequest_Timeout_DoesNotResubmitToProcessing()
        {
            // Arrange.
            _handler.RespondAsync = WaitForTimeoutAsync;

            // Act.
            var error = await SubmitJobAsync();

            // Assert.
            error.ErrorCode.Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.ProcessingRequestFailed);
        }

        [Fact]
        public async Task ProcessJobRequest_NetworkFailure_DoesNotExposeTheException()
        {
            // Arrange.
            _handler.RespondAsync = _ => throw new HttpRequestException(PrivateDetail);

            // Act.
            var error = await SubmitJobAsync();

            // Assert.
            error.ErrorCode.Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.ProcessingRequestFailed).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task ProcessJobRequest_ServerError_PreservesTheMiddlewareMessage()
        {
            // Arrange.
            const HttpStatusCode status = HttpStatusCode.InternalServerError;
            var details = new ErrorDetails((int) status, RestApiStrings.InternalErrorMessage);
            _handler.RespondAsync = _ => RespondAsync(status, details);

            // Act.
            var error = await SubmitJobAsync();

            // Assert.
            error.ErrorCode.Should().Be(((int) status).ToString());
            error.ErrorMessage.Should().Be(details.Message);
        }

        [Fact]
        public async Task ProcessJobRequest_FailedJob_PreservesTheProcessingStatus()
        {
            // Arrange.
            const string status = nameof(ServiceStatus.OutputUnsaved);
            _handler.RespondAsync = _ => RespondAsync(HttpStatusCode.BadRequest, new { Metadata = new { ResultStatus = status } });

            // Act.
            var error = await SubmitJobAsync();

            // Assert.
            error.ErrorCode.Should().Be(status);
            error.ErrorMessage.Should().Contain(status);
        }

        #endregion

        #region Helper Methods

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings =
                {
                    ["UserServiceOptions:AllowSignup"] = "true",
                    [HttpOptions + "HttpClientDefaultName"] = ClientName,
                    [HttpOptions + "RetryTimeoutOnFailed"] = "00:00:00",
                    [HttpOptions + "RetryTimeoutOnAuth"] = "00:00:00",
                    [HttpOptions + "HttpHandlerTimeout"] = "00:00:00.200",
                    [Api + "CommunicationServiceLoginApiUrl"] = StubJobHandler.LoginPath,
                    [Api + "CommunicationServiceRequestApiUrl"] = CommunicationApi.RequestsPath,
                    [Api + "ConfigurationServiceApiUrl"] = StubJobHandler.ConfigurationPath,
                    [Api + "ProcessingServiceApiUrl"] = StubJobHandler.ProcessingPath,
                },
                ConfigureServices = services =>
                    services.AddHttpClient(ClientName).ConfigurePrimaryHttpMessageHandler(() => _handler),
            };
        }

        private CommunicationServiceClient CreateClient()
        {
            var factory = Factory.Services.GetRequiredService<IHttpClientFactory>();
            var options = Factory.Services.GetRequiredService<IOptions<ProjectVServiceOptions>>().Value;
            var user = new UserServiceOptions
            {
                CanUseSystemUserToAuthenticate = true,
                SystemUserName = AccountName,
                SystemUserPassword = AccountPassword,
            };
            return new CommunicationServiceClient(factory, options, user);
        }

        private static StartJobParamsRequest CreateJob()
        {
            return new StartJobParamsRequest
            {
                ThingNames = ["First", "Second"],
                Requirements = new ConfigRequirements([], ["Tmdb"], [], []),
            };
        }

        private void AssertSingleSubmission(int expectedLogins = 1)
        {
            _handler.Logins.Should().Be(expectedLogins);
            _handler.JobPaths.Should().Equal(CommunicationApi.RequestsPath);
            _handler.JobHeaders.Should().Equal($"Bearer {StubJobHandler.FirstToken}");
        }

        private async Task<ErrorResponse> SubmitJobAsync(bool expectProcessing = true)
        {
            await RegisterUserAsync();
            using var login = await LoginAsync(AccountPassword);
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            string token = tokens!.AccessToken.Token;
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(CommunicationApi.BearerScheme, token);
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());
            if (expectProcessing)
            {
                _handler.JobPaths.Should().Equal(StubJobHandler.ProcessingPath);
            }
            else
            {
                _handler.JobPaths.Should().BeEmpty();
            }

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var body = await response.Content.ReadAsStringAsync();
            body.Should().NotContain(PrivateDetail);
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            error.Should().NotBeNull();
            return error!;
        }

        private static Task<HttpResponseMessage> RespondAsync(HttpStatusCode status, object body)
        {
            return Task.FromResult(new HttpResponseMessage(status) { Content = JsonContent.Create(body) });
        }

        private static async Task<HttpResponseMessage> WaitForTimeoutAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException();
        }

        #endregion
    }
}
