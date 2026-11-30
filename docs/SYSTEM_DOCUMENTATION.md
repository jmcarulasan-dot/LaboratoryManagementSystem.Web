# Laboratory Management System (LMS) — System Documentation

- **Purpose:** Manage ACLC College of Mandaue computer laboratories, student access, vouchers, sessions, and related administration.
- **Documentation checked:** 22 October 2026. This describes the checked-out LMS API, admin web, and Flutter student app repositories. Compare with newer branches before treating it as a release specification.
- **Repositories:** API: `LaboratoryManagementSystem.API`; admin website: `LaboratoryManagementSystem.Web`; Flutter student app: `LaboratoryManagementSystem.Mobile-GitHub`.

## System structure

- **LMS API:** ASP.NET Core Web API on .NET 8. It authenticates users, enforces roles, applies business rules, and reads or writes SQL Server data through Dapper and stored procedures.
- **Admin website:** Blazor WebAssembly with MudBlazor. It provides the browser-based administration portal and sends API requests; it does not connect directly to SQL Server.
- **Student app:** Flutter app. It can run on a phone or in Chrome as Flutter Web. It provides student sign-in and lab account functions; it sends API requests and does not connect directly to SQL Server.
- **Database:** SQL Server database named `Laboratory Management System`. The API repository contains the schema and stored procedures in `SQL/script.sql`.
- **Authentication:** The API returns short-lived sign-in challenges before issuing a JWT. Protected API requests use `Authorization: Bearer <token>` and the API checks the token role.

## Users and permissions

- **Administrator:** Signs in with Company ID and password, then verifies or enrolls an authenticator. Manages staff and student accounts, student registrations, rooms, PCs, vouchers, sessions, reports, audit logs, notifications, profile, and password/security settings.
- **Student:** Signs in with student number and password, then verifies or enrolls an authenticator. Views their profile, available lab PCs, vouchers, sessions, and notifications; starts and ends their own lab sessions.
- **Unauthenticated visitor:** Can submit a student registration request and can start the login process. The visitor cannot use protected management or student endpoints.
- **Role boundary:** Admin endpoints require the `Admin` role; student endpoints require the `Student` role. The API, rather than browser navigation, is the authority for permission checks.

## Main workflows

### Administrator sign-in and MFA

- **1.** The admin website submits Company ID and password to `POST /api/login/admin`.
- **2.** If the credentials are valid, the API returns a five-minute MFA challenge. On first sign-in it also returns an authenticator setup QR code and setup URI.
- **3.** The administrator scans the QR code in an authenticator app and enters its current six-digit code.
- **4.** The website submits the challenge token and code to `POST /api/login/verify-mfa`.
- **5.** After successful verification, the API returns the admin profile and JWT. The web app stores the token for protected requests.
- **6.** If an authenticator is reset, the next successful password sign-in requires authenticator enrollment again.

### Staff account management

- **1.** An authenticated admin opens **Staff accounts** and enters Company ID, name, Gmail address, temporary password, and school or employee ID proof.
- **2.** The web client sends the account details and proof to the admin API. The list supports viewing proof, editing accounts, and deleting accounts.
- **3.** A newly created staff member uses their assigned credentials and enrolls an authenticator on first sign-in.
- **Important:** Treat uploaded ID proof and generated authenticator setup information as sensitive. Distribute credentials and setup details privately.

### Student account creation and registration

- **Admin-created account:** An admin creates a student from **Students**, supplies the student's account and course/section information, then gives the student their sign-in credentials securely. First successful sign-in prompts authenticator enrollment when no secret is registered.
- **Student-submitted request:** A visitor submits the registration form from the student access page or student app. The API stores it as pending; it is not a usable account until an admin approves it.
- **Review:** An admin opens **Students → Pending registrations** and approves or rejects each request. Approval provisions the student account; rejection removes/declines the request according to the API operation.
- **Account upkeep:** Admins can update student details, delete accounts, mark irregular status, suspend or unsuspend access, and reset student MFA. A suspended student cannot use normal student access until restored.
- **Student self-service:** After login, students can view and update their profile and change their password. The API exposes these under `/api/student`.

### Room, PC, and lab session access

