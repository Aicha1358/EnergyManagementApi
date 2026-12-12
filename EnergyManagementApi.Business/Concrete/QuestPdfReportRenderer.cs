using System.Globalization;
using System.Text.RegularExpressions;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Common.Dto.Reports;
using EnergyManagementApi.Common.Enum;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EnergyManagementApi.Business.Concrete
{
    /// <summary>A4 report: house summary, key figures, rooms, appliances, months and recommendations.</summary>
    public class QuestPdfReportRenderer : IReportPdfRenderer
    {
        private const string Accent = "#0F766E";
        private const string AccentLight = "#CCFBF1";
        private const string Ink = "#1F2937";
        private const string Muted = "#6B7280";
        private const string Line = "#E5E7EB";
        private const string Zebra = "#F9FAFB";
        private const string White = "#FFFFFF";

        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        static QuestPdfReportRenderer()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] Render(ReportDto report)
            => Document.Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor(Ink));
                page.Header().Element(c => Header(c, report));
                page.Content().PaddingVertical(12).Element(c => Content(c, report));
                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text($"Generated {report.GeneratedAt:yyyy-MM-dd HH:mm} UTC · Energy Management System").FontSize(7).FontColor(Muted);
                    row.AutoItem().Text(t =>
                    {
                        t.DefaultTextStyle(x => x.FontSize(7).FontColor(Muted));
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            }))
            .WithMetadata(new DocumentMetadata { Title = $"Energy report - {report.HouseName}", Author = "Energy Management System" })
            .GeneratePdf();

        private static void Header(IContainer container, ReportDto r)
            => container.Background(Accent).Padding(14).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("ENERGY CONSUMPTION REPORT").FontSize(8).FontColor(AccentLight).SemiBold().LetterSpacing(0.08f);
                    col.Item().Text(r.HouseName).FontSize(18).Bold().FontColor(Colors.White);
                    col.Item().Text($"{r.City}{(string.IsNullOrWhiteSpace(r.Address) ? "" : " · " + r.Address)}").FontColor(AccentLight);
                });
                row.AutoItem().AlignRight().AlignMiddle().Column(col =>
                {
                    col.Item().AlignRight().Text($"{r.From:dd.MM.yyyy} – {r.To:dd.MM.yyyy}").FontSize(11).SemiBold().FontColor(Colors.White);
                    col.Item().AlignRight().Text($"{r.Days} days · {Words(r.Scenario.ToString())} scenario").FontColor(AccentLight);
                });
            });

        private static void Content(IContainer container, ReportDto r)
            => container.Column(col =>
            {
                col.Spacing(14);

                col.Item().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontColor(Muted));
                    t.Span("Owner ").SemiBold(); t.Span($"{r.OwnerName}   ");
                    t.Span("Home ").SemiBold(); t.Span($"{Words(r.HouseType.ToString())}, {Num(r.AreaM2, 0)} m², {r.ResidentCount} residents   ");
                    t.Span("Heating ").SemiBold(); t.Span($"{Words(r.HeatingType.ToString())}   ");
                    t.Span("Tariff ").SemiBold(); t.Span(r.TariffName);
                });

                col.Item().Row(row =>
                {
                    row.Spacing(8);
                    Kpi(row.RelativeItem(), "Total use", $"{Num(r.TotalKwh, 1)} kWh");
                    Kpi(row.RelativeItem(), "Total cost", Tl(r.TotalCostTl));
                    Kpi(row.RelativeItem(), "Daily average", $"{Num(r.DailyAverageKwh, 2)} kWh · {Tl(r.DailyAverageCostTl)}");
                    Kpi(row.RelativeItem(), "Standby", $"{Num(r.StandbyKwh, 1)} kWh ({Num(r.TotalKwh > 0 ? r.StandbyKwh * 100 / r.TotalKwh : 0, 1)}%)");
                });

                col.Item().Element(c => Section(c, "Rooms"));
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(3); c.RelativeColumn(1.2f); c.RelativeColumn(1.4f); c.RelativeColumn(1.4f); c.RelativeColumn(3); });
                    HeaderRow(table, "Room", ">Appliances", ">kWh", ">Cost", "Share");
                    var i = 0;
                    foreach (var room in r.Rooms)
                    {
                        var bg = i++ % 2 == 1 ? Zebra : White;
                        Cell(table, bg).Text(room.RoomName);
                        Cell(table, bg).AlignRight().Text(room.RoomId.HasValue ? room.ApplianceCount.ToString(Tr) : "–");
                        Cell(table, bg).AlignRight().Text(Num(room.TotalKwh, 2));
                        Cell(table, bg).AlignRight().Text(Tl(room.CostTl));
                        Cell(table, bg).Element(c => ShareBar(c, room.SharePercent));
                    }
                });

                col.Item().Element(c => Section(c, "Appliances"));
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(2.6f); c.RelativeColumn(1.8f); c.RelativeColumn(1.8f); c.RelativeColumn(0.8f); c.RelativeColumn(1); c.RelativeColumn(1.2f); c.RelativeColumn(1.1f); c.RelativeColumn(1.2f); c.RelativeColumn(0.9f); });
                    HeaderRow(table, "Appliance", "Category", "Room", "Class", ">Power W", ">kWh", ">Standby", ">Cost", ">Share");
                    var i = 0;
                    foreach (var a in r.Appliances)
                    {
                        var bg = i++ % 2 == 1 ? Zebra : White;
                        Cell(table, bg).Text(a.DeviceName).SemiBold();
                        Cell(table, bg).Text(a.CategoryName ?? "–");
                        Cell(table, bg).Text(a.RoomName ?? "–");
                        Cell(table, bg).Text(a.EnergyClass ?? "–");
                        Cell(table, bg).AlignRight().Text(a.RatedPowerW?.ToString("N0", Tr) ?? "–");
                        Cell(table, bg).AlignRight().Text(Num(a.TotalKwh, 2));
                        Cell(table, bg).AlignRight().Text(Num(a.StandbyKwh, 2));
                        Cell(table, bg).AlignRight().Text(Tl(a.CostTl));
                        Cell(table, bg).AlignRight().Text($"{Num(a.SharePercent, 1)}%");
                    }
                });

                if (r.Months.Count > 0)
                {
                    col.Item().Element(c => Section(c, "Months"));
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(1); c.RelativeColumn(1.5f); c.RelativeColumn(1.5f); c.RelativeColumn(2.5f); });
                        HeaderRow(table, "Month", ">Days", ">kWh", ">Cost", "Goal");
                        var i = 0;
                        foreach (var m in r.Months)
                        {
                            var bg = i++ % 2 == 1 ? Zebra : White;
                            Cell(table, bg).Text(new DateTime(m.Year, m.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture));
                            Cell(table, bg).AlignRight().Text(m.Days.ToString(Tr));
                            Cell(table, bg).AlignRight().Text(Num(m.TotalKwh, 1));
                            Cell(table, bg).AlignRight().Text(Tl(m.CostTl));
                            Cell(table, bg).Text(GoalText(m));
                        }
                    });
                }

                if (r.Recommendations.Count > 0)
                {
                    col.Item().Element(c => Section(c, "Recommendations"));
                    foreach (var rec in r.Recommendations)
                    {
                        col.Item().BorderLeft(3).BorderColor(rec.Status == RecommendationStatus.Applied ? Muted : Accent).PaddingLeft(8).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"{Words(rec.RecType.ToString())} · {rec.Status}").FontSize(7).FontColor(Muted).SemiBold();
                                c.Item().Text(rec.Message);
                            });
                            row.ConstantItem(90).AlignRight().AlignMiddle().Text($"≈ {Tl(rec.EstSavingTl)}/month").SemiBold().FontColor(Accent);
                        });
                    }
                }
            });

        private static void Kpi(IContainer container, string label, string value)
            => container.Border(1).BorderColor(Line).Background(Zebra).Padding(8).Column(col =>
            {
                col.Item().Text(label.ToUpperInvariant()).FontSize(7).FontColor(Muted).SemiBold();
                col.Item().Text(value).FontSize(11).Bold().FontColor(Accent);
            });

        private static void Section(IContainer container, string title)
            => container.BorderBottom(1).BorderColor(Line).PaddingBottom(3).Text(title).FontSize(12).Bold().FontColor(Ink);

        /// <summary>Column titles; a leading ">" right-aligns a numeric column.</summary>
        private static void HeaderRow(TableDescriptor table, params string[] titles)
            => table.Header(header =>
            {
                foreach (var title in titles)
                {
                    var cell = header.Cell().Background(AccentLight).PaddingVertical(4).PaddingHorizontal(5);
                    var right = title.StartsWith('>');
                    (right ? cell.AlignRight() : cell).Text(right ? title[1..] : title).FontSize(8).SemiBold().FontColor(Accent);
                }
            });

        private static IContainer Cell(TableDescriptor table, string background)
            => table.Cell().Background(background).BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).PaddingHorizontal(5);

        private static void ShareBar(IContainer container, decimal percent)
            => container.AlignMiddle().Row(row =>
            {
                var share = (float)Math.Clamp(percent, 0, 100);
                row.ConstantItem(34).Text($"{Num(percent, 1)}%");
                row.RelativeItem().AlignMiddle().Height(6).Row(bar =>
                {
                    if (share > 0) bar.RelativeItem(share).Background(Accent);
                    if (share < 100) bar.RelativeItem(100 - share).Background(Line);
                });
            });

        private static string GoalText(ReportMonthDto m)
        {
            var parts = new List<string>();
            if (m.GoalKwh is > 0) parts.Add($"{Num(m.GoalKwh.Value, 0)} kWh ({(m.TotalKwh <= m.GoalKwh ? "met" : "exceeded")})");
            if (m.GoalCostTl is > 0) parts.Add($"{Tl(m.GoalCostTl.Value)} ({(m.CostTl <= m.GoalCostTl ? "met" : "exceeded")})");
            return parts.Count > 0 ? string.Join(", ", parts) : "–";
        }

        private static string Num(decimal value, int decimals) => value.ToString("N" + decimals, Tr);
        private static string Tl(decimal value) => $"{value.ToString("N2", Tr)} TL";

        /// <summary>"NaturalGasBoiler" → "Natural gas boiler".</summary>
        private static string Words(string pascal)
        {
            var words = Regex.Replace(pascal, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();
            return words.Length > 0 ? char.ToUpperInvariant(words[0]) + words[1..] : words;
        }
    }
}
