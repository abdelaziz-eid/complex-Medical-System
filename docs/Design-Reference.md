# Design reference (Figma Make: "Medical Complex Management System")

Read from the Make source (`App.tsx`, `index.css`) of file `KaTbwJ6baGvJRSBKFCRdAz`. What was extracted and used:

* **Tokens**: navy `#0b2038` sidebar gradient, teal `#0f9f95` primary, blue `#3578c6`, purple `#7466c6`, amber `#d8963f`,
  ink `#17263a`, muted `#718096`, line `#e5eaf0`, surface `#f5f7fa`, card radius 11px, soft shadow.
* **Fonts**: DM Sans (English) and Noto Sans Arabic (Arabic).
* **Shell**: 248px fixed sidebar (brand, grouped nav with teal active state, user box with sign-out), 72px sticky header
  (search, language switch, user chip), content max-width 1600, mobile off-canvas sidebar.
* **Components**: stat cards with coloured icon tiles, appointment bar chart, upcoming-appointment list with time rail,
  activity list with avatars, clinic performance progress bars, status chips, primary/secondary buttons, tables, two-panel login.

Implemented from it (`wwwroot/css/site.css`, `Views/Shared/_Layout.cshtml`, `Account/Login`, `Home/Index`). The existing
Bootstrap pages are themed through Bootstrap variables so they match until they are rebuilt screen by screen.

## Design widgets that have no data source (not faked)
| Widget in the design | Why it is not shown |
|---|---|
| Revenue card / revenue report | The database has no billing or payment data |
| Patient satisfaction / ratings | No ratings table |
| Prescriptions screen | No prescription table (would be new: see DB proposal) |
| Notifications bell | No notification table (new) |
| Users, Roles & Permissions, Audit logs, System settings | Need the new account/audit tables (see DB proposal) |

## Not in the Figma file
The design covers the staff/management shell and the sign-in page only. **There are no Patient Portal screens**
(register, medical profile, browse complexes, doctors, booking, my appointments...) and no System Admin screens beyond the
generic users/settings pages. They will be built in the same visual language unless you send additional designs.
