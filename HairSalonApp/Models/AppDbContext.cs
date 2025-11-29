using Microsoft.EntityFrameworkCore;

namespace HairSalonApp.Models
{
    public class AppDbContext : DbContext
    {
        public DbSet<Customer> Customer { get; set; }
        public DbSet<HairDesigner> HairDesigner { get; set; }
        public DbSet<HairReservation> HairReservation { get; set; }
        public DbSet<ServiceMenu> ServiceMenu { get; set; }
        public DbSet<DesignerService> DesignerService { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // DB연결 문자열
            string connectionString = "Server=127.0.0.1; Port=3306; Database=HairSalonDB; Uid=root; Pwd=R.ladnwnd1;";
            optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Table name mapping to lowercase
            modelBuilder.Entity<Customer>().ToTable("customer");
            modelBuilder.Entity<HairDesigner>().ToTable("hairdesigner");
            modelBuilder.Entity<HairReservation>().ToTable("hairreservation");
            modelBuilder.Entity<ServiceMenu>().ToTable("servicemenu");
            modelBuilder.Entity<DesignerService>().ToTable("designerservice");

            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasIndex(e => e.Phone).IsUnique();
                entity.Property(e => e.RegisteredDate)
                      .HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.Property(e => e.Point)
                      .HasDefaultValue(0);
            });

            modelBuilder.Entity<ServiceMenu>(entity =>
            {
                entity.HasIndex(e => e.ServiceName).IsUnique();
            });

            modelBuilder.Entity<HairReservation>(entity =>
            {
                entity.Property(e => e.Status)
                      .HasDefaultValue("Booked");
            });

            // Configure composite key for DesignerService
            modelBuilder.Entity<DesignerService>()
                .HasKey(ds => new { ds.DesignerId, ds.ServiceId });

            // Configure relationships

            // HairDesigner to DesignerService (One-to-Many)
            modelBuilder.Entity<HairDesigner>()
                .HasMany(d => d.DesignerService)
                .WithOne(ds => ds.HairDesigner)
                .HasForeignKey(ds => ds.DesignerId);

            // ServiceMenu to DesignerService (One-to-Many)
            modelBuilder.Entity<ServiceMenu>()
                .HasMany(sm => sm.DesignerService)
                .WithOne(ds => ds.ServiceMenu)
                .HasForeignKey(ds => ds.ServiceId);

            // HairReservation relationships
            modelBuilder.Entity<HairReservation>()
                .HasOne(hr => hr.Customer)
                .WithMany(c => c.HairReservation)
                .HasForeignKey(hr => hr.CustomerId);

            modelBuilder.Entity<HairReservation>()
                .HasOne(hr => hr.HairDesigner)
                .WithMany(d => d.HairReservation)
                .HasForeignKey(hr => hr.DesignerId);
        }
    }
}