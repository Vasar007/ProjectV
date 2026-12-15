using System;
using System.Linq;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    internal sealed record RatingBatch(string[] Titles, int FirstRating, int SecondRating)
    {
        public ProcessingResponse CreateResponse()
        {
            return new ProcessingResponse
            {
                Metadata = new ProcessingResponseMetadata { ResultStatus = ServiceStatus.Ok },
                RatingDataContainers = Titles.Select((title, index) =>
                {
                    var info = new BasicInfo(index, title, voteCount: 1, voteAverage: 7);
                    return new[]
                    {
                        new RatingDataContainer(info, FirstRating, Guid.NewGuid()),
                        new RatingDataContainer(info, SecondRating, Guid.NewGuid()),
                    };
                }).ToArray(),
            };
        }
    }
}
