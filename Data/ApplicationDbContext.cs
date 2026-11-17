using InventorySystem.Models;
using Microsoft.AspNetCore.Http.Features;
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
            // MUST stay first — this builds all the Identity tables
            base.OnModelCreating(modelBuilder);

            // Every relationship is Restricted: database refuses to delete a parent row
            modelBuilder.Entity<Item>()
                .HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Item>()
                .HasOne(i => i.AddedBy)
                .WithMany()
                .HasForeignKey( i => i.AddedById)
                .OnDelete(DeleteBehavior.Restrict);

           
            // ItemMethod: composite primary key
            modelBuilder.Entity<ItemMethod>()
                .HasKey(im => new { im.ItemId, im.MethodId });

            modelBuilder.Entity<ItemMethod>()
                .HasOne(im => im.Item)
                .WithMany(i => i.ItemMethods)
                .HasForeignKey(im => im.ItemId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ItemMethod>()
                .HasOne(im => im.Method)
                .WithMany(i => i.ItemMethods)
                .HasForeignKey(im => im.MethodId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        // --No delete rule: enforced on every save ---
        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            BlockDeletes();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default  )
        {
            BlockDeletes();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void BlockDeletes()
        {
            var blocked = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Deleted &&
                            (e.Entity is Item || e.Entity is Category ||
                            e.Entity is Method || e.Entity is ApplicationUser))
                .Select(e => e.Entity.GetType().Name)
                .Distinct()
                .ToList();

            if (blocked.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Deleting {string.Join(", ", blocked)} records is not allowed. " +
                    "Set Isactive = False instead.");
            }
        }
    }
}
