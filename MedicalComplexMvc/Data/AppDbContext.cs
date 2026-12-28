using System.Data;
using MedicalComplexMvc.Models;
using MedicalComplexMvc.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MedicalComplexMvc.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser user) : DbContext(options)
{
    /// <summary>0 when nobody is signed in (login/registration), so tenant-filtered sets return nothing.</summary>
    public int CurrentComplexId => user.IsAuthenticated ? user.ComplexId : 0;

    public DbSet<MedicalComplex> MedicalComplexes => Set<MedicalComplex>();
    public DbSet<ComplexContact> ComplexContacts => Set<ComplexContact>();
    public DbSet<LocalAdmin> LocalAdmins => Set<LocalAdmin>();
    public DbSet<ComplexSequence> ComplexSequences => Set<ComplexSequence>();
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorAccount> DoctorAccounts => Set<DoctorAccount>();
    public DbSet<DoctorClinicAssignment> DoctorClinicAssignments => Set<DoctorClinicAssignment>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<RelatedPerson> RelatedPeople => Set<RelatedPerson>();
    public DbSet<ShiftTemplate> ShiftTemplates => Set<ShiftTemplate>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalVisit> MedicalVisits => Set<MedicalVisit>();
    public DbSet<MedicalAttachment> MedicalAttachments => Set<MedicalAttachment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ---- tables (schema med). Tables with triggers must be declared, otherwise EF's INSERT ... OUTPUT fails.
        b.Entity<MedicalComplex>().ToTable("MedicalComplex", "med");
        b.Entity<ComplexContact>().ToTable("ComplexContact", "med");
        b.Entity<LocalAdmin>().ToTable("LocalAdmin", "med");
        b.Entity<ComplexSequence>().ToTable("ComplexSequence", "med");
        b.Entity<Clinic>().ToTable("Clinic", "med");
        b.Entity<Doctor>().ToTable("Doctor", "med");
        b.Entity<DoctorAccount>().ToTable("DoctorAccount", "med");
        b.Entity<DoctorAvailability>().ToTable("DoctorAvailability", "med");
        b.Entity<Patient>().ToTable("Patient", "med");
        b.Entity<RelatedPerson>().ToTable("RelatedPerson", "med");
        b.Entity<MedicalAttachment>().ToTable("MedicalAttachment", "med");
        b.Entity<DoctorClinicAssignment>().ToTable("DoctorClinicAssignment", "med", t => t.HasTrigger("trg_DoctorClinicAssignment_Integrity"));
        b.Entity<ShiftTemplate>().ToTable("ShiftTemplate", "med", t => t.HasTrigger("trg_ShiftTemplate_Integrity"));
        b.Entity<Shift>().ToTable("Shift", "med", t => t.HasTrigger("trg_Shift_Integrity"));
        b.Entity<AppointmentSlot>().ToTable("AppointmentSlot", "med", t => t.HasTrigger("trg_AppointmentSlot_Integrity"));
        b.Entity<Appointment>().ToTable("Appointment", "med", t => t.HasTrigger("trg_Appointment_Integrity"));
        b.Entity<MedicalVisit>().ToTable("MedicalVisit", "med", t =>
        {
            t.HasTrigger("trg_MedicalVisit_Integrity");
            t.HasTrigger("trg_MedicalVisit_PreventDelete");
        });

        // ---- tenant isolation: every query on a tenant table is filtered by the signed-in ComplexId.
        b.Entity<ComplexContact>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<Clinic>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<Doctor>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<DoctorAccount>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<DoctorClinicAssignment>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<DoctorAvailability>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<Patient>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<RelatedPerson>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<ShiftTemplate>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<Shift>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<AppointmentSlot>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<Appointment>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<MedicalVisit>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);
        b.Entity<MedicalAttachment>().HasQueryFilter(e => e.ComplexId == CurrentComplexId);

        // ---- relationships (composite FKs with ComplexId, as in the database). Used for reading with LINQ only.
        b.Entity<DoctorAccount>().HasOne(x => x.Doctor).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.DoctorId }).HasPrincipalKey(d => new { d.ComplexId, d.DoctorId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<DoctorClinicAssignment>().HasOne(x => x.Doctor).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.DoctorId }).HasPrincipalKey(d => new { d.ComplexId, d.DoctorId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<DoctorClinicAssignment>().HasOne(x => x.Clinic).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.ClinicId }).HasPrincipalKey(c => new { c.ComplexId, c.ClinicId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<DoctorAvailability>().HasOne(x => x.Doctor).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.DoctorId }).HasPrincipalKey(d => new { d.ComplexId, d.DoctorId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<ShiftTemplate>().HasOne(x => x.Clinic).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.ClinicId }).HasPrincipalKey(c => new { c.ComplexId, c.ClinicId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Shift>().HasOne(x => x.Clinic).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.ClinicId }).HasPrincipalKey(c => new { c.ComplexId, c.ClinicId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Shift>().HasOne(x => x.Template).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.ShiftTemplateId }).HasPrincipalKey(t => new { t.ComplexId, t.ShiftTemplateId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Shift>().HasOne(x => x.Assignment).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.AssignmentId }).HasPrincipalKey(a => new { a.ComplexId, a.AssignmentId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<AppointmentSlot>().HasOne(x => x.Shift).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.ShiftId }).HasPrincipalKey(s => new { s.ComplexId, s.ShiftId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Appointment>().HasOne(x => x.Patient).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.PatientId }).HasPrincipalKey(p => new { p.ComplexId, p.PatientId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Appointment>().HasOne(x => x.Slot).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.SlotId }).HasPrincipalKey(s => new { s.ComplexId, s.SlotId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<MedicalVisit>().HasOne(x => x.Patient).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.PatientId }).HasPrincipalKey(p => new { p.ComplexId, p.PatientId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<MedicalVisit>().HasOne(x => x.Doctor).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.DoctorId }).HasPrincipalKey(d => new { d.ComplexId, d.DoctorId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<MedicalVisit>().HasOne(x => x.Appointment).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.AppointmentId }).HasPrincipalKey(a => new { a.ComplexId, a.AppointmentId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<MedicalAttachment>().HasOne(x => x.Patient).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.PatientId }).HasPrincipalKey(p => new { p.ComplexId, p.PatientId }).OnDelete(DeleteBehavior.NoAction);
        b.Entity<MedicalAttachment>().HasOne(x => x.Visit).WithMany()
            .HasForeignKey(x => new { x.ComplexId, x.VisitId }).HasPrincipalKey(v => new { v.ComplexId, v.VisitId }).OnDelete(DeleteBehavior.NoAction);

        // ---- columns whose value comes from a database default
        foreach (var entityType in b.Model.GetEntityTypes())
            foreach (var name in new[] { "CreatedAt", "UploadedAt", "CompletedAt" })
                if (entityType.FindProperty(name) is not null)
                    b.Entity(entityType.ClrType).Property(name).HasDefaultValueSql("SYSUTCDATETIME()");
    }

    // ---------------------------------------------------------------------------------------------
    // Cross-cutting rules applied to every SaveChanges:
    //   * Added tenant rows get the signed-in ComplexId; modifying/deleting another tenant's row is refused.
    //   * Delete on an entity with DeletedAt becomes a soft delete (medical history is never physically removed).
    //   * UpdatedAt is stamped on modified rows.
    // ---------------------------------------------------------------------------------------------
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyConventions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyConventions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyConventions()
    {
        ChangeTracker.DetectChanges();
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            if (user.IsAuthenticated && entry.Entity is not MedicalComplex && entry.Metadata.FindProperty("ComplexId") is not null)
            {
                var complexId = entry.Property("ComplexId");
                var current = (int)complexId.CurrentValue!;
                if (entry.State == EntityState.Added && current == 0) complexId.CurrentValue = CurrentComplexId;
                else if (current != CurrentComplexId) throw new BusinessRuleException("Access to another medical complex's data is not allowed.");
            }

            if (entry.State == EntityState.Deleted && entry.Metadata.FindProperty("DeletedAt") is not null)
            {
                entry.State = EntityState.Unchanged;
                entry.Property("DeletedAt").CurrentValue = now;
            }

            if (entry.State == EntityState.Modified && entry.Metadata.FindProperty("UpdatedAt") is not null)
                entry.Property("UpdatedAt").CurrentValue = now;
        }
    }

    /// <summary>Atomically takes the next per-complex number (patient / appointment). Call inside a transaction.</summary>
    public async Task<long> NextNumberAsync(string sequenceName, CancellationToken ct = default)
    {
        await Database.OpenConnectionAsync(ct);
        try
        {
            await using var cmd = Database.GetDbConnection().CreateCommand();
            cmd.Transaction = Database.CurrentTransaction?.GetDbTransaction();
            cmd.CommandText = "UPDATE med.ComplexSequence SET NextValue = NextValue + 1 OUTPUT DELETED.NextValue " +
                              "WHERE ComplexId = @c AND SequenceName = @n";
            var c = cmd.CreateParameter(); c.ParameterName = "@c"; c.DbType = DbType.Int32; c.Value = CurrentComplexId; cmd.Parameters.Add(c);
            var n = cmd.CreateParameter(); n.ParameterName = "@n"; n.DbType = DbType.String; n.Value = sequenceName; cmd.Parameters.Add(n);
            var value = await cmd.ExecuteScalarAsync(ct);
            return value is null
                ? throw new BusinessRuleException("Numbering is not configured for this medical complex.")
                : Convert.ToInt64(value);
        }
        finally
        {
            await Database.CloseConnectionAsync();
        }
    }
}
