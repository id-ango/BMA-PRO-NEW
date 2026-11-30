namespace Accounting.Services.View;

public sealed class PurchasePlanningRow
{
    public string ItemCode { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string Supplier { get; set; } = "";
    public bool IsDisabled { get; set; }
    public decimal CurrentStock { get; set; }
    public decimal InventoryValue { get; set; }
    public decimal OutstandingPo { get; set; }
    public decimal OutstandingSo { get; set; }
    public decimal SalesThisMonth { get; set; }
    public decimal SalesYtd { get; set; }
    public decimal SalesLast12Months { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal RevenueYtd { get; set; }
    public decimal ProfitYtd { get; set; }
    public int MonthsWithSales { get; set; }
    public DateTime? LastSaleDate { get; set; }
    public DateTime AsOfDate { get; set; }
    public int LeadTimeMonths { get; set; } = 2;
    public decimal AverageMonthlySales => SalesLast12Months / 12m;
    public decimal ForecastDemand => AverageMonthlySales * LeadTimeMonths;
    public decimal TotalDemand => Math.Max(ForecastDemand, OutstandingSo);
    public decimal SoShortage => Math.Max(0, OutstandingSo - CurrentStock - OutstandingPo);
    public decimal RecommendedPo => Math.Max(0, TotalDemand - CurrentStock - OutstandingPo);
    public decimal? GrossStockCoverage => AverageMonthlySales > 0 ? (CurrentStock + OutstandingPo) / AverageMonthlySales : null;
    public decimal? StockCoverage => TotalDemand > 0 && LeadTimeMonths > 0 ? (CurrentStock + OutstandingPo) * LeadTimeMonths / TotalDemand : null;
    public decimal? CoverageAfterSo => AverageMonthlySales > 0 ? (CurrentStock + OutstandingPo - OutstandingSo) / AverageMonthlySales : null;
    public string RiskLevel => !StockCoverage.HasValue ? "Tidak tersedia" : StockCoverage < LeadTimeMonths * 0.5m ? "Critical" : StockCoverage < LeadTimeMonths ? "High" : StockCoverage < LeadTimeMonths * 1.5m ? "Medium" : "Safe";
    public int? DaysSinceLastSale => LastSaleDate.HasValue ? (AsOfDate.Date - LastSaleDate.Value.Date).Days : null;
    public bool IsDeadStock => DaysSinceLastSale > 180;
    public bool IsSlowMoving => DaysSinceLastSale > 90;
    public bool IsOverstock => CoverageAfterSo > 12;
    public bool IsEligible => RecommendedPo > 0 && !IsDisabled && !IsSlowMoving && !IsOverstock && LastSaleDate.HasValue;
    public bool IsConsistent => MonthsWithSales >= 6;
    public string ExclusionReason => IsDisabled ? "Item nonaktif" : !LastSaleDate.HasValue ? "Tanggal penjualan tidak tersedia" : IsDeadStock ? "Dead stock (>180 hari)" : IsSlowMoving ? "Slow moving (>90 hari)" : IsOverstock ? "Coverage >12 bulan" : "";
}

public sealed record PurchasePlanningSalesPeriod(string Label, decimal Current, decimal Previous);
public sealed record MissedForecastRow(string Supplier, string PoNumber, DateTime PoDate, string ItemCode, string ItemName, int PriorSalesMonths, decimal SubsequentSalesQty, decimal SubsequentOrderQty, string LaterPoNumbers);

public sealed class PurchasePlanningReport
{
    public DateTime AsOfDate { get; set; }
    public List<PurchasePlanningRow> Rows { get; set; } = new();
    public List<PurchasePlanningSalesPeriod> SalesPeriods { get; set; } = new();
    public List<MissedForecastRow> MissedForecast { get; set; } = new();
    public int UnallocatedSalesDocuments { get; set; }
    public int UnmatchedOpenOrderItemCount { get; set; }
    public IEnumerable<PurchasePlanningRow> Recommended => Rows.Where(x => x.IsEligible)
        .OrderBy(x => x.RiskLevel == "Critical" ? 0 : x.RiskLevel == "High" ? 1 : 2)
        .ThenByDescending(x => x.AverageMonthlySales)
        .ThenByDescending(x => x.IsConsistent)
        .ThenByDescending(x => x.RevenueYtd)
        .ThenByDescending(x => x.ProfitYtd)
        .ThenByDescending(x => x.MonthsWithSales)
        .ThenBy(x => x.ItemCode);
}
