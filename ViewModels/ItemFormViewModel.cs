using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventorySystem.ViewModels
{
    // A form ViewModel contains only the fields the user is allowed to edit, plus the dropdown data.
    public class ItemFormViewModel
    {
        public int ItemId { get; set; }   // 0 when adding

        [Required(ErrorMessage = "Enter an item number")]
        [Range(1, int.MaxValue, ErrorMessage = "Item number must be a positive number")]
        [Display(Name = "Item number")]
        public int? ItemNumber { get; set; }

        [Required(ErrorMessage = "Enter a description")]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a category")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Quantity can't be negative")]
        [Display(Name = "Quantity on hand")]
        public int QuantityOnHand { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Reorder level can't be negative")]
        [Display(Name = "Reorder level")]
        public int ReorderLevel { get; set; }

        [StringLength(20)]
        public string? Unit { get; set; }

        [Range(typeof(decimal), "0", "999999.99", ErrorMessage = "Enter a price between 0 and 999,999.99")]
        [Display(Name = "Unit price")]
        public decimal? UnitPrice { get; set; }

        [StringLength(100)]
        public string? Location { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Expiration date")]
        public DateTime? ExpiredDate { get; set; }

        [Display(Name = "Methods")]
        public List<int> SelectedMethodIds { get; set; } = new();

        // Dropdown / checkbox data — filled by the controller, never posted back
        [ValidateNever]
        public SelectList? Categories { get; set; }

        [ValidateNever]
        public List<SelectListItem> AvailableMethods { get; set; } = new();
    }
}