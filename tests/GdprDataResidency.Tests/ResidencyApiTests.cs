using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GdprDataResidency.Tests;

public sealed class ResidencyApiTests : IClassFixture<ResidencyApiTests.Host>
{
    private const string Email = "ada.lovelace@lab.example";
    private readonly Host _host;

    public ResidencyApiTests(Host host) => _host = host;

    [Fact]
    public async Task Home_region_write_is_accepted_without_echoing_the_email()
    {
        var response = await _host.CreateClient().PostAsJsonAsync("/records",
            new { subjectEmail = Email, targetRegion = "EU" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.DoesNotContain(Email, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("US")]
    [InlineData("AU")]
    public async Task Cross_region_write_is_refused_with_403_problem_details(string target)
    {
        var response = await _host.CreateClient().PostAsJsonAsync("/records",
            new { subjectEmail = Email, targetRegion = target });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Undefined_numeric_region_is_a_400_not_a_500()
    {
        var response = await _host.CreateClient().PostAsJsonAsync("/records",
            new { subjectEmail = Email, targetRegion = 99 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Raw_email_never_reaches_the_logs()
    {
        await _host.CreateClient().PostAsJsonAsync("/records", new { subjectEmail = Email, targetRegion = "EU" });

        Assert.NotEmpty(_host.Logs);
        Assert.Contains(_host.Logs, line => line.Contains(PiiRedactor.EmailToken));
        Assert.DoesNotContain(_host.Logs, line => line.Contains(Email, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Residency_endpoint_reports_strict_eu_home()
    {
        var body = await _host.CreateClient().GetFromJsonAsync<Dictionary<string, object>>("/residency");

        Assert.Equal("EU", body!["home"].ToString());
        Assert.Equal("True", body["strict"].ToString(), ignoreCase: true);
    }

    public sealed class Host : WebApplicationFactory<Program>
    {
        public ConcurrentQueue<string> Logs { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services =>
                services.AddSingleton<ILoggerProvider>(new CapturingLoggerProvider(Logs)));
    }

    private sealed class CapturingLoggerProvider(ConcurrentQueue<string> sink) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(sink);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<string> sink) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) => sink.Enqueue(formatter(state, exception));
        }
    }
}
