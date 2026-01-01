using System;
using System.IO;
using System.Linq;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FakeCoursera.Helpers
{
    public static class PdfGenerator
    {
        private static bool _licenseConfigured;

        private static void EnsureQuestPdfLicense()
        {
            if (_licenseConfigured)
            {
                return;
            }

            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
            _licenseConfigured = true;
        }

        public static string GenerateCourseCertificate(string webRootPath, string userName, string courseTitle, DateTime issuedDate, int score)
        {
            EnsureQuestPdfLicense();

            var safeUser = SanitizeForFileName(userName);
            var safeCourse = SanitizeForFileName(courseTitle);

            var certificatesDirectory = Path.Combine(webRootPath, "certificates");
            Directory.CreateDirectory(certificatesDirectory);

            var fileName = $"certificate_{safeUser}_{safeCourse}_{issuedDate:yyyyMMddHHmmss}.pdf";
            var absolutePath = Path.Combine(certificatesDirectory, fileName);

            var paletteDark = "#0b0f19";
            var paletteAccent = "#f97316";
            var paletteLight = "#fef3c7";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.PageColor(paletteDark);
                    page.DefaultTextStyle(x => x.FontFamily("Montserrat").FontColor("#f8fafc"));

                    page.Content().Grid(grid =>
                    {
                        grid.Columns(12);

                        grid.Item(12).Background(paletteAccent).Height(6);

                        grid.Item(12).PaddingTop(40).AlignCenter().Column(column =>
                        {
                            column.Spacing(20);

                            column.Item().Text("Certificate of Completion")
                                .FontSize(38)
                                .Bold()
                                .FontColor(paletteLight);

                            column.Item().Text("Presented to")
                                .FontSize(18)
                                .FontColor("#e2e8f0");

                            column.Item().Text(userName)
                                .FontSize(32)
                                .SemiBold();

                            column.Item().Text("For successfully completing the course")
                                .FontSize(18)
                                .FontColor("#e2e8f0");

                            column.Item().Text(courseTitle)
                                .FontSize(26)
                                .Bold()
                                .FontColor(paletteLight);

                            column.Item().PaddingTop(10).Text($"Issued on: {issuedDate:MMMM dd, yyyy}")
                                .FontSize(16)
                                .FontColor("#cbd5f5");

                            column.Item().Text($"Final Score: {score}%")
                                .FontSize(16)
                                .FontColor("#cbd5f5");
                        });

                        grid.Item(6).PaddingTop(60).AlignLeft().Column(column =>
                        {
                            column.Item().LineHorizontal(1).LineColor(paletteAccent);
                            column.Item().Text("Program Director")
                                .FontSize(14)
                                .FontColor("#94a3b8");
                        });

                        grid.Item(6).PaddingTop(60).AlignRight().Column(column =>
                        {
                            column.Item().LineHorizontal(1).LineColor(paletteAccent);
                            column.Item().Text("FakeCoursera")
                                .FontSize(14)
                                .FontColor("#94a3b8");
                        });

                        grid.Item(12).PaddingTop(30).AlignCenter().Text("FakeCoursera - Elevate your skills")
                            .FontSize(12)
                            .FontColor("#64748b");
                    });
                });
            });

            document.GeneratePdf(absolutePath);

            var relativePath = Path.Combine("certificates", fileName).Replace('\\', '/');
            return relativePath;
        }

        private static string SanitizeForFileName(string value)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new string(value.Where(ch => !invalidChars.Contains(ch)).ToArray());
            return string.IsNullOrWhiteSpace(sanitized) ? "value" : sanitized.Replace(' ', '_').ToLowerInvariant();
        }
    }
}
