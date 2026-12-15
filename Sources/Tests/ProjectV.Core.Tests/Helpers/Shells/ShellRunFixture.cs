using System;
using ProjectV.Appraisers;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Core.Tests.Helpers.Communication;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Stubs.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Crawlers;
using ProjectV.Core.Tests.Helpers.Stubs.Outputters;
using ProjectV.IO.Input.WebService;
using ProjectV.Models.Data;

namespace ProjectV.Core.Tests.Helpers.Shells
{
    internal sealed class ShellRunFixture : IDisposable
    {
        private readonly MessageHandlerScope _messages;

        public Shell Shell { get; }
        public InputTransmitter Input { get; }
        public StubMovieCrawler Crawler { get; }
        public StubOutputter Output { get; }

        public ShellRunFixture(string query, TmdbMovieInfo movie, bool accept)
            : this(query, () => movie, accept)
        {
        }

        public ShellRunFixture(string query, Exception failure)
            : this(query, () => throw failure, accept: true)
        {
        }

        private ShellRunFixture(string query, Func<TmdbMovieInfo> search, bool accept)
        {
            Input = new InputTransmitter([query]);
            Crawler = new StubMovieCrawler(search);
            Output = new StubOutputter(accept);
            Shell = CreateShell();
            try
            {
                _messages = new MessageHandlerScope(new StubMessageHandler());
                Shell.CrawlersManager.Add(Crawler);
                Shell.InputManager.Add(Input);
                Shell.AppraisersManager.Add(new Appraiser<TmdbMovieInfo>(new TmdbCommonAppraisal()));
                Shell.OutputManager.Add(Output);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (_messages)
            {
                Shell.Dispose();
            }
        }

        private static Shell CreateShell()
        {
            return ShellDataGenerator.Instance.CreateShell();
        }
    }
}
