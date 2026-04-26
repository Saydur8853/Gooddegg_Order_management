using System;
using System.ComponentModel.DataAnnotations;

namespace GooddeggOrderManagement.Models;

public class StockItem
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Sku { get; set; } = string.Empty;

    public int Quantity { get; set; }

    [MaxLength(100)]
    public string LastYearPage { get; set; } = string.Empty;

    [MaxLength(100)]
    public string CurrYearPage { get; set; } = string.Empty;

    [MaxLength(260)]
    public string SourceFile { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; }
}
