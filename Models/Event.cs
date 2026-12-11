using System.ComponentModel.DataAnnotations;

namespace EventManagement.Models
{
    public class Event
    {
        public int Id { get; set; }

        public int OrganizationId { get; set; }
        public Organization? Organization { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Slug { get; set; } = string.Empty; // Public URL e.g. techfest-2026

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = "Workshop";

        public DateTime EventDate { get; set; }
        public string StartTime { get; set; } = "10:00 AM";
        public string EndTime { get; set; } = "05:00 PM";

        public string Mode { get; set; } = "Offline"; // Online or Offline
        public string Venue { get; set; } = string.Empty;

        public string OrganizerName { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;

        public string? BannerPath { get; set; }
        public string? LogoPath { get; set; }

        // Landing Page Customization
        public string TemplateName { get; set; } = "Modern";
        public string PrimaryColor { get; set; } = "#0d6efd";
        public string FontFamily { get; set; } = "Segoe UI";
        public string? HeroHeading { get; set; }
        public string? Highlights { get; set; }

        // Capacity & Publishing
        public int MaxCapacity { get; set; } = 100;
        public DateTime RegistrationStart { get; set; } = DateTime.Today;
        public DateTime RegistrationEnd { get; set; } = DateTime.Today.AddDays(30);

        public bool IsPublished { get; set; } = false;
        public bool IsRegistrationClosed { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public List<LandingSection> LandingSections { get; set; } = new();
        public List<FormField> FormFields { get; set; } = new();
        public List<TicketCategory> TicketCategories { get; set; } = new();
        public List<Registration> Registrations { get; set; } = new();
    }
}