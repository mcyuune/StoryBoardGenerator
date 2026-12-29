using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StoryBoardGenerator.Services;
using StoryBoardGenerator.Services.ImageGenerator;

namespace StoryBoardGenerator.Tests.Services;


public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddOpenAiImageGeneration_OnlyApiKeyConfigured_UsesDefaults()
    {
        var expectedOptions = new OpenAiImageGenerationOptions()
        {
            ApiKey = "test-api-key"
        };

        var settings = new Dictionary<string, string?>
        {
            ["ImageGeneration:OpenAi:ApiKey"] = expectedOptions.ApiKey
        };

        using var serviceProvider = BuildServiceProvider(settings);
        var options = serviceProvider.GetRequiredService<IOptions<OpenAiImageGenerationOptions>>();
        var actualOptions = options.Value;

        Assert.Equal("test-api-key", actualOptions.ApiKey);
        Assert.Equal("1024x1024", actualOptions.Size);
        Assert.Equal("gpt-image-2.5-flare", actualOptions.Model);
        Assert.Equal("png", actualOptions.OutputFormat);
        Assert.Equal("low", actualOptions.Quality);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddOpenAiImageGeneration_ApiKeyMissingOrBlank_ThrowsOptionsValidationException(string? apiKey)
    {
        var settings = new Dictionary<string, string?>();
        if (apiKey is not null)
        {
            settings["ImageGeneration:OpenAi:ApiKey"] = apiKey;
        }

        using var serviceProvider = BuildServiceProvider(settings);
        var validator = serviceProvider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<OptionsValidationException>(() => validator.Validate());

        var failure = Assert.Single(exception.Failures);
        Assert.Contains($"'{nameof(OpenAiImageGenerationOptions.ApiKey)}'", failure);
    }

    [Theory]
    [InlineData(nameof(OpenAiImageGenerationOptions.Model), "dall-e-2")]
    [InlineData(nameof(OpenAiImageGenerationOptions.OutputFormat), "jpeg")]
    [InlineData(nameof(OpenAiImageGenerationOptions.Quality), "lwo")]
    public void AddOpenAiImageGeneration_UnsupportedValue_ThrowsOptionsValidationException(string field, string value)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ImageGeneration:OpenAi:ApiKey"] = "test-api-key",
            [$"ImageGeneration:OpenAi:{field}"] = value,
        };
        using var serviceProvider = BuildServiceProvider(settings);
        var validator = serviceProvider.GetRequiredService<IStartupValidator>();

        var exception = Assert.Throws<OptionsValidationException>(() => validator.Validate());

        var failure = Assert.Single(exception.Failures);
        Assert.Contains($"'{field}'", failure);
    }

    [Fact]
    public void AddOpenAiImageGeneration_ValidSettings_ResolvesOpenAiImageGenerator()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ImageGeneration:OpenAi:ApiKey"] = "test-api-key",
        };
        using var serviceProvider = BuildServiceProvider(settings);
        var validator = serviceProvider.GetRequiredService<IStartupValidator>();

        var exception = Record.Exception(() => validator.Validate());
        var generator = serviceProvider.GetRequiredService<IImageGenerator>();

        Assert.Null(exception);
        Assert.IsType<OpenAiImageGenerator>(generator);
    }

    // Model, OutputFormat and Quality allow only their default value, so a valid
    // setting cannot show they were read from configuration. The unsupported-value
    // test covers that: a bad value under those keys fails validation.
    [Fact]
    public void AddOpenAiImageGeneration_SettingsConfigured_BindsToOptions()
    {
        var settings = new Dictionary<string, string?>
        {
            ["ImageGeneration:OpenAi:ApiKey"] = "test-api-key",
            ["ImageGeneration:OpenAi:Size"] = "1536x1024",
        };
        using var serviceProvider = BuildServiceProvider(settings);

        var actualOptions = serviceProvider.GetRequiredService<IOptions<OpenAiImageGenerationOptions>>().Value;

        Assert.Equal("test-api-key", actualOptions.ApiKey);
        Assert.Equal("1536x1024", actualOptions.Size);
    }

    [Fact]
    public async Task AddOpenAiImageGeneration_ValidSettings_GeneratorSendsConfiguredApiKeyAndModel()
    {
        var handler = new CapturingHttpMessageHandler();
        var settings = new Dictionary<string, string?>
        {
            ["ImageGeneration:OpenAi:ApiKey"] = "test-api-key",
        };
        using var serviceProvider = BuildServiceProvider(
            settings,
            services => services.ConfigureHttpClientDefaults(
                builder => builder.ConfigurePrimaryHttpMessageHandler(() => handler)));
        var generator = serviceProvider.GetRequiredService<IImageGenerator>();

        await generator.GenerateAsync("a red balloon");

        Assert.NotNull(handler.Authorization);
        Assert.Equal("Bearer", handler.Authorization.Scheme);
        Assert.Equal("test-api-key", handler.Authorization.Parameter);
        
        Assert.NotNull(handler.RequestBody);
        using var body = JsonDocument.Parse(handler.RequestBody);
        Assert.Equal("gpt-image-2.5-flare", body.RootElement.GetProperty("model").GetString());
    }

    private static ServiceProvider BuildServiceProvider(
        Dictionary<string, string?> settings,
        Action<IServiceCollection>? configureServices = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddOpenAiImageGeneration(config);
        configureServices?.Invoke(services);

        return services.BuildServiceProvider();
    }

    // Stands in for the network: records the request and returns a fixed one-image response.
    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public AuthenticationHeaderValue? Authorization { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization;
            RequestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"data":[{"b64_json":"AQID"}]}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        }
    }
}
