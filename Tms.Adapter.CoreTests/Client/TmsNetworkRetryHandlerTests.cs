using System.Net;
using System.Net.Http;
using Tms.Adapter.Core.Client;

namespace Tms.Adapter.CoreTests.Client;

#pragma warning disable CA1707

[TestClass]
public class TmsNetworkRetryHandlerTests
{
    [TestInitialize]
    public void ZeroBackoff()
    {
        for (var i = 0; i < TmsNetworkRetryHandler.BackoffMs.Length; i++)
            TmsNetworkRetryHandler.BackoffMs[i] = 0;
    }

    [TestMethod]
    public async Task SendAsync_RetriesTransportFailureThenSucceeds()
    {
        var inner = new FlakyHandler(failures: 2);
        using var client = new HttpClient(new TmsNetworkRetryHandler(inner))
        {
            Timeout = TimeSpan.FromMinutes(2)
        };

        var response = await client.GetAsync("https://tms.example/adapters/health").ConfigureAwait(false);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(3, inner.Calls);
    }

    [TestMethod]
    public async Task SendAsync_DoesNotRetryHttpErrorResponse()
    {
        var inner = new FlakyHandler(failures: 0, status: HttpStatusCode.BadRequest);
        using var client = new HttpClient(new TmsNetworkRetryHandler(inner));

        var response = await client.GetAsync("https://tms.example/adapters/health").ConfigureAwait(false);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(1, inner.Calls);
    }

    private sealed class FlakyHandler : HttpMessageHandler
    {
        private readonly int _failures;
        private readonly HttpStatusCode _status;
        public int Calls { get; private set; }

        public FlakyHandler(int failures, HttpStatusCode status = HttpStatusCode.OK)
        {
            _failures = failures;
            _status = status;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            if (Calls <= _failures)
                throw new HttpRequestException("connection reset", new IOException("Connection reset"));

            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent("ok")
            });
        }
    }
}
