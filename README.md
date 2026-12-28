# Medical Complex Management System

A comprehensive, multilingual healthcare management platform designed to manage medical complexes, clinics, doctors, patients, appointments, medical records, prescriptions, billing, and administrative operations through a unified system.

The system aims to provide a secure, scalable, and user-friendly experience for patients, doctors, receptionists, medical complex administrators, and system administrators.

---

## 1. Project Overview

The Medical Complex Management System is designed to digitize and simplify daily healthcare operations.

It provides role-based dashboards and dedicated interfaces for different users, allowing each user to access the features and information relevant to their responsibilities.

The application supports multiple medical complexes and is designed with centralized patient accounts, secure medical data access, and multilingual user interfaces.

## 2. Main Objectives

- Centralize medical complex management.
- Simplify patient registration and appointment booking.
- Manage doctors, specialties, clinics, and working schedules.
- Maintain organized patient medical records.
- Provide secure access to sensitive healthcare information.
- Support communication between patients and medical staff.
- Manage prescriptions, invoices, and payments.
- Provide administrative dashboards and reports.
- Support Arabic and English with complete RTL/LTR layouts.

## 3. User Roles

The system is designed to support the following roles:

| Role | Description |
|---|---|
| Patient | Manages personal information, appointments, and medical history. |
| Doctor | Manages appointments, consultations, diagnoses, and prescriptions. |
| Receptionist | Handles patient registration, appointments, and check-ins. |
| Complex Admin | Manages a medical complex, its staff, clinics, and operations. |
| System Admin | Manages the overall platform, medical complexes, users, and system settings. |

Access is controlled through role-based permissions and additional resource-level authorization.

## 4. Main Features

### 4.1 Administration Dashboard

- Overview of medical complex operations.
- Appointment statistics.
- Upcoming appointments.
- Monthly clinic performance.
- Recent medical visits.
- Administrative reports.
- Operational insights based on actual database records.

### 4.2 Patient Management

- Patient registration and profile management.
- Centralized patient accounts.
- Medical history management.
- Patient consent and data-sharing preferences.
- Medical document management.
- Patient records across supported medical complexes.

### 4.3 Patient Portal

- Patient dashboard.
- Personal profile.
- Medical history.
- Doctors and specialties directory.
- Appointment booking.
- Upcoming and previous appointments.
- Visit history.
- Prescriptions.
- Invoices and payment information.
- Notifications.
- Account settings and consent management.

### 4.4 Doctor Management

- Doctor profiles.
- Medical specialties.
- Clinic assignments.
- Availability and working schedules.
- Appointment management.
- Patient consultations.
- Medical diagnoses.
- Medical notes.
- Prescription management.

### 4.5 Appointment Management

- Appointment scheduling.
- Doctor availability management.
- Shift management.
- Appointment slot generation.
- Booking and cancellation.
- Appointment status tracking.
- Prevention of conflicting bookings.

### 4.6 Medical Records

- Medical visits.
- Diagnoses.
- Patient-provided medical history.
- Allergies and chronic conditions.
- Current medications.
- Previous surgeries.
- Family medical history.
- Medical attachments.
- Vital signs.

Patient-entered health information is kept separate from professional medical diagnoses and clinical documentation.

### 4.7 Billing and Financial Management

Designed to support:

- Patient invoices.
- Medical service charges.
- Payment tracking.
- Revenue reports.
- Financial summaries.

Financial figures must be calculated from actual database transactions.

### 4.8 Notifications

Designed to support:

- Appointment notifications.
- Booking confirmations.
- Appointment reminders.
- Administrative notifications.
- Patient-related updates.

### 4.9 System Administration

- Medical complex management.
- Branch management.
- User management.
- Role and permission management.
- System configuration.
- Audit log monitoring.
- Platform-wide reporting.

---

## 5. Technology Stack

The project is designed around the following technologies. Confirm the actual versions and installed dependencies in the project files before deployment.

### Backend

- ASP.NET Core MVC / Web API
- C#
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity or the project's configured authentication solution

