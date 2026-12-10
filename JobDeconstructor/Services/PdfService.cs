using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JobDeconstructor.Models.V2Models;

namespace JobDeconstructor.Services
{
    public interface IPdfService
    {
        Task<byte[]> GenerateResumeAsync(V2Resume resume);
    }
    public class PdfService : IPdfService
    {
        private readonly IWebHostEnvironment _env;

        public PdfService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<byte[]> GenerateResumeAsync(V2Resume resume)
        {
            await Task.CompletedTask; // Async for future streaming support

            using var ms = new MemoryStream();
            using var doc = new iTextSharp.text.Document(
                iTextSharp.text.PageSize.Letter, 42f, 42f, 38f, 38f);

            var writer = iTextSharp.text.pdf.PdfWriter.GetInstance(doc, ms);
            doc.Open();

            // ── Color palette (matches the senior-SWE resume template) ────
            var accentColor  = new iTextSharp.text.BaseColor(31, 56, 100);   // #1F3864 navy
            var darkGray     = new iTextSharp.text.BaseColor(26, 26, 26);    // #1A1A1A
            var midGray      = new iTextSharp.text.BaseColor(85, 85, 85);    // #555555
            var lightGray    = new iTextSharp.text.BaseColor(248, 250, 252);
            var borderColor  = new iTextSharp.text.BaseColor(191, 191, 191); // #BFBFBF rule

            // ── Fonts (sizing mirrors the docx template's type scale) ─────
            var nameFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 20, darkGray);
            var titleFont    = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 11, accentColor);
            var sectionFont  = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 10, accentColor);
            var bodyFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 9, darkGray);
            var boldFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 9, darkGray);
            var subFont      = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 8, midGray);
            var linkFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 8, accentColor);
            var companyFont  = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 9, accentColor);

            // Divider used above the footer (template has no rule under the header itself)
            var divider = new iTextSharp.text.pdf.draw.LineSeparator(1f, 100f, borderColor, iTextSharp.text.Element.ALIGN_CENTER, -2f);

            // ── Helper: Section Header ────────────────────────────────────
            iTextSharp.text.pdf.PdfPTable SectionHeader(string title)
            {
                var t = new iTextSharp.text.pdf.PdfPTable(1)
                {
                    WidthPercentage = 100f,
                    SpacingBefore = 7f,
                    SpacingAfter = 4f,
                    KeepTogether = true
                };
                var cell = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(title.ToUpper(), sectionFont))
                {
                    Border = iTextSharp.text.Rectangle.BOTTOM_BORDER,
                    BorderColor = borderColor,
                    BorderWidthBottom = 1.2f,
                    PaddingBottom = 4f,
                    PaddingTop = 1f,
                    HorizontalAlignment = iTextSharp.text.Element.ALIGN_LEFT
                };
                cell.HorizontalAlignment = iTextSharp.text.Element.ALIGN_LEFT;
                t.AddCell(cell);
                return t;
            }

            // ── HEADER SECTION (centered name/title/contact, per template) ─
            var imagePath = !string.IsNullOrEmpty(resume.ProfileImagePath)
                ? Path.Combine(_env.WebRootPath, "uploads", resume.ProfileImagePath)
                : string.Empty;
            var hasProfileImage = !string.IsNullOrEmpty(imagePath) && File.Exists(imagePath);

            if (hasProfileImage)
            {
                // Small, unboxed photo tucked top-right; name block still reads centered.
                var headerTable = new iTextSharp.text.pdf.PdfPTable(2) { SpacingAfter = 4f, WidthPercentage = 100f };
                headerTable.SetWidths(new float[] { 82f, 18f });

                var infoCell = BuildHeaderInfoCell(resume, nameFont, titleFont, subFont, linkFont, accentColor);
                headerTable.AddCell(infoCell);

                var img = iTextSharp.text.Image.GetInstance(imagePath);
                img.ScaleToFit(72f, 72f);
                var imgCell = new iTextSharp.text.pdf.PdfPCell(img)
                {
                    Border              = iTextSharp.text.Rectangle.NO_BORDER,
                    HorizontalAlignment = iTextSharp.text.pdf.PdfPCell.ALIGN_RIGHT,
                    VerticalAlignment   = iTextSharp.text.Element.ALIGN_MIDDLE,
                    Padding             = 4f
                };
                headerTable.AddCell(imgCell);
                doc.Add(headerTable);
            }
            else
            {
                foreach (var p in BuildCenteredHeaderParagraphs(resume, nameFont, titleFont, subFont, linkFont))
                    doc.Add(p);
            }

            // ── PROFESSIONAL SUMMARY ──────────────────────────────────────
            doc.Add(SectionHeader("Professional Summary"));
            var sumPara = new iTextSharp.text.Paragraph(resume.ProfessionalSummary ?? string.Empty, bodyFont)
            { SpacingAfter = 5f, Leading = 12f };
            doc.Add(sumPara);

            // ── WORK EXPERIENCE ───────────────────────────────────────────
            if (resume.V2WorkExperiences.Any())
            {
                doc.Add(SectionHeader("Professional Experience"));
                foreach (var exp in resume.V2WorkExperiences.OrderBy(x => x.DisplayOrder))
                {
                    // Job row: title left, dates right
                    var expTable = new iTextSharp.text.pdf.PdfPTable(2) { SpacingAfter = 1f, WidthPercentage = 100f, KeepTogether = true };
                    expTable.SetWidths(new float[] { 70f, 30f });

                    var titleCell = new iTextSharp.text.pdf.PdfPCell()
                    {
                        Border = iTextSharp.text.Rectangle.NO_BORDER,
                        Padding = 0f,
                        PaddingBottom = 2f
                    };
                    titleCell.AddElement(new iTextSharp.text.Paragraph(exp.JobTitle ?? string.Empty, boldFont) { SpacingAfter = 1f });
                    expTable.AddCell(titleCell);

                    var endDate = exp.IsCurrent ? "Present" : exp.EndDate?.ToString("MMM yyyy") ?? "Present";
                    var dateStr = $"{exp.StartDate:MMM yyyy} – {endDate}";
                    var dateCell = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(dateStr, subFont))
                    {
                        Border              = iTextSharp.text.Rectangle.NO_BORDER,
                        HorizontalAlignment = iTextSharp.text.Element.ALIGN_RIGHT,
                        VerticalAlignment   = iTextSharp.text.Element.ALIGN_TOP,
                        Padding = 0f
                    };
                    expTable.AddCell(dateCell);
                    doc.Add(expTable);

                    // Company line: italic accent company + italic gray location, like the template
                    var companyLine = new iTextSharp.text.Paragraph { SpacingAfter = 4f };
                    companyLine.Add(new iTextSharp.text.Chunk(exp.CompanyName ?? string.Empty, companyFont));
                    var workDetails = new[] { exp.Location, exp.EmploymentType }
                        .Where(detail => !string.IsNullOrWhiteSpace(detail));
                    var workDetailsText = string.Join(" · ", workDetails);
                    if (workDetailsText.Length > 0)
                        companyLine.Add(new iTextSharp.text.Chunk("   |   " + workDetailsText, subFont));
                    doc.Add(companyLine);

                    // Bullets — responsibilities and achievements share one plain-bullet style (no star)
                    var allBulletLines = SplitBulletLines(exp.Responsibilities)
                        .Concat(SplitBulletLines(exp.Achievements));

                    foreach (var line in allBulletLines)
                    {
                        var bullet = new iTextSharp.text.Paragraph($"•  {line.Trim()}", bodyFont)
                        { IndentationLeft = 12f, FirstLineIndent = -8f, SpacingAfter = 1.5f, Leading = 12f };
                        doc.Add(bullet);
                    }

                    doc.Add(new iTextSharp.text.Paragraph(" ") { Leading = 2f, SpacingAfter = 2f });
                }
            }

            if (resume.V2Skills.Any())
            {
                doc.Add(SectionHeader("Technical Skills"));
                var skills = resume.V2Skills
                    .Where(skill => !string.IsNullOrWhiteSpace(skill.Name))
                    .GroupBy(skill => skill.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .ToList();
                var categoryOrder = new[]
                {
                    SkillCategory.ProgrammingLanguage,
                    SkillCategory.Framework,
                    SkillCategory.Database,
                    SkillCategory.Cloud,
                    SkillCategory.DevOps,
                    SkillCategory.Tool,
                    SkillCategory.Technical,
                    SkillCategory.Language,
                    SkillCategory.SoftSkill
                };

                foreach (var category in categoryOrder)
                {
                    var categorySkills = skills.Where(skill => skill.Category == category).ToList();
                    if (categorySkills.Count == 0) continue;

                    var line = new iTextSharp.text.Paragraph { SpacingAfter = 3f, Leading = 11f };
                    line.Add(new iTextSharp.text.Chunk(SkillCategoryLabel(category) + ":  ", boldFont));
                    line.Add(new iTextSharp.text.Chunk(string.Join(", ", categorySkills.Select(skill => skill.Name.Trim())), bodyFont));
                    doc.Add(line);
                }
            }

            if (resume.V2Projects.Any())
            {
                doc.Add(SectionHeader("Selected Projects"));
                foreach (var project in resume.V2Projects.OrderBy(item => item.DisplayOrder))
                {
                    var paragraph = new iTextSharp.text.Paragraph { SpacingAfter = 4f, Leading = 11f, KeepTogether = true };
                    paragraph.Add(new iTextSharp.text.Chunk(project.ProjectName, boldFont));
                    if (!string.IsNullOrWhiteSpace(project.RepositoryUrl))
                        paragraph.Add(new iTextSharp.text.Chunk($"  |  {project.RepositoryUrl}", linkFont));
                    if (!string.IsNullOrWhiteSpace(project.SourceFileName))
                        paragraph.Add(new iTextSharp.text.Chunk($"  |  {project.SourceFileName}", subFont));
                    if (!string.IsNullOrWhiteSpace(project.Description))
                        paragraph.Add(new iTextSharp.text.Chunk($"\n{project.Description.Trim()}", bodyFont));
                    doc.Add(paragraph);
                }
            }

            // ── EDUCATION ─────────────────────────────────────────────────
            if (resume.V2Educations.Any())
            {
                doc.Add(SectionHeader("Education"));
                foreach (var edu in resume.V2Educations.OrderBy(e => e.DisplayOrder))
                {
                    var eduTable = new iTextSharp.text.pdf.PdfPTable(1) { SpacingAfter = 4f, WidthPercentage = 100f, KeepTogether = true };

                    var leftCell = new iTextSharp.text.pdf.PdfPCell { Border = iTextSharp.text.Rectangle.NO_BORDER, Padding = 0f };
                    leftCell.AddElement(new iTextSharp.text.Paragraph(edu.Degree + (!string.IsNullOrWhiteSpace(edu.Major) ? $" in {edu.Major}" : ""), boldFont));
                    leftCell.AddElement(new iTextSharp.text.Paragraph(
                        edu.InstitutionName +
                        (edu.StartYear.HasValue || edu.GraduationYear.HasValue
                            ? $"  |  {edu.StartYear?.ToString() ?? ""}{(edu.StartYear.HasValue && edu.GraduationYear.HasValue ? "–" : "")}{edu.GraduationYear?.ToString() ?? ""}"
                            : ""),
                        bodyFont) { SpacingBefore = 1f });
                    if (!string.IsNullOrEmpty(edu.GPA))
                        leftCell.AddElement(new iTextSharp.text.Paragraph($"GPA: {edu.GPA}", subFont));
                    if (!string.IsNullOrWhiteSpace(edu.Description))
                        leftCell.AddElement(new iTextSharp.text.Paragraph(edu.Description, bodyFont));
                    eduTable.AddCell(leftCell);

                    doc.Add(eduTable);
                }
            }

            // ── CERTIFICATIONS ────────────────────────────────────────────
            if (resume.V2Certifications.Any())
            {
                doc.Add(SectionHeader("Certifications"));
                foreach (var cert in resume.V2Certifications.Where(cert => !string.IsNullOrWhiteSpace(cert.Name)))
                {
                    var certPara = new iTextSharp.text.Paragraph(
                        $"•  {cert.Name}" +
                        (!string.IsNullOrWhiteSpace(cert.IssuingOrganization) ? $"  —  {cert.IssuingOrganization}" : "") +
                        (cert.DateObtained.HasValue ? $"  ({cert.DateObtained.Value:MMM yyyy})" : ""),
                        bodyFont)
                    { IndentationLeft = 10f, FirstLineIndent = -7f, SpacingAfter = 2f, Leading = 11.5f };
                    if (cert.ExpiryDate.HasValue)
                        certPara.Add(new iTextSharp.text.Chunk($"  · Expires {cert.ExpiryDate.Value:MMM yyyy}", subFont));
                    if (!string.IsNullOrWhiteSpace(cert.CredentialId))
                        certPara.Add(new iTextSharp.text.Chunk($"  · ID: {cert.CredentialId}", subFont));
                    if (!string.IsNullOrWhiteSpace(cert.CredentialUrl))
                    {
                        var link = new iTextSharp.text.Chunk("  · Credential", linkFont);
                        link.SetAnchor(cert.CredentialUrl);
                        certPara.Add(link);
                    }
                    doc.Add(certPara);
                }
            }

            if (resume.V2Languages.Any())
            {
                doc.Add(SectionHeader("Languages"));
                var languages = resume.V2Languages
                    .Select(language => $"{language.Name} ({language.Proficiency})");
                doc.Add(new iTextSharp.text.Paragraph(string.Join("  •  ", languages), bodyFont)
                { SpacingAfter = 4f, Leading = 12f });
            }

            if (resume.V2Interests.Any())
            {
                doc.Add(SectionHeader("Interests"));
                foreach (var interest in resume.V2Interests)
                {
                    var text = string.IsNullOrWhiteSpace(interest.Description)
                        ? interest.Name
                        : $"{interest.Name}: {interest.Description}";
                    doc.Add(new iTextSharp.text.Paragraph($"•  {text}", bodyFont)
                    { IndentationLeft = 10f, FirstLineIndent = -7f, SpacingAfter = 2f, Leading = 11.5f });
                }
            }

            // ── REFERENCES ────────────────────────────────────────────────
            if (resume.V2References.Any())
            {
                doc.Add(SectionHeader("References"));
                var referenceColumns = Math.Min(3, resume.V2References.Count);
                var refTable = new iTextSharp.text.pdf.PdfPTable(referenceColumns)
                { SpacingAfter = 6f, WidthPercentage = 100f };
                var referenceWidths = Enumerable.Repeat(100f / referenceColumns, referenceColumns).ToArray();
                refTable.SetWidths(referenceWidths);

                foreach (var r in resume.V2References)
                {
                    var cell = new iTextSharp.text.pdf.PdfPCell
                    {
                        Border          = iTextSharp.text.Rectangle.BOX,
                        BorderColor     = borderColor,
                        BorderWidth     = 0.6f,
                        BackgroundColor = lightGray,
                        Padding         = 7f
                    };
                    cell.AddElement(new iTextSharp.text.Paragraph(r.Name, boldFont));
                    if (!string.IsNullOrEmpty(r.JobTitle))
                        cell.AddElement(new iTextSharp.text.Paragraph(r.JobTitle + (r.Company != null ? $" · {r.Company}" : ""), subFont));
                    cell.AddElement(new iTextSharp.text.Paragraph(r.Email, linkFont));
                    if (!string.IsNullOrEmpty(r.Phone))
                        cell.AddElement(new iTextSharp.text.Paragraph(r.Phone, subFont));
                    if (!string.IsNullOrEmpty(r.LinkedInUrl))
                        cell.AddElement(new iTextSharp.text.Paragraph(r.LinkedInUrl, linkFont));
                    refTable.AddCell(cell);
                }
                doc.Add(refTable);
            }

            // ── FOOTER ────────────────────────────────────────────────────
            doc.Add(new iTextSharp.text.Chunk(divider));
            var footer = new iTextSharp.text.Paragraph(
                $"Page {writer.PageNumber}",
                iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 7, midGray))
            {
                Alignment    = iTextSharp.text.Element.ALIGN_CENTER,
                SpacingBefore = 4f
            };
            doc.Add(footer);

            doc.Close();
            return ms.ToArray();
        }

        private static string BuildProfessionalHeadline(V2Resume resume)
        {
            var titles = resume.V2DesiredPositions
                .Select(position => position.Title)
                .Where(title => !string.IsNullOrWhiteSpace(title))
                .ToList();

            return titles
                .OrderByDescending(title => title.Contains(".NET", StringComparison.OrdinalIgnoreCase) ||
                    title.Contains("software engineer", StringComparison.OrdinalIgnoreCase) ? 3 :
                    title.Contains("software developer", StringComparison.OrdinalIgnoreCase) ? 2 :
                    title.Contains("developer", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .FirstOrDefault(title =>
                    title.Contains("software", StringComparison.OrdinalIgnoreCase) ||
                    title.Contains("developer", StringComparison.OrdinalIgnoreCase) ||
                    title.Contains("engineer", StringComparison.OrdinalIgnoreCase))
                ?? "Software Engineer";
        }

        private static iTextSharp.text.Paragraph BuildContactParagraph(
            V2Resume resume,
            iTextSharp.text.Font contactFont,
            bool includeLinks,
            int alignment)
        {
            var paragraph = new iTextSharp.text.Paragraph
            {
                Alignment = alignment,
                Leading = 10f,
                SpacingAfter = 2f
            };
            var contacts = new List<(string Text, string? Url)>();
            if (!string.IsNullOrWhiteSpace(resume.Location)) contacts.Add((resume.Location, null));
            if (!string.IsNullOrWhiteSpace(resume.Email)) contacts.Add((resume.Email, $"mailto:{resume.Email}"));
            if (!string.IsNullOrWhiteSpace(resume.Phone)) contacts.Add((resume.Phone, null));

            if (includeLinks)
            {
                if (!string.IsNullOrWhiteSpace(resume.LinkedInUrl)) contacts.Add(("LinkedIn", resume.LinkedInUrl));
                if (!string.IsNullOrWhiteSpace(resume.GitHubUrl)) contacts.Add(("GitHub", resume.GitHubUrl));
                if (!string.IsNullOrWhiteSpace(resume.PortfolioUrl)) contacts.Add(("Portfolio", resume.PortfolioUrl));
            }

            for (var index = 0; index < contacts.Count; index++)
            {
                if (index > 0) paragraph.Add(new iTextSharp.text.Chunk("  •  ", contactFont));
                var (text, url) = contacts[index];
                var chunk = new iTextSharp.text.Chunk(text, contactFont);
                if (url != null) chunk.SetAnchor(url);
                paragraph.Add(chunk);
            }

            return paragraph;
        }

        private static string SkillCategoryLabel(SkillCategory category) => category switch
        {
            SkillCategory.ProgrammingLanguage => "Languages",
            SkillCategory.Framework => "Frameworks",
            SkillCategory.Database => "Databases",
            SkillCategory.Cloud => "Cloud",
            SkillCategory.DevOps => "DevOps",
            SkillCategory.Tool => "Tools",
            SkillCategory.Technical => "Core Technologies",
            SkillCategory.Language => "Spoken Languages",
            SkillCategory.SoftSkill => "Other",
            _ => "Other"
        };

        private static IEnumerable<string> SplitBulletLines(string? text) =>
            (text ?? string.Empty)
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim().TrimStart('•', '-', '*', ' '))
                .Where(line => line.Length > 0);

        /// <summary>
        /// Centered name / title / contact block — no box, no shading — matching the
        /// senior-SWE resume template. Used whenever there is no profile photo.
        /// </summary>
        private static iTextSharp.text.Paragraph[] BuildCenteredHeaderParagraphs(
            V2Resume resume,
            iTextSharp.text.Font nameFont,
            iTextSharp.text.Font titleFont,
            iTextSharp.text.Font subFont,
            iTextSharp.text.Font linkFont)
        {
            var namePara = new iTextSharp.text.Paragraph(resume.FullName ?? string.Empty, nameFont)
            {
                Alignment = iTextSharp.text.Element.ALIGN_CENTER,
                SpacingAfter = 2f
            };

            var titlePara = new iTextSharp.text.Paragraph(BuildProfessionalHeadline(resume), titleFont)
            {
                Alignment = iTextSharp.text.Element.ALIGN_CENTER,
                SpacingAfter = 6f
            };

            var contactPara = BuildContactParagraph(resume, subFont, includeLinks: false, iTextSharp.text.Element.ALIGN_CENTER);
            var linksPara = BuildContactParagraph(resume, linkFont, includeLinks: true, iTextSharp.text.Element.ALIGN_CENTER);
            return new[] { namePara, titlePara, contactPara, linksPara };
        }

        private static iTextSharp.text.pdf.PdfPCell BuildHeaderInfoCell(
            V2Resume resume,
            iTextSharp.text.Font nameFont,
            iTextSharp.text.Font titleFont,
            iTextSharp.text.Font subFont,
            iTextSharp.text.Font linkFont,
            iTextSharp.text.BaseColor accentColor)
        {
            // Used only in the photo layout, where the info block sits beside the
            // image rather than fully centered on the page.
            var cell = new iTextSharp.text.pdf.PdfPCell
            {
                Border  = iTextSharp.text.Rectangle.NO_BORDER,
                Padding = 4f
            };

            cell.AddElement(new iTextSharp.text.Paragraph(resume.FullName ?? string.Empty, nameFont) { SpacingAfter = 2f });
            cell.AddElement(new iTextSharp.text.Paragraph(BuildProfessionalHeadline(resume), titleFont) { SpacingAfter = 5f });
            cell.AddElement(BuildContactParagraph(resume, subFont, includeLinks: false, iTextSharp.text.Element.ALIGN_LEFT));
            cell.AddElement(BuildContactParagraph(resume, linkFont, includeLinks: true, iTextSharp.text.Element.ALIGN_LEFT));
            return cell;
        }
    }
}