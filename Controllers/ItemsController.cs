using InventorySystem.Authorization;
using InventorySystem.Data;
using InventorySystem.Models;
using InventorySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Controllers
{
    [Authorize(Policy = Policies.ItemAccess)]
    public class ItemsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ItemsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // ------------------------------------------------------------
        // LIST
        // ------------------------------------------------------------

        // GET: /Items
        public async Task<IActionResult> Index(string? search, int? categoryId,
                                               string status = "active", string sort = "number")
        {
            var query = _db.Items
                .AsNoTracking()
                .Include(i => i.Category)
                .Include(i => i.ItemMethods).ThenInclude(im => im.Method)
                .AsQueryable();

            query = status switch
            {
                "inactive" => query.Where(i => !i.IsActive),
                "all" => query,
                _ => query.Where(i => i.IsActive)
            };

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

            if (categoryId.HasValue)
            {
                query = query.Where(i => i.CategoryId == categoryId.Value);
            }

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
                _ => query.OrderBy(i => i.ItemNumber)
            };

            var categories = await _db.Categories.AsNoTracking()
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

        // ------------------------------------------------------------
        // CREATE
        // ------------------------------------------------------------

        // GET: /Items/Create
        public async Task<IActionResult> Create()
        {
            var model = new ItemFormViewModel()
            {
                ItemNumber = await GetNextItemNumberAsync()
            };

            await PopulateListsAsync(model);
            return View(model);
        }

        // POST: /Items/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ItemFormViewModel model)
        {
            await ValidateBusinessRulesAsync(model, existingItemId: null);

            if (!ModelState.IsValid)
            {
                await PopulateListsAsync(model);
                return View(model);
            }

            var item = new Item
            {
                IsActive = true,
                DateAdded = DateTime.Now,
                AddedById = _userManager.GetUserId(User)   // who is logged in
            };
            ApplyForm(model, item);

            foreach (var methodId in model.SelectedMethodIds.Distinct())
            {
                item.ItemMethods.Add(new ItemMethod { MethodId = methodId });
            }

            _db.Items.Add(item);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateKey(ex))
            {
                // Someone else took this number a moment ago — offer the next one
                _db.Entry(item).State = EntityState.Detached;
                var next = await GetNextItemNumberAsync();
                var taken = model.ItemNumber;
                ModelState.Remove(nameof(model.ItemNumber));      // forget the posted value...
                model.ItemNumber = next;                          // ...so the form shows the new one
                ModelState.AddModelError(nameof(model.ItemNumber),
                    $"Item number {taken} was just taken by another user. The next available number is {next}.");
                await PopulateListsAsync(model);
                return View(model);
            }

            TempData["Success"] = $"Item {item.ItemNumber} added.";
            return RedirectToAction(nameof(Details), new { id = item.ItemId });
        }

        // ------------------------------------------------------------
        // EDIT
        // ------------------------------------------------------------

        // GET: /Items/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _db.Items
                .AsNoTracking()
                .Include(i => i.ItemMethods)
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (item is null)
            {
                return NotFound();
            }

            var model = new ItemFormViewModel
            {
                ItemId = item.ItemId,
                ItemNumber = item.ItemNumber,
                Description = item.Description,
                CategoryId = item.CategoryId,
                QuantityOnHand = item.QuantityOnHand,
                ReorderLevel = item.ReorderLevel,
                Unit = item.Unit,
                UnitPrice = item.UnitPrice,
                Location = item.Location,
                ExpiredDate = item.ExpiredDate,
                SelectedMethodIds = item.ItemMethods.Select(im => im.MethodId).ToList()
            };

            await PopulateListsAsync(model);
            return View(model);
        }

        // POST: /Items/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ItemFormViewModel model)
        {
            if (id != model.ItemId)
            {
                return BadRequest();
            }

            // Load the real record (tracked, so EF can detect changes)
            var item = await _db.Items
                .Include(i => i.ItemMethods)
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (item is null)
            {
                return NotFound();
            }

            await ValidateBusinessRulesAsync(model, existingItemId: id);

            if (!ModelState.IsValid)
            {
                await PopulateListsAsync(model);
                return View(model);
            }

            ApplyForm(model, item);

            // Sync methods: unlink the unchecked ones, link the newly checked ones
            var wanted = model.SelectedMethodIds.Distinct().ToHashSet();
            var current = item.ItemMethods.Select(im => im.MethodId).ToHashSet();

            foreach (var link in item.ItemMethods.Where(im => !wanted.Contains(im.MethodId)).ToList())
            {
                _db.ItemMethods.Remove(link);   // unlinking is allowed — item and method both stay
            }

            foreach (var methodId in wanted.Except(current))
            {
                item.ItemMethods.Add(new ItemMethod { MethodId = methodId });
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Item {item.ItemNumber} updated.";
            return RedirectToAction(nameof(Details), new { id = item.ItemId });
        }

        // ------------------------------------------------------------
        // DEACTIVATE / REACTIVATE (instead of delete)
        // ------------------------------------------------------------

        // POST: /Items/SetActive/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(int id, bool active)
        {
            var item = await _db.Items.FindAsync(id);
            if (item is null)
            {
                return NotFound();
            }

            item.IsActive = active;
            await _db.SaveChangesAsync();

            TempData["Success"] = active
                ? $"Item {item.ItemNumber} reactivated."
                : $"Item {item.ItemNumber} deactivated.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ------------------------------------------------------------
        // HELPERS
        // ------------------------------------------------------------

        // Rules that need the database (attributes can't check these)
        private async Task ValidateBusinessRulesAsync(ItemFormViewModel model, int? existingItemId)
        {
            if (model.ItemNumber.HasValue)
            {
                var taken = await _db.Items.AnyAsync(i =>
                    i.ItemNumber == model.ItemNumber.Value && i.ItemId != (existingItemId ?? 0));

                if (taken)
                {
                    var next = await GetNextItemNumberAsync();
                    ModelState.AddModelError(nameof(model.ItemNumber),
                        $"Item number {model.ItemNumber} is already used. The next available number is {next}. ");
                }
            }

            if (model.CategoryId.HasValue &&
                !await _db.Categories.AnyAsync(c => c.CategoryId == model.CategoryId.Value))
            {
                ModelState.AddModelError(nameof(model.CategoryId), "Choose a valid category.");
            }

            // Never trust posted IDs — make sure every checked method really exists
            var ids = model.SelectedMethodIds.Distinct().ToList();
            if (ids.Count > 0)
            {
                var found = await _db.Methods.CountAsync(m => ids.Contains(m.MethodId));
                if (found != ids.Count)
                {
                    ModelState.AddModelError(nameof(model.SelectedMethodIds), "One or more methods are invalid.");
                }
            }
        }

        // Copies the editable fields from the form to the entity
        private static void ApplyForm(ItemFormViewModel model, Item item)
        {
            item.ItemNumber = model.ItemNumber!.Value;
            item.Description = model.Description.Trim();
            item.CategoryId = model.CategoryId!.Value;
            item.QuantityOnHand = model.QuantityOnHand;
            item.ReorderLevel = model.ReorderLevel;
            item.Unit = Clean(model.Unit);
            item.UnitPrice = model.UnitPrice;
            item.Location = Clean(model.Location);
            item.ExpiredDate = model.ExpiredDate?.Date;
        }

        private static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Fills the category dropdown and method checkboxes.
        // Active ones only — plus any inactive one the item already uses, so editing doesn't lose it.
        private async Task PopulateListsAsync(ItemFormViewModel model)
        {
            var categories = await _db.Categories.AsNoTracking()
                .Where(c => c.IsActive || c.CategoryId == model.CategoryId)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            model.Categories = new SelectList(categories, "CategoryId", "CategoryName", model.CategoryId);

            var selected = model.SelectedMethodIds;
            var methods = await _db.Methods.AsNoTracking()
                .Where(m => m.IsActive || selected.Contains(m.MethodId))
                .OrderBy(m => m.MethodName)
                .ToListAsync();

            model.AvailableMethods = methods
                .Select(m => new SelectListItem(m.MethodName, m.MethodId.ToString(), selected.Contains(m.MethodId)))
                .ToList();
        }

        // Highest item number +1 (inactive included - numbers are never reuse)
        // Start at 1001 when there are no items yet
        private async Task<int> GetNextItemNumberAsync()
        {
            var highest = await _db.Items.MaxAsync(i => (int?)i.ItemNumber);
            return (highest ?? 100) + 1;
        }

        // SQL Server error 2601/2627 = a unique index or key was violated
        private static bool IsDuplicateKey(DbUpdateException ex) =>
            ex.InnerException is Microsoft.Data.SqlClient.SqlException sql &&
            (sql.Number == 2601 || sql.Number == 2627);
    }
}