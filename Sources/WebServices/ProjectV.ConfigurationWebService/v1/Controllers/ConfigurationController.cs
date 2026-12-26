using System.Linq;
using Acolyte.Assertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectV.Configuration;
using ProjectV.ConfigurationWebService.v1.Domain;
using ProjectV.Logging;
using ProjectV.Models.Configuration;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.ConfigurationWebService.v1.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    public sealed class ConfigurationController : ControllerBase
    {
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<ConfigurationController>();

        private readonly IConfigCreator _configCreator;


        public ConfigurationController(IConfigCreator configCreator)
        {
            _configCreator = configCreator.ThrowIfNull(nameof(configCreator));
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public ActionResult<string> GetInfo()
        {
            return Ok("Get proper configuration with POST request.");
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public ActionResult<ConfigurationXml> PostConfiguration(
            ConfigRequirements configRequirements)
        {
            string? error = FindError(configRequirements);
            if (error is not null)
            {
                _logger.Warn("Got bad configuration request.");

                return BadRequest(new ErrorResponse
                {
                    ErrorCode = ResponseErrorCodes.ConfigurationRequestFailed,
                    ErrorMessage = error,
                });
            }

            ConfigurationXml configuration = _configCreator.CreateConfigBasedOnRequirements(
                configRequirements
            );
            return Ok(configuration);
        }

        private static string? FindError(ConfigRequirements configRequirements)
        {
            if (configRequirements.Services.Count == 0)
            {
                return "The request must contain at least one service.";
            }

            string[] unknownNames = configRequirements.Input.Except(ConfigContract.AvailableInput)
                .Concat(configRequirements.Services.Except(ConfigContract.AvailableServices))
                .Concat(configRequirements.Appraisals.Except(ConfigContract.AvailableAppraisals))
                .Concat(configRequirements.Output.Except(ConfigContract.AvailableOutput))
                .ToArray();

            return unknownNames.Length == 0
                ? null
                : $"The request contains unknown names: '{string.Join("', '", unknownNames)}'.";
        }
    }
}
