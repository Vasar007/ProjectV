using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommonWebApi.Models;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.CommunicationWebService.Tests.TestCases;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Jobs
{
    public sealed class JobRequestTests : JobScenarioBaseTest
    {
        private const string PrivateDetail = "private endpoint";
        private const string LoginUri = "https://gateway.test/login";
        private const string SubmissionUri = "https://gateway.test/api/v1/Requests";
        private const string ConfigurationUri = "https://configuration.test/configuration";
        private const string ProcessingUri = "https://processing.test/processing";

        private static readonly TimeSpan JobDuration = TimeSpan.FromMilliseconds(600);

        public JobRequestTests()
        {
        }

        #region StartJobAsync Tests

        [Fact]
        public async Task StartJobAsync_RejectedToken_SendsTheNewBearerToken()
        {
            // Arrange.
            Jobs.ReturnStatus(HttpStatusCode.Unauthorized);
            Jobs.ReturnJob(HttpStatusCode.OK, ServiceStatus.Ok);

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            result.IsSuccess.Should().BeTrue();
            (result.Ok?.Metadata.ResultStatus).Should().Be(ServiceStatus.Ok);
            Jobs.RequestUris.Should().Equal(LoginUri, SubmissionUri, LoginUri, SubmissionUri);
            Jobs.JobHeaders.Should().Equal($"Bearer {StubJobHandler.FirstToken}", $"Bearer {StubJobHandler.NewToken}");
        }

        [Fact]
        public async Task StartJobAsync_LoginAfterRejectionFails_ReturnsTheLoginErrorWithoutResubmitting()
        {
            // Arrange.
            Jobs.ReturnStatus(HttpStatusCode.Unauthorized);
            Jobs.RejectNextLogin(
                HttpStatusCode.Unauthorized,
                ResponseErrorCodes.InvalidPassword,
                ResponseErrorMessages.InvalidPassword
            );

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri, LoginUri]);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.InvalidPassword);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.InvalidPassword);
        }

        [Theory]
        [ClassData(typeof(UnusableTokenCases))]
        public async Task StartJobAsync_LoginReturnsNoUsableReplacement_DoesNotResubmit(string? token)
        {
            // Arrange.
            Jobs.ReturnStatus(HttpStatusCode.Unauthorized);
            Jobs.ReturnReplacementToken(HttpStatusCode.OK, token);

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri, LoginUri]);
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
            Jobs.ReturnError(status, ResponseErrorCodes.ProcessingRequestFailed, message);

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri]);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(message);
        }

        [Fact]
        public async Task StartJobAsync_JobLongerThanOneAttemptOfOtherRequests_ReturnsTheResult()
        {
            // Arrange.
            Jobs.ReturnJobAfter(JobDuration, HttpStatusCode.OK, ServiceStatus.Ok);

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            JobDuration.Should().BeGreaterThan(HttpOptions.HttpHandlerTimeout).And.BeLessThan(HttpOptions.TimeoutOnRequest);
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri]);
            result.IsSuccess.Should().BeTrue();
            (result.Ok?.Metadata.ResultStatus).Should().Be(ServiceStatus.Ok);
        }

        [Fact]
        public async Task StartJobAsync_Timeout_ReturnsAnErrorWithoutResubmitting()
        {
            // Arrange.
            Jobs.WaitForTimeout();

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            HttpOptions.TimeoutOnRequest.Should().Be(TimeSpan.FromSeconds(2));
            Jobs.CancellationObserved.Should().BeTrue();
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri]);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.ProcessingRequestFailed);
        }

        [Fact]
        public async Task StartJobAsync_LostResponse_ReturnsASafeErrorWithoutResubmitting()
        {
            // Arrange.
            Jobs.LoseResponse(PrivateDetail);

            // Act.
            var result = await JobClient.StartJobAsync(CreateJob());

            // Assert.
            using var scope = new AssertionScope();
            AssertSingleSubmission([LoginUri, SubmissionUri]);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            (result.Error?.ErrorMessage).Should().Be(ResponseErrorMessages.ProcessingRequestFailed).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task StartJobAsync_CallerCancelsDuringSubmission_PropagatesCancellation()
        {
            // Arrange.
            var cancellation = Jobs.CancelDuringSubmission();

            // Act.
            var act = () => JobClient.StartJobAsync(CreateJob(), cancellation);

            // Assert.
            await act.Should().ThrowAsync<OperationCanceledException>();
            cancellation.IsCancellationRequested.Should().BeTrue();
            Jobs.CancellationObserved.Should().BeTrue();
            AssertSingleSubmission([LoginUri, SubmissionUri]);
        }

        #endregion

        #region ProcessJobRequest Tests

        [Fact]
        public async Task ProcessJobRequest_ConfigurationUnavailable_StopsBeforeProcessing()
        {
            // Arrange.
            await SignInForJobAsync();
            Jobs.FailConfiguration(PrivateDetail);

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ConfigurationUri, ConfigurationUri, ConfigurationUri);
            var error = await AssertBadRequestAsync(response);
            error.ErrorCode.Should().Be(ResponseErrorCodes.ConfigurationRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.MissingConfiguration).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task ProcessJobRequest_JobLongerThanOneAttemptOfOtherRequests_ReturnsTheResult()
        {
            // Arrange.
            await SignInForJobAsync();
            Jobs.ReturnJobAfter(JobDuration, HttpStatusCode.OK, ServiceStatus.Ok);

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            JobDuration.Should().BeGreaterThan(HttpOptions.HttpHandlerTimeout).And.BeLessThan(HttpOptions.TimeoutOnRequest);
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ProcessingUri);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ProcessJobRequest_Timeout_DoesNotResubmitToProcessing()
        {
            // Arrange.
            await SignInForJobAsync();
            Jobs.WaitForTimeout();

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            HttpOptions.TimeoutOnRequest.Should().Be(TimeSpan.FromSeconds(2));
            Jobs.CancellationObserved.Should().BeTrue();
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ProcessingUri);
            var error = await AssertBadRequestAsync(response);
            error.ErrorCode.Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.ProcessingRequestFailed);
        }

        [Fact]
        public async Task ProcessJobRequest_NetworkFailure_DoesNotExposeTheException()
        {
            // Arrange.
            await SignInForJobAsync();
            Jobs.LoseResponse(PrivateDetail);

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ProcessingUri);
            var error = await AssertBadRequestAsync(response);
            error.ErrorCode.Should().Be(ResponseErrorCodes.ProcessingRequestFailed);
            error.ErrorMessage.Should().Be(ResponseErrorMessages.ProcessingRequestFailed).And.NotContain(PrivateDetail);
        }

        [Fact]
        public async Task ProcessJobRequest_ServerError_PreservesTheMiddlewareMessage()
        {
            // Arrange.
            await SignInForJobAsync();
            const HttpStatusCode status = HttpStatusCode.InternalServerError;
            var message = RestApiStrings.InternalErrorMessage;
            Jobs.ReturnMiddlewareError(status, message);

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ProcessingUri);
            var error = await AssertBadRequestAsync(response);
            error.ErrorCode.Should().Be(((int) status).ToString());
            error.ErrorMessage.Should().Be(message);
        }

        [Fact]
        public async Task ProcessJobRequest_FailedJob_PreservesTheProcessingStatus()
        {
            // Arrange.
            await SignInForJobAsync();
            const ServiceStatus status = ServiceStatus.OutputUnsaved;
            Jobs.ReturnJob(HttpStatusCode.BadRequest, status);

            // Act.
            using var response = await Client.PostAsJsonAsync(CommunicationApi.RequestsPath, CreateJob());

            // Assert.
            Jobs.RequestUris.Should().Equal(ConfigurationUri, ProcessingUri);
            var error = await AssertBadRequestAsync(response);
            error.ErrorCode.Should().Be(status.ToString());
            error.ErrorMessage.Should().Contain(status.ToString());
        }

        #endregion

        #region Helper Methods

        private void AssertSingleSubmission(string[] expectedUris)
        {
            Jobs.RequestUris.Should().Equal(expectedUris);
            Jobs.JobHeaders.Should().Equal($"Bearer {StubJobHandler.FirstToken}");
        }

        private static async Task<ErrorResponse> AssertBadRequestAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var body = await response.Content.ReadAsStringAsync();
            body.Should().NotContain(PrivateDetail);
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            error.Should().NotBeNull();
            return error!;
        }

        #endregion
    }
}
