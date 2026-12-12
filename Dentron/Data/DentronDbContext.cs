using Microsoft.EntityFrameworkCore;
using Dentron.Models;


namespace Dentron.Data
{
    internal class DentronDbContext :DbContext
    {
        public DentronDbContext(DbContextOptions<DentronDbContext> options) : base(options) { }
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<Material> Materials => Set<Material>();
        public DbSet<MaterialMovement> MaterialMovements => Set<MaterialMovement>();
        public DbSet<MaterialAllocation> MaterialAllocations => Set<MaterialAllocation>();
        public DbSet<LabSettings> LabSettings => Set<LabSettings>();
        public DbSet<OrderNumberCounter> OrderNumberCounters => Set<OrderNumberCounter>();
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Doctor> Doctors => Set<Doctor>();
        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Work> Works => Set<Work>();
        public DbSet<Worker> Workers => Set<Worker>();
        public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
        public DbSet<OrderWork> OrderWorks => Set<OrderWork>();
        public DbSet<OrderHistory> OrderHistory => Set<OrderHistory>();
        public DbSet<ClientDoctor> ClientDoctors => Set<ClientDoctor>();
        public DbSet<ClientWorkPrice> ClientWorkPrices => Set<ClientWorkPrice>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var allocation = modelBuilder.Entity<MaterialAllocation>();
            allocation.HasOne(item => item.Receipt).WithMany().HasForeignKey(item => item.ReceiptId)
                .OnDelete(DeleteBehavior.Restrict);
            allocation.HasOne(item => item.Issue).WithMany().HasForeignKey(item => item.IssueId)
                .OnDelete(DeleteBehavior.Restrict);

            var settings = modelBuilder.Entity<LabSettings>();
            settings.Property(item => item.Id).ValueGeneratedNever();
            settings.ToTable(table => table.HasCheckConstraint("CK_LabSettings_Single", "\"Id\" = 1"));
            settings.HasOne<OrderStatus>().WithMany().HasForeignKey(item => item.DefaultOrderStatusId)
                .OnDelete(DeleteBehavior.Restrict);

            var counters = modelBuilder.Entity<OrderNumberCounter>();
            counters.Property(item => item.Id).ValueGeneratedNever();
            counters.Property(item => item.LastNumber).IsConcurrencyToken();
            counters.ToTable(table => table.HasCheckConstraint("CK_Counter_NonNegative", "\"LastNumber\" >= 0"));

            var statuses = modelBuilder.Entity<OrderStatus>();
            statuses.Property(status => status.SystemCode).HasMaxLength(32);
            statuses.HasIndex(status => status.SystemCode).IsUnique();

            var orders = modelBuilder.Entity<Order>();
            orders.Property(order => order.Version).IsConcurrencyToken();
            orders.HasOne(order => order.Client).WithMany(client => client.Orders)
                .HasForeignKey(order => order.ClientId).OnDelete(DeleteBehavior.Restrict);
            orders.HasOne(order => order.Doctor).WithMany(doctor => doctor.Orders)
                .HasForeignKey(order => order.DoctorId).OnDelete(DeleteBehavior.Restrict);
            orders.HasOne(order => order.Patient).WithMany(patient => patient.Orders)
                .HasForeignKey(order => order.PatientId).OnDelete(DeleteBehavior.Restrict);
            orders.HasOne(order => order.Status).WithMany(status => status.Orders)
                .HasForeignKey(order => order.StatusId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderWork>().HasOne(position => position.Work)
                .WithMany(work => work.OrderWorks).HasForeignKey(position => position.WorkId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
