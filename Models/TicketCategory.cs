using System.ComponentModel.DataAnnotations;

namespace EventManagement.Models
{
    public class TicketCategory
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public Event? Event { get; set; }

        [Required]
        public string Name { get; set; } = "General"; // General, Student Pass, VIP

        public string? Description { get; set; }

        [Range(1, 100000)]
        public int Quantity { get; set; } = 50;
    }
}