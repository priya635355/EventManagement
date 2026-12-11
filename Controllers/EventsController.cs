using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EventManagement.Data;
using EventManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Controllers
{
    [Authorize]
    public class EventsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EventsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private int GetOrgId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET: /Events/Create
        public IActionResult Create()
        {
            return View(new Event { EventDate = DateTime.Today.AddDays(7) });
        }

        // POST: /Events/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Event model, IFormFile? bannerFile, IFormFile? logoFile)
        {
            var orgId = GetOrgId();
            model.OrganizationId = orgId;
            model.Slug = await GenerateUniqueSlug(model.Title);

            if (bannerFile != null && bannerFile.Length > 0)
                model.BannerPath = await SaveFile(bannerFile, "banners");

            if (logoFile != null && logoFile.Length > 0)
                model.LogoPath = await SaveFile(logoFile, "event-logos");

            // Default Sections, Form Fields, aur Ticket Category automatically add karna
            model.LandingSections.Add(new LandingSection
            {
                SectionType = "About",
                Heading = "About the Event",
                Content = model.Description,
                DisplayOrder = 1
            });

            model.FormFields.AddRange(new[]
            {
                new FormField { Label = "Full Name", FieldType = "text", IsRequired = true, DisplayOrder = 1 },
                new FormField { Label = "Email Address", FieldType = "email", IsRequired = true, DisplayOrder = 2 },
                new FormField { Label = "Phone Number", FieldType = "phone", IsRequired = true, DisplayOrder = 3 },
                new FormField { Label = "College / Organization", FieldType = "text", IsRequired = false, DisplayOrder = 4 }
            });

            model.TicketCategories.Add(new TicketCategory
            {
                Name = "General Pass",
                Description = "Standard free entry pass",
                Quantity = model.MaxCapacity
            });

            _context.Events.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Event created! Now customize your landing page, form, and tickets.";
            return RedirectToAction(nameof(Manage), new { id = model.Id });
        }

        // GET: /Events/Manage/5 (All-in-one Event Management & Builders)
        public async Task<IActionResult> Manage(int id, string? search, int? ticketFilter, DateTime? dateFilter)
        {
            var orgId = GetOrgId();
            var ev = await _context.Events
                .Include(e => e.LandingSections.OrderBy(s => s.DisplayOrder))
                .Include(e => e.FormFields.OrderBy(f => f.DisplayOrder))
                .Include(e => e.TicketCategories)
                .Include(e => e.Registrations).ThenInclude(r => r.TicketCategory)
                .FirstOrDefaultAsync(e => e.Id == id && e.OrganizationId == orgId);

            if (ev == null) return NotFound();

            // Participant Search & Filter
            var filteredRegs = ev.Registrations.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim().ToLower();
                filteredRegs = filteredRegs.Where(r =>
                    r.ParticipantName.ToLower().Contains(q) ||
                    r.ParticipantEmail.ToLower().Contains(q) ||
                    r.ParticipantPhone.Contains(q) ||
                    r.RegistrationCode.ToLower().Contains(q));
            }
            if (ticketFilter.HasValue)
                filteredRegs = filteredRegs.Where(r => r.TicketCategoryId == ticketFilter.Value);

            if (dateFilter.HasValue)
                filteredRegs = filteredRegs.Where(r => r.RegisteredAt.Date == dateFilter.Value.Date);

            ViewBag.FilteredRegistrations = filteredRegs.OrderByDescending(r => r.RegisteredAt).ToList();
            ViewBag.Search = search;
            ViewBag.TicketFilter = ticketFilter;
            ViewBag.DateFilter = dateFilter?.ToString("yyyy-MM-dd");

            return View(ev);
        }

        // POST: Update Basic Details & Landing Page Theme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDetails(int id, string title, string description, string category,
            DateTime eventDate, string startTime, string endTime, string mode, string venue,
            string templateName, string primaryColor, string fontFamily, string? heroHeading, string? highlights,
            int maxCapacity, DateTime registrationStart, DateTime registrationEnd, IFormFile? bannerFile)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            ev.Title = title;
            ev.Description = description;
            ev.Category = category;
            ev.EventDate = eventDate;
            ev.StartTime = startTime;
            ev.EndTime = endTime;
            ev.Mode = mode;
            ev.Venue = venue;
            ev.TemplateName = templateName;
            ev.PrimaryColor = primaryColor;
            ev.FontFamily = fontFamily;
            ev.HeroHeading = heroHeading;
            ev.Highlights = highlights;
            ev.MaxCapacity = maxCapacity;
            ev.RegistrationStart = registrationStart;
            ev.RegistrationEnd = registrationEnd;

            if (bannerFile != null && bannerFile.Length > 0)
                ev.BannerPath = await SaveFile(bannerFile, "banners");

            await _context.SaveChangesAsync();
            TempData["Success"] = "Event & Landing Page settings updated!";
            return RedirectToAction(nameof(Manage), new { id });
        }

        // POST: Add Landing Page Section
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSection(int eventId, string sectionType, string heading, string content)
        {
            var ev = await _context.Events.Include(e => e.LandingSections)
                .FirstOrDefaultAsync(e => e.Id == eventId && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            var nextOrder = ev.LandingSections.Any() ? ev.LandingSections.Max(s => s.DisplayOrder) + 1 : 1;
            _context.LandingSections.Add(new LandingSection
            {
                EventId = eventId,
                SectionType = sectionType,
                Heading = heading,
                Content = content,
                DisplayOrder = nextOrder
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Section added to landing page!";
            return RedirectToAction(nameof(Manage), new { id = eventId });
        }

        // POST: Move Section Up/Down or Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveSection(int sectionId, string direction)
        {
            var sec = await _context.LandingSections.Include(s => s.Event)
                .FirstOrDefaultAsync(s => s.Id == sectionId && s.Event!.OrganizationId == GetOrgId());
            if (sec == null) return NotFound();

            var sections = await _context.LandingSections
                .Where(s => s.EventId == sec.EventId)
                .OrderBy(s => s.DisplayOrder).ToListAsync();

            var idx = sections.FindIndex(s => s.Id == sectionId);
            if (direction == "up" && idx > 0)
            {
                (sections[idx].DisplayOrder, sections[idx - 1].DisplayOrder) = (sections[idx - 1].DisplayOrder, sections[idx].DisplayOrder);
            }
            else if (direction == "down" && idx < sections.Count - 1)
            {
                (sections[idx].DisplayOrder, sections[idx + 1].DisplayOrder) = (sections[idx + 1].DisplayOrder, sections[idx].DisplayOrder);
            }
            else if (direction == "delete")
            {
                _context.LandingSections.Remove(sec);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = sec.EventId });
        }

        // POST: Add Dynamic Form Field
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFormField(int eventId, string label, string fieldType, bool isRequired, string? options)
        {
            var ev = await _context.Events.Include(e => e.FormFields)
                .FirstOrDefaultAsync(e => e.Id == eventId && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            var nextOrder = ev.FormFields.Any() ? ev.FormFields.Max(f => f.DisplayOrder) + 1 : 1;
            _context.FormFields.Add(new FormField
            {
                EventId = eventId,
                Label = label,
                FieldType = fieldType,
                IsRequired = isRequired,
                Options = options,
                DisplayOrder = nextOrder
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Form field added!";
            return RedirectToAction(nameof(Manage), new { id = eventId });
        }

        // POST: Delete Form Field
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFormField(int fieldId)
        {
            var field = await _context.FormFields.Include(f => f.Event)
                .FirstOrDefaultAsync(f => f.Id == fieldId && f.Event!.OrganizationId == GetOrgId());
            if (field == null) return NotFound();

            var eventId = field.EventId;
            _context.FormFields.Remove(field);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = eventId });
        }

        // POST: Add Ticket Category
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTicketCategory(int eventId, string name, string? description, int quantity)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == eventId && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            _context.TicketCategories.Add(new TicketCategory
            {
                EventId = eventId,
                Name = name,
                Description = description,
                Quantity = quantity
            });

            await _context.SaveChangesAsync();
            TempData["Success"] = "Ticket category added!";
            return RedirectToAction(nameof(Manage), new { id = eventId });
        }

        // POST: Delete Ticket Category
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTicketCategory(int ticketId)
        {
            var ticket = await _context.TicketCategories.Include(t => t.Event)
                .FirstOrDefaultAsync(t => t.Id == ticketId && t.Event!.OrganizationId == GetOrgId());
            if (ticket == null) return NotFound();

            var hasRegs = await _context.Registrations.AnyAsync(r => r.TicketCategoryId == ticketId);
            if (hasRegs)
            {
                TempData["Error"] = "Cannot delete ticket category that already has registrations.";
                return RedirectToAction(nameof(Manage), new { id = ticket.EventId });
            }

            var eventId = ticket.EventId;
            _context.TicketCategories.Remove(ticket);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage), new { id = eventId });
        }

        // POST: Publish / Unpublish / Toggle Registration Close
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id, string actionType)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            if (actionType == "publish") ev.IsPublished = true;
            else if (actionType == "unpublish") ev.IsPublished = false;
            else if (actionType == "closeReg") ev.IsRegistrationClosed = true;
            else if (actionType == "openReg") ev.IsRegistrationClosed = false;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Event status updated!";
            return RedirectToAction(nameof(Manage), new { id });
        }

        // POST: Delete Event
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var ev = await _context.Events.Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == id && e.OrganizationId == GetOrgId());
            if (ev == null) return NotFound();

            _context.Registrations.RemoveRange(ev.Registrations);
            _context.Events.Remove(ev);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Event deleted.";
            return RedirectToAction("Index", "Dashboard");
        }

        // GET: Export Participants to CSV
        public async Task<IActionResult> ExportCsv(int id)
        {
            var ev = await _context.Events
                .Include(e => e.FormFields.OrderBy(f => f.DisplayOrder))
                .Include(e => e.Registrations).ThenInclude(r => r.TicketCategory)
                .FirstOrDefaultAsync(e => e.Id == id && e.OrganizationId == GetOrgId());

            if (ev == null) return NotFound();

            var csv = new StringBuilder();
            var headers = new List<string> { "Registration ID", "Name", "Email", "Phone", "Ticket Category", "Registered At" };
            headers.AddRange(ev.FormFields.Select(f => f.Label));
            csv.AppendLine(string.Join(",", headers.Select(EscapeCsv)));

            foreach (var reg in ev.Registrations.OrderByDescending(r => r.RegisteredAt))
            {
                var responses = JsonSerializer.Deserialize<Dictionary<string, string>>(reg.ResponsesJson) ?? new();
                var row = new List<string>
                {
                    reg.RegistrationCode,
                    reg.ParticipantName,
                    reg.ParticipantEmail,
                    reg.ParticipantPhone,
                    reg.TicketCategory?.Name ?? "N/A",
                    reg.RegisteredAt.ToString("yyyy-MM-dd HH:mm")
                };

                foreach (var field in ev.FormFields)
                {
                    responses.TryGetValue(field.Label, out var val);
                    row.Add(val ?? "");
                }

                csv.AppendLine(string.Join(",", row.Select(EscapeCsv)));
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"{ev.Slug}-participants.csv");
        }

        private static string EscapeCsv(string value)
        {
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }

        private async Task<string> GenerateUniqueSlug(string title)
        {
            var baseSlug = Regex.Replace(title.ToLower().Trim(), @"[^a-z0-9\s-]", "");
            baseSlug = Regex.Replace(baseSlug, @"\s+", "-").Trim('-');
            if (string.IsNullOrEmpty(baseSlug)) baseSlug = "event";

            var slug = baseSlug;
            int count = 1;
            while (await _context.Events.AnyAsync(e => e.Slug == slug))
            {
                slug = $"{baseSlug}-{count++}";
            }
            return slug;
        }

        private async Task<string> SaveFile(IFormFile file, string folder)
        {
            var uploads = Path.Combine(_env.WebRootPath, "uploads", folder);
            Directory.CreateDirectory(uploads);
            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var fullPath = Path.Combine(uploads, fileName);
            using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);
            return $"/uploads/{folder}/{fileName}";
        }
    }
}