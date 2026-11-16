using InventorySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public  DbSet<Item> Items { get; set; }

        public  DbSet<Category> Categories { get; set; }

        public DbSet<Method> Methods { get; set; }

        public DbSet<ItemMethod> ItemMethods { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Item -> Category: block deleting a category that still has items
            modelBuilder.Entity<Item>()
                .HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Store the enum as readable text ("Active") instead of a number
            modelBuilder.Entity<Item>()
                .Property(i => i.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            // ItemMethod: composite primary key
            modelBuilder.Entity<ItemMethod>()
                .HasKey(im => new { im.ItemId, im.MethodId });
        }
    }
}
