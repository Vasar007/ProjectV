using System;
using System.Linq;
using System.Xml.Linq;
using ProjectV.Configuration;
using ProjectV.Models.Configuration;
using ProjectV.Models.WebServices.Requests;

namespace ProjectV.ConfigurationWebService.v1.Domain
{
    public sealed class ConfigCreator : IConfigCreator
    {
        public ConfigCreator()
        {
        }

        #region IConfigCreator Implementation

        public ConfigurationXml CreateConfigBasedOnRequirements(
            ConfigRequirements configRequirements)
        {
            ConfigurationXml configurationXml = XmlConfigCreator.CreateXmlConfigBasedOnRequirements(
                configRequirements
            );

            CrawlersManagerConfig crawlersManager = configurationXml.ShellConfig.CrawlersManager;
            crawlersManager.Crawlers = crawlersManager.Crawlers.Select(CopyWithoutApiKey).ToArray();
            return configurationXml;
        }

        #endregion

        private static XElement CopyWithoutApiKey(XElement crawler)
        {
            // Each request gets the same registered element, so change only a copy.
            var copy = new XElement(crawler);
            copy
                .Attributes()
                .Where(attribute => attribute.Name.LocalName.EndsWith("ApiKey", StringComparison.Ordinal))
                .Remove();

            return copy;
        }
    }
}
