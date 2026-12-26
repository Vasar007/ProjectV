using System;
using AwesomeAssertions;
using ProjectV.CommunicationWebService.Tests.TestCases;
using ProjectV.Tests.Web;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests
{
    [Trait("Category", "Integration")]
    public sealed class StartupTests
    {
        public StartupTests()
        {
        }

        [Theory]
        [ClassData(typeof(WrongOptionCases))]
        public void Start_WrongOption_StopsWithTheNameOfTheOption(string section, string option, string value)
        {
            // Arrange.
            using var factory = CreateFactory();
            factory.Settings[$"{section}:{option}"] = value;
            var start = () => factory.CreateClient();

            // Act & Assert.
            start.Should().Throw<ArgumentException>().WithParameterName(option);
        }

        [Fact]
        public void Start_ValidOptions_StartsTheService()
        {
            // Arrange.
            using var factory = CreateFactory();
            var start = () => factory.CreateClient();

            // Act & Assert.
            start.Should().NotThrow();
        }

        [Fact]
        public void Start_SystemUserDisabled_AllowsEmptyCredentials()
        {
            // Arrange.
            using var factory = CreateFactory();
            factory.Settings["UserServiceOptions:ShouldCreateSystemUser"] = "false";
            factory.Settings["UserServiceOptions:CanUseSystemUserToAuthenticate"] = "false";
            factory.Settings["UserServiceOptions:SystemUserName"] = "";
            factory.Settings["UserServiceOptions:SystemUserPassword"] = "";
            var start = () => factory.CreateClient();

            // Act & Assert.
            start.Should().NotThrow();
        }

        #region Helper Methods

        private static TestWebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings =
                {
                    ["UserServiceOptions:ShouldCreateSystemUser"] = "true",
                    ["UserServiceOptions:SystemUserName"] = "system-user",
                    ["UserServiceOptions:SystemUserPassword"] = "sample-password",
                },
            };
        }

        #endregion
    }
}
