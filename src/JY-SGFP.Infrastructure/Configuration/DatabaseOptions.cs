using System.ComponentModel.DataAnnotations;

namespace JY_SGFP.Infrastructure.Configuration;

public sealed class DatabaseOptions
{
    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}