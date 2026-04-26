using System;
using System.ComponentModel.DataAnnotations;

namespace GooddeggOrderManagement.Models;

public class OfficeContact
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Inventory { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(400)]
    public string OfficeAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string OfficePhoneNumber { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
