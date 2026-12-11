using System.ComponentModel.DataAnnotations;

namespace EventManagement.Models
{
    public class Registration
    {
        public int Id { get; set; }

        [Required]
        public string RegistrationCode { get; set; } = string.Empty; // Unique ID e.g. REG-8A2B1C

        public int EventId { get; set; }
        public Event? Event { get; set; }

        public int? TicketCategoryId { get; set; }
        public TicketCategory? TicketCategory { get; set; }

        [Required]
        public string ParticipantName { get; set; } = string.Empty;

        [Required]
        public string ParticipantEmail { get; set; } = string.Empty;

        public string ParticipantPhone { get; set; } = string.Empty;

        // Dynamic custom fields ka data JSON format mein store hoga
        public string ResponsesJson { get; set; } = "{}";

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    }
}