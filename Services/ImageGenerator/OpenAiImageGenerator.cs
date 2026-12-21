using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace StoryBoardGenerator.Services.ImageGenerator;


/// <summary>
/// Generates PNG images using the OpenAI Images API.
/// </summary>
public class OpenAiImageGenerator : IImageGenerator
{
    private readonly HttpClient _httpClient;
    private readonly OpenAiImageGenerationOptions _options;

    public OpenAiImageGenerator(
        HttpClient httpClient, 
        IOptions<OpenAiImageGenerationOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }
    
    public async Task<byte[]> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/images/generations");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = JsonContent.Create(new
        {
            model = _options.Model,
            prompt,
            n = 1,
            size = _options.Size,
            quality = _options.Quality,
            output_format = _options.OutputFormat
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            string errorBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
            $"OpenAI image generation failed with HTTP " +
            $"{(int)response.StatusCode}: {errorBody}");
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var result = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        if (result.RootElement.ValueKind != JsonValueKind.Object ||
            !result.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0 ||
            data[0].ValueKind != JsonValueKind.Object ||
            !data[0].TryGetProperty("b64_json", out var image) ||
            image.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(image.GetString()))
        {
            throw new InvalidOperationException("OpenAI returned no image data.");
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(image.GetString()!);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("OpenAI returned invalid base64 image data.", ex);
        }

        if (bytes.Length == 0)
        {
            throw new InvalidOperationException("OpenAI returned empty image data.");
        }

        return bytes;
    }
}
