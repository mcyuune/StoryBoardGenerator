using System.ComponentModel.DataAnnotations;

namespace StoryBoardGenerator.Services.ImageGenerator;

/// <summary>
/// Settings for <see cref="OpenAiImageGenerator"/>, bound from configuration.
/// </summary>
public class OpenAiImageGenerationOptions
{
    [AllowedValues("gpt-image-2.5-flare")]
    public string Model { get; set; } = "gpt-image-2.5-flare";
    public string Size { get; set; } = "1024x1024";
    [AllowedValues("png")]
    public string OutputFormat { get; set; } = "png";
    [AllowedValues("low")]
    public string Quality { get; set; } = "low";
    [Required]
    public string ApiKey { get; set; } = string.Empty;
}
