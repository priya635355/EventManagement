# EventHub — Event Management & Registration Platform

A full-stack multi-tenant Event Management & Registration web application built with **ASP.NET Core MVC (.NET 8.0)**, **C#**, **Entity Framework Core 8**, and **SQL Server**. Organizations can sign up, create events, customize no-code event landing pages, build dynamic registration forms, configure free ticket tiers, publish public event URLs, and manage/export participant data.

---

## Tech Stack & Architectural Choices

- **Backend:** ASP.NET Core MVC (.NET 8.0) & C# — Provides strongly-typed server-side rendering, built-in CSRF protection, cookie-based authentication, and clean MVC separation.
- **Database & ORM:** SQL Server + Entity Framework Core 8 — Chosen for relational integrity across Organizations, Events, Ticket Categories, Form Fields, and Registrations, while storing dynamic custom form responses cleanly as JSON.
- **Frontend:** Razor Views, HTML5, CSS3, Bootstrap 5, JavaScript — Ensures responsive layouts across mobile, tablet, and desktop with zero build-step overhead.

---

## Local Setup Instructions

1. **Prerequisites:**
   - .NET 8.0 SDK
   - Visual Studio 2022
   - SQL Server / SQL Server Express (`localhost\SQLEXPRESS02`)

2. **Database Configuration:**
   - Create an empty database named `EventManagementDB` in SQL Server Management Studio (SSMS).
   - Update `ConnectionStrings:DefaultConnection` in `appsettings.json` (see `appsettings.example.json`) with your SQL Server instance name.

3. **Apply Migrations & Run:**
   - Open **Package Manager Console** in Visual Studio and run:
     ```powershell
     Update-Database
     ```
   - Press `F5` or run `dotnet run` to launch the application.

---

## Database Schema

- **`Organizations`**: `Id`, `Name`, `Email`, `Phone`, `PasswordHash`, `LogoPath`, `Description`, `CreatedAt`
- **`Events`**: `Id`, `OrganizationId` (FK), `Title`, `Slug` (Unique), `Description`, `Category`, `EventDate`, `StartTime`, `EndTime`, `Mode`, `Venue`, `OrganizerName`, `ContactEmail`, `ContactPhone`, `BannerPath`, `LogoPath`, `TemplateName`, `PrimaryColor`, `FontFamily`, `HeroHeading`, `Highlights`, `MaxCapacity`, `RegistrationStart`, `RegistrationEnd`, `IsPublished`, `IsRegistrationClosed`
- **`LandingSections`**: `Id`, `EventId` (FK), `SectionType`, `Heading`, `Content`, `DisplayOrder`
- **`FormFields`**: `Id`, `EventId` (FK), `Label`, `FieldType`, `IsRequired`, `Options`, `DisplayOrder`
- **`TicketCategories`**: `Id`, `EventId` (FK), `Name`, `Description`, `Quantity`
- **`Registrations`**: `Id`, `RegistrationCode` (Unique), `EventId` (FK), `TicketCategoryId` (FK), `ParticipantName`, `ParticipantEmail`, `ParticipantPhone`, `ResponsesJson`, `RegisteredAt`

---

## Test Credentials

- **Organization Email:** `test@org.com`
- **Password:** `123456`
*(Note: Ensure you register this test account locally after running `Update-Database`, or register any new organization via `/Account/Register`.)*

---

## Features Completed vs. Skipped

### Completed (All Core Modules 1–9 & 11)
- Organization registration (with logo upload), login, logout, SHA-256 password hashing, and strict server-side multi-tenant access control.
- Organization dashboard with metrics (total events, active events, total registrations), upcoming/past event lists, and recent registrations.
- Event creation with banner/logo uploads, online/offline support, and capacity/date windows.
- No-code Landing Page Builder with 2 layout templates (`Modern Hero`, `Minimal Clean`), custom color picker, font selector, highlights, section management (About, Schedule, Speakers, Sponsors, Venue, FAQs, Contact), up/down reordering, and draft preview.
- Dynamic Registration Form Builder supporting 9 field types (`text`, `textarea`, `email`, `phone`, `number`, `dropdown`, `radio`, `checkbox`, `date`), required flags, and custom options.
- Free Ticket Categories with per-tier and event-wide seat tracking and automatic registration cutoff.
- Public readable event URLs (`/event/{slug}`), visitor registration, unique `REG-XXXXXX` confirmation codes, and printable passes.
- Participant management dashboard with search (name/email/phone/ID), ticket & date filters, and dynamic CSV export.

### Skipped (Optional / Bonus Items)
- Automated confirmation email dispatch (skipped to prioritize core end-to-end stability within the deadline).
- Platform Owner Admin Panel (Module 10 Bonus) and QR Code ticket generation (Module 8 Bonus).

---

## Assumptions Made
- All events and ticket tiers are free of charge; no payment processing is required.
- Dynamic form answers are serialized as JSON inside `Registrations.ResponsesJson` so organizations can add/remove custom fields at any time without altering database columns.
- Local file storage (`wwwroot/uploads`) is used for organization logos and event banners.