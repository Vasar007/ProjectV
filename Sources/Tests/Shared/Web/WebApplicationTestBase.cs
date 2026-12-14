using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace ProjectV.Tests.Web
{
    [Trait("Category", "Integration")]
    public abstract class WebApplicationTestBase<TStartup> : IAsyncLifetime
        where TStartup : class
    {
        protected WebApplicationFactory<TStartup> Factory { get; private set; } = null!;

        protected HttpClient Client { get; private set; } = null!;

        protected WebApplicationTestBase()
        {
        }

        protected abstract WebApplicationFactory<TStartup> CreateFactory();

        public async Task InitializeAsync()
        {
            Factory = CreateFactory();
            try
            {
                Client = Factory.CreateClient();
            }
            catch
            {
                await DisposeAsync();
                throw;
            }
        }

        public async Task DisposeAsync()
        {
            if (Factory is not null)
            {
                // The factory owns the test server and all clients it created.
                await Factory.DisposeAsync();
                Factory = null!;
            }
        }

        protected static StringContent CreateMalformedJson()
        {
            return new StringContent("{", Encoding.UTF8, "application/json");
        }
    }
}
