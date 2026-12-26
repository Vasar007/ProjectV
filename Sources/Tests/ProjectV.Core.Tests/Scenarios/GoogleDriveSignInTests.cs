using System;
using System.IO;
using System.Xml.Linq;
using AwesomeAssertions;
using ProjectV.Building.Service;
using ProjectV.Core.Tests.Helpers.GoogleDrive;
using Xunit;

namespace ProjectV.Core.Tests.Scenarios
{
    [CollectionDefinition(nameof(GoogleDriveSignInTests), DisableParallelization = true)]
    public sealed class CurrentFolderCollection
    {
        public CurrentFolderCollection()
        {
        }
    }

    [Collection(nameof(GoogleDriveSignInTests))]
    [Trait("Category", "Integration")]
    public sealed class GoogleDriveSignInTests
    {
        private static readonly XElement DriveInput = new(
            "GoogleDrive",
            new XAttribute("FileReaderGoogleDrive", "Simple")
        );

        public GoogleDriveSignInTests()
        {
        }

        #region CreateInputter Tests

        [Fact]
        public void CreateInputter_AfterInvalidSettings_ChecksTheApplicationFolderOnRetry()
        {
            // Arrange.
            using var credentials = new DriveCredentialsScope();
            var builder = new ServiceBuilderForXmlConfig();
            Action create = () => builder.CreateInputter(DriveInput);
            create.Should().ThrowExactly<InvalidOperationException>();
            credentials.RemoveWorkingFile();

            // Act & Assert.
            create.Should().ThrowExactly<FileNotFoundException>()
                .Which.FileName.Should().Be(credentials.ApplicationFile);
        }

        #endregion
    }
}
