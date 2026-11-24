using InventorySystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Data
{
    // Fake data for local development only. Called from Program.cs in Development.
    public static class DevDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevDataSeeder");

            // 1. Test users (one per role below Super Admin)
            var devPassword = config["DevUsers:Password"];
            if (string.IsNullOrWhiteSpace(devPassword))
            {
                logger.LogWarning("Test users NOT created: DevUsers:Password is missing from User Secrets.");
            }
            else
            {
                await CreateUserAsync(userManager, logger, "analyst@lab.test", "Alex", "Analyst", Roles.Analyst, devPassword);
                await CreateUserAsync(userManager, logger, "admin@lab.test", "Morgan", "Admin", Roles.Admin, devPassword);
            }

            // 2. Sample inventory — only if the database has none yet
            if (await db.Categories.AnyAsync())
            {
                logger.LogInformation("Sample inventory already present; skipped.");
                return;
            }

            var superAdmin = await userManager.FindByEmailAsync(config["SeedAdmin:Email"] ?? "");
            var today = DateTime.Today;

            var categories = new Dictionary<string, Category>
            {
                ["Reagents"] = new Category { CategoryName = "Reagents" },
                ["Standards"] = new Category { CategoryName = "Standards" },
                ["Consumables"] = new Category { CategoryName = "Consumables" },
                ["Glassware"] = new Category { CategoryName = "Glassware" },
                ["PPE"] = new Category { CategoryName = "PPE" }
            };

            var methods = new Dictionary<string, Method>
            {
                ["pH"] = new Method { MethodName = "pH Measurement" },
                ["Alkalinity"] = new Method { MethodName = "Alkalinity Titration" },
                ["Nitrate"] = new Method { MethodName = "Nitrate by Ion Chromatography" },
                ["Metals"] = new Method { MethodName = "Metals by ICP-MS" },
                ["Coliform"] = new Method { MethodName = "Total Coliform" },
                ["BOD"] = new Method { MethodName = "BOD 5-Day" }
            };

            db.Categories.AddRange(categories.Values);
            db.Methods.AddRange(methods.Values);

            // Number, Description, Category, Qty, Reorder, Unit, Price, Location, ExpiresInDays, Active, Methods
            var samples = new (int Number, string Description, string Category, int Qty, int Reorder,
                               string Unit, decimal Price, string Location, int? ExpiresInDays,
                               bool Active, string[] Methods)[]
            {
                (1001, "pH buffer 4.00, 500 mL", "Standards", 6, 2, "bottle", 18.50m, "Cabinet A1", 120, true, new[] { "pH" }),
                (1002, "pH buffer 7.00, 500 mL", "Standards", 1, 2, "bottle", 18.50m, "Cabinet A1", 90, true, new[] { "pH" }),
                (1003, "pH buffer 10.00, 500 mL", "Standards", 4, 2, "bottle", 18.50m, "Cabinet A1", -10, true, new[] { "pH" }),
                (1004, "Sulfuric acid 0.02 N, 1 L", "Reagents", 3, 2, "bottle", 42.00m, "Acid cabinet", 200, true, new[] { "Alkalinity" }),
                (1005, "Nitrate standard 1000 mg/L, 100 mL", "Standards", 2, 1, "bottle", 65.00m, "Fridge 1", 45, true, new[] { "Nitrate" }),
                (1006, "IC eluent concentrate", "Reagents", 5, 2, "bottle", 120.00m, "Cabinet B2", 300, true, new[] { "Nitrate" }),
                (1007, "Nitric acid, trace metal grade, 2.5 L", "Reagents", 2, 2, "bottle", 210.00m, "Acid cabinet", null, true, new[] { "Metals" }),
                (1008, "Multi-element calibration standard", "Standards", 3, 1, "bottle", 185.00m, "Fridge 1", 15, true, new[] { "Metals" }),
                (1009, "Argon gas cylinder", "Consumables", 1, 1, "cylinder", 95.00m, "Gas cage", null, true, new[] { "Metals" }),
                (1010, "Colilert reagent packs (20)", "Reagents", 8, 3, "box", 160.00m, "Cabinet C1", 180, true, new[] { "Coliform" }),
                (1011, "Sterile 100 mL sample bottles", "Consumables", 250, 100, "each", 0.85m, "Storage room", null, true, new[] { "Coliform", "BOD" }),
                (1012, "BOD nutrient buffer pillows", "Reagents", 0, 2, "box", 48.00m, "Cabinet C2", 60, true, new[] { "BOD" }),
                (1013, "Volumetric flask 100 mL", "Glassware", 12, 4, "each", 22.00m, "Glassware shelf", null, true, new[] { "Nitrate", "Metals" }),
                (1014, "Burette 50 mL", "Glassware", 3, 1, "each", 75.00m, "Glassware shelf", null, true, new[] { "Alkalinity" }),
                (1015, "Nitrile gloves, medium (100)", "PPE", 14, 5, "box", 9.50m, "Storage room", null, true, Array.Empty<string>()),
                (1016, "Safety goggles", "PPE", 10, 4, "each", 6.75m, "Storage room", null, true, Array.Empty<string>()),
                (1017, "pH probe, old model (retired)", "Consumables", 1, 0, "each", 140.00m, "Cabinet A2", null, false, new[] { "pH" })
            };

            foreach (var s in samples)
            {
                var item = new Item
                {
                    ItemNumber = s.Number,
                    Description = s.Description,
                    Category = categories[s.Category],
                    QuantityOnHand = s.Qty,
                    ReorderLevel = s.Reorder,
                    Unit = s.Unit,
                    UnitPrice = s.Price,
                    Location = s.Location,
                    ExpiredDate = s.ExpiresInDays is null ? null : today.AddDays(s.ExpiresInDays.Value),
                    IsActive = s.Active,
                    DateAdded = today.AddDays(-30),
                    AddedById = superAdmin?.Id
                };

                foreach (var key in s.Methods)
                {
                    item.ItemMethods.Add(new ItemMethod { Method = methods[key] });
                }

                db.Items.Add(item);
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Sample inventory created: {Categories} categories, {Methods} methods, {Items} items.",
                categories.Count, methods.Count, samples.Length);
        }

        private static async Task CreateUserAsync(UserManager<ApplicationUser> userManager, ILogger logger,
            string email, string firstName, string lastName, string role, string password)
        {
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                return; // already exists
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                IsActive = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Test user {Email} NOT created: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Test user {Email} created with role {Role}.", email, role);
        }
    }
}