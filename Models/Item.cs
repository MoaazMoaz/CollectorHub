using System.ComponentModel.DataAnnotations;

namespace Verzamelaars_App.Models
{
    public class Item
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Naam is verplicht")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Platform is verplicht")]
        public string Platform { get; set; } = "";

        // Added properties expected by Data\ItemRepository.cs
        [Required(ErrorMessage = "Genre is verplicht")]
        public string Genre { get; set; } = "";

        public int? OwnerId { get; set; }

        [Required(ErrorMessage = "Conditie is verplicht")]
        public int? ConditionId { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        // These can be null when the database JOIN yields no value
        public string? OwnerName { get; set; }

        public string? ConditionName { get; set; }

        // Keep original fields
        public string Condition { get; set; } = "";

        public string? PhotoUrl { get; set; }

        public string? Note { get; set; }
        
    }
}