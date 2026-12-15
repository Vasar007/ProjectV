using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    internal sealed class InvalidCatalogPageCases : TestCaseSource<string>
    {
        public InvalidCatalogPageCases()
        {
        }

        protected override IEnumerable<string> GetCases()
        {
            const string more = """
                {
                "response":{
                    "apps":[{ "appid":30,"name":"Next"}],"have_more_results":true
                """;
            yield return more + ""","last_appid":20}}""";
                    yield return more + ""","last_appid":19}}""";
                    yield return more + "}}";
                    yield return """{"response":{"apps":[],"have_more_results":true,"last_appid":30}}""";
                    yield return """{"response":{"apps":[{"name":"Missing ID"}]}}""";
                    yield return """{"response":{"apps":[{"appid":30}]}}""";
                    yield return """{"response":{"apps":[null]}}""";
                    yield return """{"response":{}}""";
                    yield return """{"response":{"apps":[],"have_more_results":null}}""";
                    yield return """{"applist":{"apps":[]}}""";
                    yield return """{"response":""";
                }
            }
        }
