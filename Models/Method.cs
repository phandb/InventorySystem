using System.ComponentModel.DataAnnotations;

namespace InventorySystem.Models
{
    public class Method
    {
        public int MethodId { get; set; }

        public bool IsActive { get; set; } = true;

        [Required]
        [StringLength(100)]
        public string MethodName { get; set; } = string.Empty;

        public ICollection<ItemMethod> ItemMethods { get; set; } = new List<ItemMethod>();
    }
}
