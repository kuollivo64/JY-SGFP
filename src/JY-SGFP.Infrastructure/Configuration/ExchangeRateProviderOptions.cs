using System.ComponentModel.DataAnnotations;

namespace JY_SGFP.Infrastructure.Configuration;

public sealed class ExchangeRateProviderOptions
{
    public const string SectionName = "ExchangeRateProvider";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = string.Empty;

    [Range(1, 60)]
    public int TimeoutSeconds { get; set; } = 5;

    [Required]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string DailyRefreshTime { get; set; } = "00:05";

    [Required]
    public string TimeZoneId { get; set; } = "America/La_Paz";
}