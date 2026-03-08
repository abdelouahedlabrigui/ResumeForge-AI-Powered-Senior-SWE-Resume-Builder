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
                iTextSharp.text.PageSize.Letter, 50f, 50f, 50f, 40f);

            var writer = iTextSharp.text.pdf.PdfWriter.GetInstance(doc, ms);
            doc.Open();

            // ── Color palette ─────────────────────────────────────────────
            var accentColor  = new iTextSharp.text.BaseColor(37, 99, 235);   // Blue-600
            var darkGray     = new iTextSharp.text.BaseColor(30, 30, 30);
            var midGray      = new iTextSharp.text.BaseColor(80, 80, 80);
            var lightGray    = new iTextSharp.text.BaseColor(245, 245, 245);
            var borderColor  = new iTextSharp.text.BaseColor(200, 200, 200);

            // ── Fonts ─────────────────────────────────────────────────────
            var nameFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 22, darkGray);
            var titleFont    = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 11, midGray);
            var sectionFont  = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 10, iTextSharp.text.BaseColor.White);
            var bodyFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 9, darkGray);
            var boldFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA_BOLD, 9, darkGray);
            var subFont      = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 8, midGray);
            var linkFont     = iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 8, accentColor);

            // ── Helper: Section Header ────────────────────────────────────
            iTextSharp.text.pdf.PdfPTable SectionHeader(string title)
            {
                var t = new iTextSharp.text.pdf.PdfPTable(1) { SpacingBefore = 10f, SpacingAfter = 4f };
                t.SetWidthPercentage(new float[] { 100f }, doc.PageSize);
                var cell = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(title.ToUpper(), sectionFont))
                {
                    BackgroundColor = accentColor,
                    Border          = iTextSharp.text.Rectangle.NO_BORDER,
                    Padding         = 5f,
                    PaddingLeft     = 8f
                };
                t.AddCell(cell);
                return t;
            }

            // ── HEADER SECTION ────────────────────────────────────────────
            var headerTable = new iTextSharp.text.pdf.PdfPTable(
                !string.IsNullOrEmpty(resume.ProfileImagePath) ? 2 : 1)
            { SpacingAfter = 6f };

            headerTable.SetWidthPercentage(new float[] { 100f }, doc.PageSize);

            if (!string.IsNullOrEmpty(resume.ProfileImagePath))
            {
                headerTable.SetWidths(new float[] { 75f, 25f });

                // Image cell
                var imgPath = Path.Combine(_env.WebRootPath, "uploads", resume.ProfileImagePath);
                if (File.Exists(imgPath))
                {
                    var img = iTextSharp.text.Image.GetInstance(imgPath);
                    img.ScaleToFit(90f, 90f);
                    var imgCell = new iTextSharp.text.pdf.PdfPCell(img)
                    {
                        Border          = iTextSharp.text.Rectangle.NO_BORDER,
                        HorizontalAlignment = iTextSharp.text.pdf.PdfPCell.ALIGN_RIGHT,
                        VerticalAlignment   = iTextSharp.text.Element.ALIGN_MIDDLE,
                        Padding         = 4f
                    };

                    // Swap: info left, image right
                    var infoCell = BuildHeaderInfoCell(resume, nameFont, titleFont, subFont, linkFont, accentColor, lightGray);
                    headerTable.AddCell(infoCell);
                    headerTable.AddCell(imgCell);
                }
                else
                {
                    headerTable.SetWidths(new float[] { 100f });
                    headerTable.AddCell(BuildHeaderInfoCell(resume, nameFont, titleFont, subFont, linkFont, accentColor, lightGray));
                }
            }
            else
            {
                headerTable.AddCell(BuildHeaderInfoCell(resume, nameFont, titleFont, subFont, linkFont, accentColor, lightGray));
            }

            doc.Add(headerTable);

            // Divider
            var divider = new iTextSharp.text.pdf.draw.LineSeparator(2f, 100f, accentColor, iTextSharp.text.Element.ALIGN_CENTER, -4f);
            doc.Add(new iTextSharp.text.Chunk(divider));
            doc.Add(new iTextSharp.text.Paragraph(" "));

            // ── PROFESSIONAL SUMMARY ──────────────────────────────────────
            doc.Add(SectionHeader("Professional Summary"));
            var sumPara = new iTextSharp.text.Paragraph(resume.ProfessionalSummary, bodyFont)
            { SpacingAfter = 6f, Leading = 13f };
            doc.Add(sumPara);

            // ── WORK EXPERIENCE ───────────────────────────────────────────
            if (resume.V2WorkExperiences.Any())
            {
                doc.Add(SectionHeader("Professional Experience"));
                foreach (var exp in resume.V2WorkExperiences.OrderBy(x => x.DisplayOrder))
                {
                    // Job row: title left, dates right
                    var expTable = new iTextSharp.text.pdf.PdfPTable(2) { SpacingAfter = 2f };
                    expTable.SetWidthPercentage(new float[] { 100f }, doc.PageSize);
                    expTable.SetWidths(new float[] { 70f, 30f });

                    var titleCell = new iTextSharp.text.pdf.PdfPCell()
                    {
                        Border = iTextSharp.text.Rectangle.NO_BORDER, PaddingBottom = 2f
                    };
                    titleCell.AddElement(new iTextSharp.text.Paragraph(exp.JobTitle, boldFont));
                    titleCell.AddElement(new iTextSharp.text.Paragraph(exp.CompanyName + (exp.Location != null ? $"  ·  {exp.Location}" : ""), subFont));
                    expTable.AddCell(titleCell);

                    var dateStr = $"{exp.StartDate:MMM yyyy} – {(exp.IsCurrent ? "Present" : exp.EndDate?.ToString("MMM yyyy"))}";
                    var dateCell = new iTextSharp.text.pdf.PdfPCell(new iTextSharp.text.Phrase(dateStr, subFont))
                    {
                        Border              = iTextSharp.text.Rectangle.NO_BORDER,
                        HorizontalAlignment = iTextSharp.text.Element.ALIGN_RIGHT,
                        VerticalAlignment   = iTextSharp.text.Element.ALIGN_MIDDLE
                    };
                    expTable.AddCell(dateCell);
                    doc.Add(expTable);

                    // Bullet responsibilities
                    foreach (var line in exp.Responsibilities.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var bullet = new iTextSharp.text.Paragraph($"•  {line.Trim()}", bodyFont)
                        { IndentationLeft = 12f, SpacingAfter = 1f, Leading = 12f };
                        doc.Add(bullet);
                    }

                    if (!string.IsNullOrEmpty(exp.Achievements))
                    {
                        foreach (var line in exp.Achievements.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                        {
                            var bullet = new iTextSharp.text.Paragraph($"★  {line.Trim()}", boldFont)
                            { IndentationLeft = 12f, SpacingAfter = 1f, Leading = 12f };
                            doc.Add(bullet);
                        }
                    }

                    doc.Add(new iTextSharp.text.Paragraph(" ") { SpacingAfter = 3f });
                }
            }

            // ── SKILLS ────────────────────────────────────────────────────
            if (resume.V2Skills.Any())
            {
                doc.Add(SectionHeader("Technical Skills"));

                var grouped = resume.V2Skills
                    .GroupBy(s => s.Category)
                    .OrderBy(g => g.Key.ToString());

                foreach (var group in grouped)
                {
                    var skillTable = new iTextSharp.text.pdf.PdfPTable(2) { SpacingAfter = 3f };
                    skillTable.SetWidthPercentage(new float[] { 100f }, doc.PageSize);
                    skillTable.SetWidths(new float[] { 22f, 78f });

                    var catCell = new iTextSharp.text.pdf.PdfPCell(
                        new iTextSharp.text.Phrase(group.Key.ToString(), boldFont))
                    {
                        Border = iTextSharp.text.Rectangle.NO_BORDER
                    };
                    skillTable.AddCell(catCell);

                    var names = string.Join("  ·  ", group.Select(s => s.Name));
                    var skCell = new iTextSharp.text.pdf.PdfPCell(
                        new iTextSharp.text.Phrase(names, bodyFont))
                    {
                        Border = iTextSharp.text.Rectangle.NO_BORDER
                    };
                    skillTable.AddCell(skCell);
                    doc.Add(skillTable);
                }
            }

            // ── EDUCATION ─────────────────────────────────────────────────
            if (resume.V2Educations.Any())
            {
                doc.Add(SectionHeader("Education"));
                foreach (var edu in resume.V2Educations.OrderBy(e => e.DisplayOrder))
                {
                    var eduTable = new iTextSharp.text.pdf.PdfPTable(2) { SpacingAfter = 4f };
                    eduTable.SetWidthPercentage(new float[] { 100f }, doc.PageSize);
                    eduTable.SetWidths(new float[] { 75f, 25f });

                    var leftCell = new iTextSharp.text.pdf.PdfPCell { Border = iTextSharp.text.Rectangle.NO_BORDER };
                    leftCell.AddElement(new iTextSharp.text.Paragraph(edu.Degree + (edu.Major != null ? $" in {edu.Major}" : ""), boldFont));
                    leftCell.AddElement(new iTextSharp.text.Paragraph(edu.InstitutionName, bodyFont));
                    if (!string.IsNullOrEmpty(edu.GPA))
                        leftCell.AddElement(new iTextSharp.text.Paragraph($"GPA: {edu.GPA}", subFont));
                    eduTable.AddCell(leftCell);

                    var rightCell = new iTextSharp.text.pdf.PdfPCell(
                        new iTextSharp.text.Phrase(edu.GraduationYear?.ToString() ?? "", subFont))
                    {
                        Border = iTextSharp.text.Rectangle.NO_BORDER,
                        HorizontalAlignment = iTextSharp.text.Element.ALIGN_RIGHT
                    };
                    eduTable.AddCell(rightCell);
                    doc.Add(eduTable);
                }
            }

            // ── CERTIFICATIONS ────────────────────────────────────────────
            if (resume.V2Certifications.Any())
            {
                doc.Add(SectionHeader("Certifications"));
                foreach (var cert in resume.V2Certifications)
                {
                    var certPara = new iTextSharp.text.Paragraph(
                        $"•  {cert.Name}" +
                        (cert.IssuingOrganization != null ? $"  —  {cert.IssuingOrganization}" : "") +
                        (cert.DateObtained.HasValue ? $"  ({cert.DateObtained.Value:MMM yyyy})" : ""),
                        bodyFont)
                    { IndentationLeft = 6f, SpacingAfter = 2f };
                    doc.Add(certPara);
                }
            }

            // ── REFERENCES ────────────────────────────────────────────────
            if (resume.V2References.Any())
            {
                doc.Add(SectionHeader("References"));
                var refTable = new iTextSharp.text.pdf.PdfPTable(Math.Min(3, resume.V2References.Count))
                { SpacingAfter = 6f };
                refTable.SetWidthPercentage(new float[] { 100f }, doc.PageSize);

                foreach (var r in resume.V2References)
                {
                    var cell = new iTextSharp.text.pdf.PdfPCell
                    {
                        Border          = iTextSharp.text.Rectangle.NO_BORDER,
                        BackgroundColor = lightGray,
                        Padding         = 6f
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
                $"Generated {DateTime.Now:MMMM dd, yyyy}  ·  {resume.Email}",
                iTextSharp.text.FontFactory.GetFont(iTextSharp.text.FontFactory.HELVETICA, 7, midGray))
            {
                Alignment    = iTextSharp.text.Element.ALIGN_CENTER,
                SpacingBefore = 4f
            };
            doc.Add(footer);

            doc.Close();
            return ms.ToArray();
        }

        private static iTextSharp.text.pdf.PdfPCell BuildHeaderInfoCell(
            V2Resume resume,
            iTextSharp.text.Font nameFont,
            iTextSharp.text.Font titleFont,
            iTextSharp.text.Font subFont,
            iTextSharp.text.Font linkFont,
            iTextSharp.text.BaseColor accentColor,
            iTextSharp.text.BaseColor lightGray)
        {
            var cell = new iTextSharp.text.pdf.PdfPCell
            {
                Border          = iTextSharp.text.Rectangle.NO_BORDER,
                BackgroundColor = lightGray,
                Padding         = 10f
            };

            cell.AddElement(new iTextSharp.text.Paragraph(resume.FullName, nameFont) { SpacingAfter = 2f });
            if (!string.IsNullOrEmpty(resume.Location))
                cell.AddElement(new iTextSharp.text.Paragraph("Senior Software Engineer  ·  " + resume.Location, titleFont) { SpacingAfter = 4f });

            // Contact row
            var contacts = new List<string>();
            if (!string.IsNullOrEmpty(resume.Email))   contacts.Add(resume.Email);
            if (!string.IsNullOrEmpty(resume.Phone))   contacts.Add(resume.Phone);
            if (!string.IsNullOrEmpty(resume.LinkedInUrl))  contacts.Add(resume.LinkedInUrl);
            if (!string.IsNullOrEmpty(resume.GitHubUrl))    contacts.Add(resume.GitHubUrl);
            if (!string.IsNullOrEmpty(resume.PortfolioUrl)) contacts.Add(resume.PortfolioUrl);

            cell.AddElement(new iTextSharp.text.Paragraph(string.Join("  |  ", contacts), subFont));
            return cell;
        }
    }
}