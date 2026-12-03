using System.ComponentModel.DataAnnotations;

namespace JY_SGFP.Api.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    [Required]
    public string[] AllowedOrigins { get; set; } = [];
}