### Frontend

- Razor Views / ASP.NET Core MVC
- HTML5
- CSS3
- JavaScript
- Bootstrap
- Responsive UI components

### Design

- Figma design reference
- DM Sans
- Noto Sans Arabic
- Shared design tokens
- Responsive layouts
- RTL/LTR support

### Database

- Microsoft SQL Server
- Entity Framework Core Code First
- Database migrations
- Relational data modeling

---

## 6. Architecture

The application follows a structured architecture that separates user interfaces, business logic, data access, and database entities.

```text
MedicalComplexMvc-v2/
│
├── Controllers/
│   ├── Authentication
│   ├── Dashboard
│   ├── Patients
│   ├── Doctors
│   ├── Appointments
│   └── Administration
│
├── Models/
│   ├── Entities
│   ├── ViewModels
│   └── DTOs
│
├── Data/
│   ├── ApplicationDbContext
│   ├── Configurations
│   └── Migrations
│
├── Services/
│   ├── Patient Services
│   ├── Appointment Services
│   ├── Medical Record Services
│   └── Notification Services
│
├── Views/
│   ├── Shared
│   ├── Dashboard
│   ├── Patients
│   ├── Doctors
│   ├── Appointments
│   └── Account
│
├── Resources/
│   ├── SharedResource.resx
│   └── SharedResource.ar.resx
│
├── wwwroot/
│   ├── css/
│   ├── js/
│   ├── images/
│   └── fonts/
│
├── docs/
│   └── DB-Upgrade-Proposal.md
│
├── appsettings.json
└── README.md
```

*The structure above is a conceptual reference. The actual directory structure may differ.*

---

## 7. Database Design

The system uses an Entity Framework Core Code First approach.

The database is managed through C# entities, Fluent API configurations, and EF Core migrations.

Core database domains include:

- Medical complexes and branches.
- Departments and specialties.
- Users, roles, and permissions.
- Patient accounts and patient records.
- Doctors and availability.
- Shifts and appointment slots.
- Medical appointments.
- Medical visits and diagnoses.
- Patient health entries.
- Medical attachments.
- Prescriptions and medications.
- Invoices and payments.
- Notifications.
- Audit logs.
- Refresh tokens.

### Important Database Principles

- Use Code First rather than Database First.
- Maintain referential integrity.
- Apply appropriate indexes and unique constraints.
- Protect patient information.
- Enforce medical complex data isolation.
- Use migrations for schema changes.
- Avoid destructive migrations.
- Create backups before database upgrades.
- Provide rollback plans for database changes.

---

## 8. Localization and Language Support

The application supports:

- Arabic as the default language.
- English as an alternative language.
- RTL layout for Arabic.
- LTR layout for English.
- Language switching from the interface.
- Persistent language preferences.
- Localized validation messages.
- Localized navigation, forms, tables, notifications, and dashboards.

Localization resources are maintained through `.resx` files.

All new pages and components should support both languages from the beginning.

---

## 9. Installation and Setup

### Prerequisites

Install the following tools:

- .NET SDK compatible with the project's target framework.
- Microsoft SQL Server.
- SQL Server Management Studio (SSMS), optional but recommended.
- Visual Studio or Visual Studio Code.
- Git.

### Step 1: Clone the Repository

```bash
git clone <repository-url>
cd MedicalComplexMvc-v2
```

### Step 2: Restore Dependencies

```bash
dotnet restore
```

### Step 3: Configure the Database

Update the connection string in `appsettings.json` or use environment-specific configuration.

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MedicalComplexDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Use appropriate credentials and secure configuration for production environments.

### Step 4: Apply Entity Framework Migrations

If migrations already exist:

```bash
dotnet ef database update
```

If the project does not have an initial migration and the database model is ready:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Do not create a new initial migration if the project already contains migration history.

### Step 5: Build the Project

```bash
dotnet build
```

### Step 6: Run the Application

```bash
dotnet run
```

Open the local URL displayed in the terminal.

---

## 10. Configuration

