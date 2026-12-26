using System;
using ProjectV.Appraisers;
using ProjectV.Core.Tests.Helpers.Stubs.Crawlers;
using ProjectV.Core.Tests.Helpers.Stubs.ShellBuilders;
using ProjectV.Crawlers;
using ProjectV.IO.Input;
using ProjectV.IO.Output;
using ProjectV.Models.Data;

namespace ProjectV.Core.Tests.Helpers.Generators.Shells
{
    internal sealed class ShellDataGenerator
    {
        public const string DefaultInputName = "input";
        public const string DefaultOutputName = "output";

        public static ShellDataGenerator Instance { get; } = new();

        private ShellDataGenerator()
        {
        }

        public Shell CreateShell()
        {
            return CreateShell(
                CreateInputManager(), CreateCrawlersManager(), CreateAppraisersManager(), CreateOutputManager()
            );
        }

        public Shell CreateShell(
            InputManager input,
            CrawlersManager crawlers,
            AppraisersManager appraisers,
            OutputManager output)
        {
            return new Shell(input, crawlers, appraisers, output, boundedCapacity: 1);
        }

        public InputManager CreateInputManager()
        {
            return new InputManager(DefaultInputName);
        }

        public StubShellBuilder CreateBuilder()
        {
            return new StubShellBuilder(CreateShell());
        }

        public StubCrawler CreateCrawler()
        {
            return new StubCrawler();
        }

        public CrawlersManager CreateCrawlersManager()
        {
            return new CrawlersManager(outputResults: true);
        }

        public AppraisersManager CreateAppraisersManager()
        {
            return new AppraisersManager(outputResults: false);
        }

        public OutputManager CreateOutputManager()
        {
            return new OutputManager(DefaultOutputName);
        }

        public TmdbMovieInfo CreateMovie(string title, double popularity)
        {
            return new TmdbMovieInfo(
                thingId: 37,
                title: title,
                voteCount: 80,
                voteAverage: 6.25,
                overview: "A space flight",
                releaseDate: new DateTime(2018, 3, 10),
                popularity: popularity,
                adult: false,
                genreIds: [12],
                posterPath: "/orbit.jpg"
            );
        }
    }
}
