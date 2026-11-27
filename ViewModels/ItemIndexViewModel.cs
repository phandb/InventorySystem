using InventorySystem.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InventorySystem.ViewModels
{
    public class ItemIndexViewModel
    {
        public List<Item> Items { get; set; } = new();

        // Current filters (echoed back so the form keeps its values)
        public string? Search {  get; set; }
        public int? CategoryId { get; set; }
        public string Status { get; set; } = "active"; // active | inactive | all
        public string Sort { get; set; } = "number";  // column, or column_desc

        // Dropdown values
        public SelectList? Categories { get; set; }

    }
}
