using System;
using System.ComponentModel.DataAnnotations;

namespace GooddeggOrderManagement.Models;

public class AppUser
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Pin { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
