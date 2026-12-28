using MedicalComplexMvc.Data;
using MedicalComplexMvc.Models;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Services;

/// <summary>
/// A doctor claims a shift and its appointment slots are generated from the assignment's consultation duration.
/// Concurrency: Shift.RowVersion is a concurrency token, so when two doctors claim the same shift the second UPDATE
/// affects 0 rows and EF throws DbUpdateConcurrencyException. Overlap, assignment dates and clinic status are checked
/// by trg_Shift_Integrity inside the same transaction.
/// </summary>
public sealed class ShiftBookingService(AppDbContext db, ICurrentUser me)
{
    public async Task BookAsync(long shiftId, CancellationToken ct = default)
    {
        if (me.Role != Roles.Doctor || me.DoctorId is null)
            throw new BusinessRuleException("Doctor access is required.");
        var doctorId = me.DoctorId.Value;

        var assignment = await db.DoctorClinicAssignments
            .FirstOrDefaultAsync(a => a.DoctorId == doctorId && a.EndDate == null && a.DeletedAt == null, ct)
            ?? throw new BusinessRuleException("You have no active clinic assignment.");

        var shift = await db.Shifts.FirstOrDefaultAsync(s => s.ShiftId == shiftId && s.DeletedAt == null, ct)
            ?? throw new BusinessRuleException("Shift not found.");

        if (shift.Status != "Available" || shift.AssignmentId != null)
            throw new BusinessRuleException("This shift is no longer available.");
        if (shift.ClinicId != assignment.ClinicId)
            throw new BusinessRuleException("You can only book shifts in your own clinic.");
        if (shift.StartDateTime <= DateTime.UtcNow)
            throw new BusinessRuleException("This shift has already started.");

        var duration = (int)assignment.ConsultationDurationMinutes;
        var minutes = (int)(shift.EndDateTime - shift.StartDateTime).TotalMinutes;
        if (minutes % duration != 0)
            throw new BusinessRuleException("The shift length ({0} min) must be a multiple of your consultation duration ({1} min).", minutes, duration);

        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var tx = ownsTransaction ? await db.Database.BeginTransactionAsync(ct) : null;

        shift.AssignmentId = assignment.AssignmentId;
        shift.ConsultationDurationMinutes = assignment.ConsultationDurationMinutes;
        shift.BookedAt = DateTime.UtcNow;
        shift.Status = "Booked";
        await db.SaveChangesAsync(ct);

        for (var i = 1; i <= minutes / duration; i++)
        {
            db.AppointmentSlots.Add(new AppointmentSlot
            {
                ShiftId = shift.ShiftId,
                SlotIndex = (short)i,
                StartDateTime = shift.StartDateTime.AddMinutes((i - 1) * duration),
                EndDateTime = shift.StartDateTime.AddMinutes(i * duration)
            });
        }
        await db.SaveChangesAsync(ct);

        if (tx is not null) await tx.CommitAsync(ct);
    }
}
