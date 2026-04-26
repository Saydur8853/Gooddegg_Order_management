using System;
using System.ComponentModel.DataAnnotations;

namespace GooddeggOrderManagement.Models;

public class ProductItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(200)]
    public string PartsForGroupItems { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Subcategory { get; set; } = string.Empty;

    [MaxLength(120)]
    public string East { get; set; } = string.Empty;

    [MaxLength(120)]
    public string ShippingLengthIn { get; set; } = string.Empty;

    [MaxLength(120)]
    public string ShippingWidthIn { get; set; } = string.Empty;

    [MaxLength(120)]
    public string ShippingHeightIn { get; set; } = string.Empty;

    [MaxLength(120)]
    public string VolumeCuft { get; set; } = string.Empty;

    [MaxLength(120)]
    public string WeightLb { get; set; } = string.Empty;

    [MaxLength(200)]
    public string ProductDimensionInch { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Color { get; set; } = string.Empty;

    [MaxLength(260)]
    public string SourceFile { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }
}
