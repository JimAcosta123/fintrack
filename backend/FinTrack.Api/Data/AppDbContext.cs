using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Budget> Budgets => Set<Budget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Name).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<Category>(e =>
        {
            // NOCASE: "Comida" y "comida" se consideran el mismo nombre (comparaciones e indice unico)
            e.Property(c => c.Name).HasMaxLength(60).IsRequired().UseCollation("NOCASE");
            // Un usuario no puede repetir nombres de categoria
            e.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
            e.HasOne(c => c.User).WithMany(u => u.Categories).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.Property(t => t.Amount).HasPrecision(14, 2);
            e.Property(t => t.Description).HasMaxLength(200);
            e.HasIndex(t => new { t.UserId, t.Date });
            // No se puede borrar una categoria que tenga movimientos
            e.HasOne(t => t.Category).WithMany(c => c.Transactions).HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.User).WithMany(u => u.Transactions).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.Property(b => b.Amount).HasPrecision(14, 2);
            // Un presupuesto por categoria (relacion 1 a 1); al borrar la categoria se borra su presupuesto
            e.HasIndex(b => b.CategoryId).IsUnique();
            e.HasIndex(b => b.UserId);
            e.HasOne(b => b.Category).WithOne(c => c.Budget).HasForeignKey<Budget>(b => b.CategoryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.User).WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
