using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MedicalComplexMvc.Services;

/// <summary>Turns database errors into messages that are safe to show (no table or index names).</summary>
public static class SqlMessages
{
    public static string Friendly(DbUpdateException ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            if (e is not SqlException sql) continue;
            foreach (SqlError err in sql.Errors)
            {
                // Messages raised by our med.trg_* triggers (THROW 50101-50160) are written for users.
                if (err.Number is >= 50101 and <= 50160) return err.Message;
                switch (err.Number)
                {
                    case 2601 or 2627: return Unique(err.Message);
                    case 547: return Constraint(err.Message);
                    case 1205: return "The system is busy. Please try again.";
                }
            }
        }
        return "The operation could not be completed.";
    }

    private static string Unique(string m)
    {
        if (m.Contains("UX_Appointment_ActiveSlot")) return "This slot has just been booked by someone else.";
        if (m.Contains("UX_Patient_Complex_Phone")) return "A patient with this phone number already exists.";
        if (m.Contains("UX_Patient_Complex_Email")) return "A patient with this email already exists.";
        if (m.Contains("UX_Clinic_Complex_Code")) return "A clinic with this code already exists.";
        if (m.Contains("UQ_DoctorAccount_Complex_Username")) return "This username is already taken.";
        if (m.Contains("UX_Doctor_Complex_LicenseNumber")) return "A doctor with this license number already exists.";
        if (m.Contains("UX_Shift_Clinic_Date_Number")) return "That shift position was just taken. Please retry.";
        if (m.Contains("UX_Shift_Template_Date")) return "A shift for this template and date already exists.";
        if (m.Contains("UX_DoctorAvailability_Doctor_Date")) return "You already declared availability for that date.";
        if (m.Contains("UQ_ShiftTemplate")) return "An identical shift template already exists.";
        if (m.Contains("UQ_MedicalComplex_Code")) return "This complex code is already in use.";
        if (m.Contains("UQ_ComplexContact")) return "This contact already exists.";
        return "A record with the same unique value already exists.";
    }

    private static string Constraint(string m)
    {
        if (m.Contains("CK_Shift_Duration")) return "The shift length must be a multiple of the consultation duration.";
        if (m.Contains("FOREIGN KEY") || m.Contains("REFERENCE")) return "This record is referenced by other records, or a referenced record does not exist.";
        return "The data violates a database rule (check the values entered).";
    }
}
