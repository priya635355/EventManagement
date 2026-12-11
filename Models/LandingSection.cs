using System.ComponentModel.DataAnnotations;

namespace EventManagement.Models
{
    public class LandingSection
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public Event? Event { get; set; }

        [Required]
        public string SectionType { get; set; } = "About"; // About, Schedule, Speakers, Sponsors, Venue, FAQs, Contact

        [Required]
        public string Heading { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }
    }
}