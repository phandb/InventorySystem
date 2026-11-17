using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

        //public ItemStatus Status { get; set; } = ItemStatus.Active;  // active default

        public bool IsActive { get; set; } = true;

        //public ItemStatus Status { get; set; } = ItemStatus.Active;

        public DateTime DateAdded { get; set; } = DateTime.Now;

        // AddedBy -> linked to the Identity
        // Who added this item (Identify user Ids are strings)
        public string? AddedById { get; set; }
        public ApplicationUser? AddedBy { get; set; }

        // Item belongs to one Category
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Item is used in many Methods
        public ICollection<ItemMethod> ItemMethods { get; set; } = new List<ItemMethod>();

        // Calculated - not stored in the database
        [NotMapped]
        public bool IsLowStock => QuantityOnHand <= ReorderLevel;

        [NotMapped]
        public bool IsExpired => ExpiredDate.HasValue && ExpiredDate.Value.Date < DateTime.Today;
    }
}
