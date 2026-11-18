using System.ComponentModel.DataAnnotations;

namespace InventorySystem.Models
{
    public class Method
    {
        public int MethodId { get; set; }

        [Required]
        [StringLength(100)]
        public string MethodName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<ItemMethod> ItemMethods { get; set; } = new List<ItemMethod>();
    }
}