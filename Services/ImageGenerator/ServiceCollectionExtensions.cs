namespace StoryBoardGenerator.Services.ImageGenerator;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOpenAiImageGeneration(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services.AddOptions<OpenAiImageGenerationOptions>()
            .Bind(configuration.GetSection("ImageGeneration:OpenAi"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IImageGenerator, OpenAiImageGenerator>();

        return services;
    }
}