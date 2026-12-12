using System.ComponentModel.DataAnnotations;

namespace Maviray.Blazor.Components.Samples.Material.Client.Models;

/// <summary>
///     One property per number type that <c>MaviInputNumber</c> supports, for the number sample page.
/// </summary>
public class SampleNumberModel
{
    [Required]
    [Range(0, 150, ErrorMessage = "Age must be between 0 and 150")]
    [Display(Name = "Age")]
    public short Age { get; set; } = 25;

    [Display(Name = "Year")]
    public short Year { get; set; } = 2026;

    [Range(1, 999, ErrorMessage = "Quantity must be between 1 and 999")]
    [Display(Name = "Quantity")]
    public int Quantity { get; set; } = 10;

    [Display(Name = "Stock count")]
    public int StockCount { get; set; } = 12500;

    [Display(Name = "Retries")]
    public int Retries { get; set; }

    [Display(Name = "Rating (optional)")]
    public int? Rating { get; set; }

    [Display(Name = "File size (bytes)")]
    public long FileSize { get; set; } = 3_221_225_472;

    [Display(Name = "Order number")]
    public long OrderNumber { get; set; } = 42;

    [Range(0.0, 1.0, ErrorMessage = "Opacity must be between 0 and 1")]
    [Display(Name = "Opacity")]
    public float Opacity { get; set; } = 0.75f;

    [Display(Name = "Temperature (°C)")]
    public double Temperature { get; set; } = 21.5;

    [Display(Name = "Distance (m)")]
    public double Distance { get; set; } = 1.5e3;

    [Display(Name = "Weight (kg, optional)")]
    public double? Weight { get; set; }

    [Required]
    [Range(typeof(decimal), "0", "99999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Price must be between 0 and 99,999.99")]
    [Display(Name = "Price")]
    public decimal Price { get; set; } = 19.99m;

    [Display(Name = "Discount (optional)")]
    public decimal? Discount { get; set; }

    [Display(Name = "Small")]
    public int SmallSize { get; set; } = 1;

    [Display(Name = "Regular")]
    public int RegularSize { get; set; } = 2;

    [Display(Name = "Large")]
    public int LargeSize { get; set; } = 3;

    [Display(Name = "Disabled")]
    public int DisabledValue { get; set; } = 7;

    [Display(Name = "Read-only")]
    public int ReadonlyValue { get; set; } = 8;
}
