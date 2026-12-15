using System.Xml.Linq;

namespace ProjectV.Core.Tests.Helpers.Shells
{
    internal static class ShellConfiguration
    {
        public static XDocument Empty => XDocument.Parse("<Root><ShellConfig /></Root>");

        public static XDocument ManagersOnly
        {
            get
            {
                var shell = new XElement(
                    "ShellConfig",
                    new XElement("InputManager", new XAttribute("DefaultInStorageName", "source.csv")),
                    new XElement("CrawlersManager", new XAttribute("CrawlersOutputFlag", true)),
                    new XElement("AppraisersManager", new XAttribute("AppraisersOutputFlag", false)),
                    new XElement("OutputManager", new XAttribute("DefaultOutStorageName", "ratings.csv"))
                );
                return new XDocument(new XElement("ConfigurationXml", shell));
            }
        }
    }
}
