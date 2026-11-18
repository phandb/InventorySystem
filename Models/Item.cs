using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Models
{
    [Index(nameof(ItemNumber), IsUnique = true)]
    public class Item
    {
        public int ItemId { get; set; }

        public int ItemNumber { get; set; }

        [Required]
        public string Description { get; set; } = string.Empty;

        public int QuantityOnHand { get; set; }

        public int ReorderLevel { get; set; }

        [StringLength(20)]
        public string? Unit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? UnitPrice { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }

        public DateTime? ExpiredDate { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime DateAdded { get; set; } = DateTime.Now;

        // Item belongs to one Category
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Who added this item (Identity user Ids are strings)
        public string? AddedById { get; set; }
        public ApplicationUser? AddedBy { get; set; }

        // Item is used in many Methods
        public ICollection<ItemMethod> ItemMethods { get; set; } = new List<ItemMethod>();

        // Calculated — not stored in the database
        [NotMapped]
        public bool IsLowStock => QuantityOnHand <= ReorderLevel;

        [NotMapped]
        public bool IsExpired => ExpiredDate.HasValue && ExpiredDate.Value.Date < DateTime.Today;
    }
}