Important configuration values may include:

| Setting | Purpose |
|---|---|
| DefaultConnection | SQL Server connection string |
| ASP.NET Core environment | Development or Production |
| Authentication settings | Authentication and session configuration |
| Localization settings | Supported languages and default culture |
| Logging settings | Application logging |
| Notification settings | Notification provider configuration |

Never commit production passwords, API keys, or private credentials to source control.

---

## 11. Security

Healthcare information requires strong security controls.

The system should implement:

- Authentication and authorization.
- Role-based and resource-level access control.
- Medical complex data isolation.
- Secure password handling.
- Protection against common web vulnerabilities.
- Input validation and server-side verification.
- Audit logging for sensitive medical record access.
- Secure file upload and download handling.
- Patient consent management.
- Secure session and token management.
- HTTPS in production.

Doctors should only access patient records when an authorized treatment relationship and applicable access requirements are satisfied.

Emergency access should be restricted, justified, logged, and reviewed.

---

## 12. Development Guidelines

When extending the project:

1. Review existing architecture before changing files.
2. Follow existing naming conventions.
3. Keep business logic out of controllers and views.
4. Use services for reusable business operations.
5. Use DTOs and ViewModels where appropriate.
6. Keep database entities separate from presentation models.
7. Use EF Core migrations for schema changes.
8. Support Arabic and English in every new page.
9. Follow the Figma design system.
10. Ensure responsive behavior.
11. Validate permissions on the server.
12. Add tests for important business rules.
13. Do not use fake data for production dashboards.
14. Document new modules and configuration changes.

---

## 13. Testing

Before releasing a new version, verify:

- Successful application build.
- Database connectivity.
- Database migrations.
- Authentication and authorization.
- Patient registration.
- Doctor and staff management.
- Appointment booking and cancellation.
- Appointment conflict prevention.
- Medical record access restrictions.
- Patient consent handling.
- Role and permission enforcement.
- Arabic RTL and English LTR layouts.
- Responsive behavior.
- Dashboard calculations.
- Error handling and validation.
- Audit log generation.

---

## 14. Current Development Status

The project is being developed in multiple stages.

| Area | Status |
|---|---|
| Initial Figma-based layout | Initial implementation |
| Login page design | Initial implementation |
| Dashboard | Initial implementation with database-driven data |
| Arabic and English localization | Partially implemented |
| Patient management | Existing functionality under review |
| Patient Portal | Requires implementation and testing |
| System Admin Dashboard | Requires implementation and testing |
| Doctor interface | Requires implementation and testing |
| Receptionist interface | Requires implementation and testing |
| Billing and payments | Requires implementation and testing |
| Prescriptions | Requires implementation and testing |
| Notifications | Requires implementation and testing |
| Database upgrades | Proposal and implementation pending review |
| Full application build | Not yet verified |
| End-to-end testing | Pending |

**Important:** Features listed as planned or pending must not be considered production-ready until implemented and tested.

---

## 15. Future Improvements

Potential future enhancements include:

- Online payment gateway integration.
- SMS and email notifications.
- Advanced reporting and analytics.
- Medical document management.
- Laboratory integration.
- Pharmacy integration.
- Telemedicine support.
- Mobile patient application.
- Multi-branch operational reporting.
- Backup and disaster recovery automation.

---

## 16. Project Goals

The final goal is to deliver a complete, secure, responsive, and multilingual medical management platform that:

- Provides a unified experience for patients and healthcare professionals.
- Supports multiple medical complexes.
- Uses a consistent Figma-based design system.
- Supports Arabic and English throughout the application.
- Provides reliable database-driven functionality.
- Protects sensitive patient information.
- Supports future expansion and integration.

---

**Project Name:** Medical Complex Management System  
**Repository/Folder:** MedicalComplexMvc-v2  
**Primary Language:** Arabic  
**Additional Language:** English  
**Architecture:** ASP.NET Core MVC with Entity Framework Core Code First  
**Database:** Microsoft SQL Server  
**Status:** Under Development
