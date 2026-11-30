using Accounting.Services.View;
using eSoft.Order.Data;
using eSoft.Penjualan.Data;
using eSoft.Persediaan.Data;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Services;

public sealed class PurchasePlanningService
{
    private readonly DbContextPersediaan inventory;
    private readonly DbContextJual sales;
    private readonly DbContextOrder orders;

    public PurchasePlanningService(DbContextPersediaan inventory, DbContextJual sales, DbContextOrder orders)
    {
        this.inventory = inventory;
        this.sales = sales;
        this.orders = orders;
    }

    public async Task<PurchasePlanningReport> LoadAsync()
    {
        var today = DateTime.Today;
        var end = today.AddDays(1);
        var yearStart = new DateTime(today.Year, 1, 1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var historyStart = today.AddMonths(-12).AddDays(1);
        var comparisonStart = new DateTime(today.Year - 1, 1, 1);
        var salesStart = historyStart < comparisonStart ? historyStart : comparisonStart;
        var report = new PurchasePlanningReport { AsOfDate = today };

        var openOrders = await orders.PoTransDs.AsNoTracking()
            .Where(x => (x.Kode == "71" || x.Kode == "76") && x.PoTransH.Cek == "1" && x.Qty > x.QtyBo)
            .GroupBy(x => new { x.Kode, x.ItemCode })
            .Select(g => new { g.Key.Kode, Item = g.Key.ItemCode, Qty = g.Sum(x => x.Qty - x.QtyBo) }).ToListAsync();
        var openItemCodes = openOrders.Select(x => Key(x.Item)).ToHashSet();
        var items = await inventory.IcItems.AsNoTracking()
            .Select(x => new { x.ItemCode, x.NamaItem, x.SupplierCode, x.Qty, x.Cost, x.Disabled }).ToListAsync();
        var groups = items.Where(x => !string.IsNullOrWhiteSpace(x.ItemCode))
            .GroupBy(x => Key(x.ItemCode))
            .Where(g => g.Any(x => !x.Disabled || x.Qty != 0) || openItemCodes.Contains(g.Key));
        var rows = groups.ToDictionary(g => g.Key, g => new PurchasePlanningRow
            {
                ItemCode = g.First().ItemCode, ItemName = g.First().NamaItem ?? "", Supplier = Key(g.First().SupplierCode),
                IsDisabled = g.All(x => x.Disabled),
                CurrentStock = g.Sum(x => x.Qty), InventoryValue = g.Sum(x => x.Cost), AsOfDate = today
            });
        report.Rows = rows.Values.ToList();
        report.UnmatchedOpenOrderItemCount = openItemCodes.Count(code => !rows.ContainsKey(code));

        foreach (var order in openOrders)
            if (rows.TryGetValue(Key(order.Item), out var row))
            {
                if (order.Kode == "71") row.OutstandingPo += order.Qty;
                else row.OutstandingSo += order.Qty;
            }

        var lastSales = await sales.OeTransDs.AsNoTracking()
            .Where(x => x.OeTransH.Kode == "94" && x.OeTransH.Tanggal < end)
            .GroupBy(x => x.ItemCode).Select(g => new { Item = g.Key, Date = g.Max(x => x.OeTransH.Tanggal) }).ToListAsync();
        foreach (var sale in lastSales)
            if (rows.TryGetValue(Key(sale.Item), out var row)) row.LastSaleDate = sale.Date;

        var headers = await sales.OeTransHs.AsNoTracking()
            .Where(x => x.Tanggal >= salesStart && x.Tanggal < end && (x.Kode == "94" || x.Kode == "95"))
            .Select(x => new { Id = x.OeTransHId, x.Tanggal, x.Kode, x.Jumlah }).ToListAsync();
        var details = await sales.OeTransDs.AsNoTracking()
            .Where(x => x.OeTransH.Tanggal >= salesStart && x.OeTransH.Tanggal < end && (x.OeTransH.Kode == "94" || x.OeTransH.Kode == "95"))
            .GroupBy(x => new { x.OeTransHId, x.ItemCode })
            .Select(g => new { Id = g.Key.OeTransHId, Item = g.Key.ItemCode, Qty = g.Sum(x => x.Qty), Amount = g.Sum(x => x.Jumlah), Cost = g.Sum(x => x.Cost) }).ToListAsync();
        var detailByHeader = details.ToLookup(x => x.Id);
        var salesMonths = new Dictionary<string, HashSet<(int, int)>>();
        foreach (var header in headers)
        {
            var sign = header.Kode == "95" ? -1 : 1;
            var lines = detailByHeader[header.Id].ToList();
            var basis = lines.Sum(x => x.Amount);
            if (basis == 0) report.UnallocatedSalesDocuments++;
            foreach (var line in lines)
            {
                var key = Key(line.Item);
                if (!rows.TryGetValue(key, out var row)) continue;
                var quantity = sign * line.Qty;
                var revenue = basis == 0 ? 0 : sign * header.Jumlah * line.Amount / basis;
                if (header.Tanggal >= historyStart)
                {
                    row.SalesLast12Months += quantity;
                    if (header.Kode == "94" && line.Qty > 0)
                    {
                        if (!salesMonths.TryGetValue(key, out var months)) salesMonths[key] = months = new();
                        months.Add((header.Tanggal.Year, header.Tanggal.Month));
                    }
                }
                if (header.Tanggal >= yearStart)
                {
                    row.SalesYtd += quantity;
                    row.RevenueYtd += revenue;
                    row.ProfitYtd += revenue - sign * line.Cost;
                }
                if (header.Tanggal >= monthStart)
                {
                    row.SalesThisMonth += quantity;
                    row.RevenueThisMonth += revenue;
                }
            }
        }
        foreach (var row in report.Rows)
        {
            row.SalesLast12Months = Math.Max(0, row.SalesLast12Months);
            row.MonthsWithSales = salesMonths.TryGetValue(Key(row.ItemCode), out var months) ? months.Count : 0;
        }

        decimal SalesBetween(DateTime start, DateTime finish) => headers.Where(x => x.Tanggal >= start && x.Tanggal < finish).Sum(x => (x.Kode == "95" ? -1 : 1) * x.Jumlah);
        var previousMonthStart = monthStart.AddMonths(-1);
        var previousMonthEnd = previousMonthStart.AddDays(Math.Min(today.Day, DateTime.DaysInMonth(previousMonthStart.Year, previousMonthStart.Month)));
        var lastYearMonthStart = monthStart.AddYears(-1);
        var lastYearMonthEnd = lastYearMonthStart.AddDays(Math.Min(today.Day, DateTime.DaysInMonth(lastYearMonthStart.Year, lastYearMonthStart.Month)));
        report.SalesPeriods.Add(new("Bulan berjalan vs bulan lalu (sampai tanggal setara)", SalesBetween(monthStart, end), SalesBetween(previousMonthStart, previousMonthEnd)));
        report.SalesPeriods.Add(new("Bulan berjalan vs tahun lalu (sampai tanggal setara)", SalesBetween(monthStart, end), SalesBetween(lastYearMonthStart, lastYearMonthEnd)));
        report.SalesPeriods.Add(new("YTD vs YTD tahun lalu", SalesBetween(yearStart, end), SalesBetween(yearStart.AddYears(-1), today.AddYears(-1).AddDays(1))));

        var purchaseHeaders = await orders.PoTransHs.AsNoTracking().Where(x => x.Kode == "71" && x.Tanggal < end && x.Vendor != null && x.Vendor != "")
            .Select(x => new { Id = x.PoTransHId, x.Vendor, x.NoLpb, x.Tanggal }).ToListAsync();
        var itemSuppliers = report.Rows.Select(x => x.Supplier).Where(x => x.Length > 0).ToHashSet();
        var latest = purchaseHeaders.Where(x => itemSuppliers.Contains(Key(x.Vendor)))
            .GroupBy(x => Key(x.Vendor)).Select(g => g.OrderByDescending(x => x.Tanggal).ThenByDescending(x => x.Id).First()).ToList();
        if (latest.Count == 0) return report;
        var earliest = latest.Min(x => x.Tanggal.Date);
        var latestIds = latest.Select(x => x.Id).ToHashSet();
        var purchaseLines = await orders.PoTransDs.AsNoTracking().Where(x => x.Kode == "71" && x.PoTransH.Tanggal >= earliest && x.PoTransH.Tanggal < end)
            .Select(x => new { x.PoTransHId, x.ItemCode }).ToListAsync();
        var poItems = purchaseLines.Where(x => latestIds.Contains(x.PoTransHId)).ToLookup(x => x.PoTransHId, x => Key(x.ItemCode));
        var purchaseLookup = purchaseLines.ToLookup(x => Key(x.ItemCode), x => x.PoTransHId);
        var purchaseById = purchaseHeaders.ToDictionary(x => x.Id);
        var historicalSales = await sales.OeTransDs.AsNoTracking().Where(x => x.OeTransH.Kode == "94" && x.OeTransH.Tanggal >= earliest.AddMonths(-12) && x.OeTransH.Tanggal < end)
            .GroupBy(x => new { x.ItemCode, x.OeTransH.Tanggal })
            .Select(g => new { Item = g.Key.ItemCode, Date = g.Key.Tanggal, Qty = g.Sum(x => x.Qty) }).ToListAsync();
        var salesByItem = historicalSales.ToLookup(x => Key(x.Item));
        var customerOrders = await orders.PoTransDs.AsNoTracking().Where(x => x.Kode == "76" && x.PoTransH.Tanggal >= earliest && x.PoTransH.Tanggal < end)
            .GroupBy(x => new { x.ItemCode, x.PoTransH.Tanggal })
            .Select(g => new { Item = g.Key.ItemCode, Date = g.Key.Tanggal, Qty = g.Sum(x => x.Qty) }).ToListAsync();
        var ordersByItem = customerOrders.ToLookup(x => Key(x.Item));
        foreach (var po in latest)
        {
            var included = poItems[po.Id].ToHashSet();
            foreach (var row in report.Rows.Where(x => x.Supplier == Key(po.Vendor) && !included.Contains(Key(x.ItemCode))))
            {
                var key = Key(row.ItemCode);
                var priorMonths = salesByItem[key].Where(x => x.Date >= po.Tanggal.Date.AddMonths(-12) && x.Date < po.Tanggal.Date && x.Qty > 0).Select(x => (x.Date.Year, x.Date.Month)).Distinct().Count();
                if (priorMonths < 6) continue;
                var subsequentSales = salesByItem[key].Where(x => x.Date.Date > po.Tanggal.Date).Sum(x => x.Qty);
                var subsequentOrders = ordersByItem[key].Where(x => x.Date.Date > po.Tanggal.Date).Sum(x => x.Qty);
                if (subsequentSales <= 0 && subsequentOrders <= 0) continue;
                var later = purchaseLookup[key].Distinct().Where(id => purchaseById.TryGetValue(id, out var h) && h.Tanggal.Date > po.Tanggal.Date)
                    .Select(id => purchaseById[id].NoLpb).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
                report.MissedForecast.Add(new(po.Vendor, po.NoLpb, po.Tanggal, row.ItemCode, row.ItemName, priorMonths, subsequentSales, subsequentOrders, string.Join(", ", later)));
            }
        }
        return report;
    }

    private static string Key(string value) => (value ?? "").Trim().ToUpperInvariant();
}
