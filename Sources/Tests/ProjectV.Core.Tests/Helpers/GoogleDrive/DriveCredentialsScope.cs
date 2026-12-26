using System;
using System.IO;

namespace ProjectV.Core.Tests.Helpers.GoogleDrive
{
    internal sealed class DriveCredentialsScope : IDisposable
    {
        private const string CredentialsName = "credentials.json";
        private const string BaseDirectoryKey = "APP_CONTEXT_BASE_DIRECTORY";
        private readonly object? _previousBase = AppContext.GetData(BaseDirectoryKey);
        private readonly string _previousFolder = Directory.GetCurrentDirectory();
        private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory();

        public string ApplicationFile => Path.Combine(_folder.FullName, "app", CredentialsName);

        private string WorkingFile => Path.Combine(_folder.FullName, CredentialsName);


        public DriveCredentialsScope()
        {
            try
            {
                // ProjectV.Core copies its own settings to the test output. Keep both paths in this scope.
                string app = _folder.CreateSubdirectory("app").FullName + Path.DirectorySeparatorChar;
                AppContext.SetData(BaseDirectoryKey, app);
                if (AppContext.BaseDirectory != app)
                {
                    throw new InvalidOperationException("The test requires an isolated application folder.");
                }

                File.WriteAllText(WorkingFile, "{}");
                Directory.SetCurrentDirectory(_folder.FullName);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void RemoveWorkingFile()
        {
            File.Delete(WorkingFile);
        }

        public void Dispose()
        {
            AppContext.SetData(BaseDirectoryKey, _previousBase);
            Directory.SetCurrentDirectory(_previousFolder);
            _folder.Delete(recursive: true);
        }
    }
}
