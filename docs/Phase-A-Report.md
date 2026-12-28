# Phase A report - Arabic/English on every existing page + unified design

## Files changed
* **Views (all 40+ existing pages)**: every visible text now goes through `@L["..."]` (shared resource `SharedResource`): titles, table headers,
  buttons, labels, placeholders, confirmation dialogs, empty states, statuses (Active, Booked, Completed...), day names (from the culture).
  Option values posted to the server stay English; only the displayed text is translated.
* **Controllers / services**: `AppController.T()` translates every success message, validation message and business-rule error;
  `BusinessRuleException` now carries a key + arguments so messages with numbers translate too; `BusinessExceptionFilter` translates too.
  Database trigger messages (`50101-50160`) and constraint messages are translated through the same resource file.
* **Models**: entity and form labels got `[Display(Name=...)]`, so labels and validation messages are translated.
* **Resources**: `Resources/SharedResource.resx` (English) and `SharedResource.ar.resx` (Arabic), 460 keys.
* **Design**: `wwwroot/css/site.css` now styles every list, form, details, toolbar, empty state, error state and loading state
  like the reference (cards, chips, tables, buttons); `site.js` adds a loading spinner and blocks double submit.
* **New**: `Home/Status` (403/404/500 pages in both languages), `Shared/Error` redesigned, `Language/Set`.

## Completed
Translation of all existing pages and messages, RTL/LTR, shared page patterns, empty/error/loading states, status pages.

## Still to do in this phase (needs you to look at the screens)
* Visual polish page by page against the Figma screens; I could not open the app, so spacing issues in RTL are expected.
* Dates and numbers use the culture format (Western digits). Arabic-Indic digits are not forced.

## Next phases (not started): B accounts/roles/audit/PatientAccount, C patient portal, D doctor pages + prescriptions,
E reception, F billing/payments/revenue, G notifications + system admin.

## Defaults I will use for phases B-G unless you correct them
* "Branches": no separate branch concept; the system admin manages complexes.
* Price: consultation fee per doctor, currency set per complex, no taxes at first; payments recorded manually (cash/card at reception).
* Prescriptions: structured lines (drug, dose, frequency, duration) typed by the doctor, printable page; no drug catalogue.
* Rooms: a simple list per clinic, optional on shifts; no room scheduling.
* Specialties: a managed list (Arabic + English names) created from the admin screen, no preloaded data.
* Roles: a fixed permission catalogue in code; roles editable per complex (owner, doctor, receptionist built in).
* Email: written to the log in development until you give me an SMTP provider. SMS is excluded as you asked.
* Check-in: a `CheckedInAt` column on appointments (no new status, so the existing constraints and triggers stay valid).
