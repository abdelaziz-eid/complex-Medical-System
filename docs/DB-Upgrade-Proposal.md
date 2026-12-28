# Database upgrade proposal (NOT applied; scripts follow after your approval)

Keep as they are: MedicalComplex, ComplexContact, LocalAdmin, Clinic, Doctor, DoctorAccount, DoctorClinicAssignment,
DoctorAvailability, ShiftTemplate, Shift, AppointmentSlot, Appointment, MedicalVisit, MedicalAttachment, RelatedPerson,
ComplexSequence, and all 7 triggers. Today `Patient` belongs to ONE complex, which blocks a patient portal and a single
central medical history. Proposed additions (each justified; no duplicates of existing tables):

| New object | Purpose |
|---|---|
| `PatientAccount` | Global patient identity and sign-in (email unique system-wide, phone, password hash, lockout, preferred language). |
| `Patient.PatientAccountId` (nullable FK) + filtered unique (ComplexId, PatientAccountId) | Links the per-complex patient record to the account, so one person has one record per complex but one account. Existing patients stay unlinked and keep working. |
| `PatientHealthEntry` | ONE table for everything the patient enters (chronic disease, past illness, allergy, medication, surgery, family history, note) with `EntryType`, dates, `Source='Patient'`, soft delete. Central per person, separate from doctor visits. |
| `PatientDocument` | Documents uploaded by the patient to the central file (metadata only; files stay outside wwwroot). `MedicalAttachment` stays for doctor/visit files. |
| `PatientConsent` | Which complex/doctor the patient allows to see the central file, with grant and revoke times. |
| `MedicalRecordAuditLog` | Append-only access/change log (who, what, which patient, when, IP). A trigger blocks UPDATE and DELETE. |
| `SystemAdminAccount` | Sign-in for the platform administrator (the "System Admin Portal"). |
| `Notification` (later) | Only if you want the bell in the design. |

Doctor access rule proposed: a doctor may open a patient's central file only with a **treatment relationship** (an
appointment with that doctor that is not cancelled, or a visit by that doctor) in a complex the patient has consented to;
every access is written to `MedicalRecordAuditLog`. This replaces today's "any doctor of the complex sees every patient".
Roles stay fixed (Patient, Doctor, ComplexOwner, SystemAdmin) and are enforced with policies; dynamic Role/Permission tables
are only needed if you want editable roles and staff accounts (receptionist etc.) - your decision.

Language support needs no new tables for UI text (resx files). Complex/clinic descriptions typed by users stay in one
language unless you want optional `...Ar` columns.

Each script will ship with a rollback script and must first run on a development copy.
