using System.ComponentModel.DataAnnotations;
using IdentityMicroservice.Models;

namespace IdentityMicroservice.DTOs;

public class UpdateStatusDto
{
    [Required]
    public UserStatus Status { get; set; }
}