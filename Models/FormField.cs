using System.ComponentModel.DataAnnotations;

namespace EventManagement.Models
{
    public class FormField
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public Event? Event { get; set; }

        [Required]
        public string Label { get; set; } = string.Empty; // e.g., Full Name, College, Year

        [Required]
        public string FieldType { get; set; } = "text"; // text, textarea, email, phone, number, dropdown, radio, checkbox, date

        public bool IsRequired { get; set; } = true;
        public string? Options { get; set; } // Comma-separated options for dropdown/radio/checkbox
        public int DisplayOrder { get; set; }
    }
}