- **1. Set up labs:** An admin creates room records such as `SLab1` and creates one PC or a numbered PC range for each room. Each PC is marked `Available` or `Under Maintenance`.
- **2. Generate vouchers:** From **Vouchers**, the admin creates a batch of 1–500 unique codes and may set an expiry date. The API stores new codes as active and initially unassigned.
- **3. Distribute codes:** The admin copies the new batch or prints voucher slips and privately gives one code to each intended student. Voucher delivery is manual; the system does not email or text codes automatically.
- **4. Choose a PC:** The student signs in and chooses a computer reported as available.
- **5. Time in:** The student submits the selected PC and voucher code to `POST /api/student/sessions/time-in`. The API checks the student, voucher, expiry/status, PC status, and active-session constraints, then records a session and claims the voucher for the student.
- **6. Time out:** The student ends the session through the student app. An admin can also force-time-out a session from the admin tools.
- **Database safeguards:** The database has filtered unique indexes preventing more than one active session per student and more than one active session per PC.
- **Important boundary:** These repositories provide account, voucher, PC, and session workflows. They do not contain a Windows lock-screen/client program that locks or unlocks the actual PC operating system. The web flow records/controls LMS access state; OS enforcement requires a separate Windows client.

### Monitoring and administration

- **Dashboard:** Shows totals and recent session activity returned by the API.
- **Sessions:** Lists lab time-in/time-out records and allows an admin to end an active session.
- **Reports:** Provides attendance, computer usage, and voucher activity reports, with date filtering in the API.
- **Audit logs:** Shows system actions recorded by the API/database.
- **Notifications:** Shows LMS notifications returned by the API.
- **Rooms & PCs:** Creates, lists, updates availability, and removes rooms and PCs.
- **Settings:** Shows and edits the signed-in admin profile and password/security settings. MFA reset is available for accounts through the admin API.

## Feature map by client

- **Admin website pages:** `/login`, `/`, `/students`, `/staff`, `/rooms-pcs`, `/vouchers`, `/sessions`, `/reports`, `/logs`, `/notifications`, and `/settings`.
- **Student web page:** `/student-access` is the voucher-only lab computer screen. Students do not sign in on the lab PC.
- **Flutter student tabs:** Home, Laboratory PCs, My vouchers, My sessions, and My profile. Login includes student registration, MFA setup/verification, and a pending-registration state.
- **Main API route groups:** `/api/login`, `/api/admin`, `/api/rooms`, `/api/pcs`, and `/api/student`. The admin route group covers dashboard, student/staff administration, sessions, vouchers, reports, logs, notifications, and account operations.
- **Data tables:** Admins, Students, Rooms, PCs, Vouchers, Sessions, AuditLogs, and Notifications.

## Current implementation notes and gaps

- **Voucher cancellation mismatch:** The current admin website displays cancellation for unused vouchers and calls `PUT /api/admin/vouchers/{id}/cancel`. That route is not present in the checked-out LMS API controllers, so cancellation will not work end-to-end until the API implements it.
- **No automated voucher delivery:** Copying and printing are provided; sending codes to students automatically is not implemented in the checked-out client/API flow.
- **No operating-system lock enforcement:** A separate Windows client/service is needed to enforce a locked student PC. The current clients and API do not do this.
- **Database content controls what appears:** Empty pages mean the API/database returned no rows; the web app does not fabricate sample data.

## Local development reference

- **Database script:** Run `SQL/script.sql` in SQL Server Management Studio against the intended local SQL Server/LocalDB instance. Verify the API connection string before running it against any database.
- **API:** Run the `https` profile in `LaboratoryManagementSystem.API`. Local URLs: `https://localhost:7115` and `http://localhost:5106`; Swagger is at `/swagger`.
- **Admin website:** Run the `LaboratoryManagementSystem.Web` profile. Local URL: `https://localhost:60431`.
- **Flutter Web:** In the mobile repository, run `flutter pub get`, then `flutter run -d chrome --dart-define=LMS_API_BASE_URL=https://localhost:7115`. VS Code's **LMS Student (Chrome)** launch configuration supplies the API URL.
- **Startup order:** Start the database, then the API, then either client. Leave the API running while using the website or app.
- **Secrets:** Keep database credentials, JWT signing keys, password hashes, and MFA secrets out of documentation and source control. Do not use production secrets in a local or public demo.
