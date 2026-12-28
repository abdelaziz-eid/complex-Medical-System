using System.ComponentModel.DataAnnotations;

namespace MedicalComplexMvc.Models;

public class LoginViewModel
{
    [Required, Display(Name = "Complex code")] public string ComplexCode { get; set; } = "";
    [Required, Display(Name = "Username")] public string Username { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Password")] public string Password { get; set; } = "";
    [Required, RegularExpression("^(Owner|Doctor)$"), Display(Name = "Role")] public string Role { get; set; } = "Doctor";
    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(200), Display(Name = "Complex name")] public string ComplexName { get; set; } = "";
    [Required, RegularExpression("^[a-zA-Z0-9-]{3,50}$", ErrorMessage = "3-50 letters, digits or dashes."), Display(Name = "Complex code (used to sign in)")] public string ComplexCode { get; set; } = "";
    [Required, StringLength(500), Display(Name = "Address")] public string Address { get; set; } = "";
    [Required, Display(Name = "Time zone id")] public string TimeZoneId { get; set; } = "UTC";
    [Required, StringLength(100, MinimumLength = 3), Display(Name = "Owner username")] public string OwnerUsername { get; set; } = "";
    [Required, MinLength(10), DataType(DataType.Password), Display(Name = "Password")] public string OwnerPassword { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(OwnerPassword)), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
}

/// <summary>Shifts are entered in the complex's local time; the database stores UTC.</summary>
public class ShiftForm
{
    public long ShiftId { get; set; }
    [Required, Display(Name = "Clinic")] public int ClinicId { get; set; }
    [Required, DataType(DataType.Date), Display(Name = "Date")] public DateTime Date { get; set; } = DateTime.Today;
    [Required, DataType(DataType.Time), Display(Name = "Start")] public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    [Required, DataType(DataType.Time), Display(Name = "End")] public TimeSpan EndTime { get; set; } = new(13, 0, 0);
}

public class GenerateForm
{
    [Required, DataType(DataType.Date), Display(Name = "From")] public DateTime From { get; set; } = DateTime.Today;
    [Required, DataType(DataType.Date), Display(Name = "To")] public DateTime To { get; set; } = DateTime.Today.AddDays(13);
    [Display(Name = "Clinic (optional)")] public int? ClinicId { get; set; }
}

public class SlotRow
{
    public long SlotId { get; set; }
    [Display(Name = "Start")] public DateTime Start { get; set; }
    [Display(Name = "End")] public DateTime End { get; set; }
    public int DoctorId { get; set; }
    [Display(Name = "Doctor name")] public string DoctorName { get; set; } = "";
    [Display(Name = "Clinic name")] public string ClinicName { get; set; } = "";
    [Display(Name = "Is blocked")] public bool IsBlocked { get; set; }
    [Display(Name = "State")] public string State { get; set; } = "";
}

public class BookPage
{
    public int PatientId { get; set; }
    [Display(Name = "Patient name")] public string PatientName { get; set; } = "";
    public long? AppointmentId { get; set; }          // set when rescheduling
    [Display(Name = "Date")] public DateTime Date { get; set; }
    public int? DoctorId { get; set; }
    public List<SlotRow> Slots { get; set; } = new();
    public List<Models.Doctor> Doctors { get; set; } = new();
}

public class DashboardVm
{
    [Display(Name = "Patients")] public int Patients { get; set; }
    [Display(Name = "Doctors")] public int Doctors { get; set; }
    [Display(Name = "Today scheduled")] public int TodayScheduled { get; set; }      // not cancelled
    [Display(Name = "Today booked")] public int TodayBooked { get; set; }         // still to be seen
    [Display(Name = "Today completed")] public int TodayCompleted { get; set; }
    [Display(Name = "Today cancelled")] public int TodayCancelled { get; set; }
    public List<DayBar> Week { get; set; } = new();
    public List<UpcomingRow> Upcoming { get; set; } = new();
    public List<ClinicPerf> ClinicPerformance { get; set; } = new();
    public List<RecentVisit> RecentVisits { get; set; } = new();
}

public class DayBar { public string Label { get; set; } = ""; public int Scheduled { get; set; } public int Completed { get; set; } }
public class UpcomingRow { public int PatientId { get; set; } public DateTime Start { get; set; } public string PatientName { get; set; } = ""; public string DoctorName { get; set; } = ""; public string ClinicName { get; set; } = ""; }
public class ClinicPerf { public string Name { get; set; } = ""; public int Total { get; set; } public int Done { get; set; } }
public class RecentVisit { public int PatientId { get; set; } public string PatientName { get; set; } = ""; public DateTime When { get; set; } }

public class AppointmentRow
{
    public long AppointmentId { get; set; }
    [Display(Name = "Number")] public string Number { get; set; } = "";
    [Display(Name = "Status")] public string Status { get; set; } = "";
    public int PatientId { get; set; }
    [Display(Name = "Patient name")] public string PatientName { get; set; } = "";
    [Display(Name = "Start")] public DateTime Start { get; set; }
    [Display(Name = "End")] public DateTime End { get; set; }
    public int DoctorId { get; set; }
    [Display(Name = "Doctor name")] public string DoctorName { get; set; } = "";
    [Display(Name = "Clinic name")] public string ClinicName { get; set; } = "";
}

public class CompleteForm
{
    public long AppointmentId { get; set; }
    [Required, Display(Name = "Diagnosis")] public string Diagnosis { get; set; } = "";
    [Required, Display(Name = "Treatment")] public string Treatment { get; set; } = "";
    public AppointmentRow? Appointment { get; set; }
}

public class PatientPage
{
    public Patient Patient { get; set; } = new();
    public List<RelatedPerson> Related { get; set; } = new();
    public List<MedicalVisit> Visits { get; set; } = new();
    public List<AppointmentRow> Appointments { get; set; } = new();
    public List<MedicalAttachment> Attachments { get; set; } = new();
}

public record DoctorLine(string FullName, string Specialty, short ConsultationDurationMinutes);
