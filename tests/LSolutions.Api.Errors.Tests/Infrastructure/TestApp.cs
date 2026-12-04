using FluentValidation;
using LSolutions.Api.Errors.Tests.TestApi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace LSolutions.Api.Errors.Tests.Infrastructure;

/// <summary>
///     A minimal API set up the way a consumer would: controllers with Newtonsoft, AddApiErrors, an auth scheme
///     and UseApiErrors first in the pipeline. Runs in memory (TestServer).
/// </summary>
public abstract class TestApp : IAsyncLifetime
{
    public const string TypeUriBase = "https://test/errors/";

    private WebApplication? _app;

    public HttpClient Client { get; private set; } = null!;

    /// <summary>
    ///     The host's Newtonsoft settings; the error contract must hold for any of them.
    /// </summary>
    protected abstract void ConfigureJson(MvcNewtonsoftJsonOptions options);

    public async ValueTask InitializeAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });

        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(TestController).Assembly)
            .AddNewtonsoftJson(ConfigureJson);

        builder.Services.AddApiErrors(options => options.TypeUriBase = TypeUriBase);
        builder.Services.AddScoped<IValidator<TestRequest>, TestRequestValidator>();

        builder.Services
            .AddAuthentication(TestAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null)
            .AddScheme<AuthenticationSchemeOptions, RedirectAuthHandler>(RedirectAuthHandler.SchemeName, null);
        builder.Services.AddAuthorization();

        _app = builder.Build();
        _app.UseApiErrors();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();

        await _app.StartAsync();
        Client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();

        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}

/// <summary>
///     Newtonsoft with its defaults: PascalCase, nulls written, enums as numbers.
/// </summary>
public sealed class DefaultJsonApp : TestApp
{
    protected override void ConfigureJson(MvcNewtonsoftJsonOptions options)
    {
        options.SerializerSettings.ContractResolver = new DefaultContractResolver();
    }
}

/// <summary>
///     Settings a typical consumer uses: camelCase, nulls ignored, enums as strings, indented.
/// </summary>
public sealed class ConsumerJsonApp : TestApp
{
    protected override void ConfigureJson(MvcNewtonsoftJsonOptions options)
    {
        options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
        options.SerializerSettings.Formatting = Formatting.Indented;
        options.SerializerSettings.Converters.Add(new StringEnumConverter());

        if (options.SerializerSettings.ContractResolver is DefaultContractResolver resolver)
        {
            resolver.NamingStrategy = new CamelCaseNamingStrategy(true, true);
        }
    }
}
