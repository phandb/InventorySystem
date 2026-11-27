using InventorySystem.Authorization;
using InventorySystem.Data;
using InventorySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Controllers
{
    [Authorize(Policy = Policies.ItemAccess)]
    public class ItemsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public ItemsController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: /Items
        public async Task<IActionResult> Index(string? search, int? categoryId,
                                               string status = "active", string sort = "number")
        {
            var query = _db.Items
                .AsNoTracking()
                .Include(i => i.Category)
               // .Include(i => i.AddedBy)
                .Include(i => i.ItemMethods).ThenInclude(im => im.Method)
                .AsQueryable();

            // Active / inactive filter
            query = status switch
            {
                "inactive" => query.Where(i => !i.IsActive),
                "all" => query,
                _ => query.Where(i => i.IsActive)  // default
            };

            // Search: item number (exact) or description / location (contains)
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                if (int.TryParse(term, out var number))
                {
                    query = query.Where(i => i.ItemNumber == number || i.Description.Contains(term));
                }
                else
                {
                    query = query.Where(i => i.Description.Contains(term) ||
                                             (i.Location != null && i.Location.Contains(term)));
                }
            }

            // Category filter
            if (categoryId.HasValue)
            {
                query = query.Where(i => i.CategoryId == categoryId.Value);
            }

            // Sorting
            query = sort switch
            {
                "number_desc" => query.OrderByDescending(i => i.ItemNumber),
                "description" => query.OrderBy(i => i.Description),
                "description_desc" => query.OrderByDescending(i => i.Description),
                "category" => query.OrderBy(i => i.Category!.CategoryName).ThenBy(i => i.ItemNumber),
                "category_desc" => query.OrderByDescending(i => i.Category!.CategoryName).ThenBy(i => i.ItemNumber),
                "qty" => query.OrderBy(i => i.QuantityOnHand),
                "qty_desc" => query.OrderByDescending(i => i.QuantityOnHand),
                "expires" => query.OrderBy(i => i.ExpiredDate == null).ThenBy(i => i.ExpiredDate),
                "expires_desc" => query.OrderByDescending(i => i.ExpiredDate),
               // "added" => query.OrderBy(i => i.DateAdded),
               // "added_desc" => query.OrderByDescending(i => i.DateAdded),
                _ => query.OrderBy(i => i.ItemNumber)
            };

            var categories = await _db.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            var model = new ItemIndexViewModel
            {
                Items = await query.ToListAsync(),
                Search = search,
                CategoryId = categoryId,
                Status = status,
                Sort = sort,
                Categories = new SelectList(categories, "CategoryId", "CategoryName", categoryId)
            };

            return View(model);
        }

        // GET: /Items/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var item = await _db.Items
                .AsNoTracking()
                .Include(i => i.Category)
                .Include(i => i.AddedBy)
                .Include(i => i.ItemMethods).ThenInclude(im => im.Method)
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (item is null)
            {
                return NotFound();
            }

            return View(item);
        }
    }
}