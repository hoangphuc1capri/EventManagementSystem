using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    public class Exhibitor
    {
        public int Id { get; set; }
        [Required]
        public string CompanyName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? LogoUrl { get; set; } // Logo công ty
        public string? Website { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
    }
}