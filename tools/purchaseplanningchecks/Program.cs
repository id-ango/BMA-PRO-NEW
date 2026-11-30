using Accounting.Services.View;

void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
var today = new DateTime(2026, 9, 26);
PurchasePlanningRow Row(decimal stock, decimal po = 0, int days = 30) => new()
{
    ItemCode = "A", AsOfDate = today, LastSaleDate = today.AddDays(-days),
    SalesLast12Months = 120, CurrentStock = stock, OutstandingPo = po
};
var row = Row(5, 3);
Check(row.AverageMonthlySales == 10 && row.ForecastDemand == 20 && row.RecommendedPo == 12 && row.StockCoverage == 0.8m && row.RiskLevel == "Critical", "Forecast, recommendation or critical risk incorrect.");
var withSo = Row(10, 3); withSo.OutstandingSo = 15;
Check(withSo.TotalDemand == 20 && withSo.SoShortage == 2 && withSo.RecommendedPo == 7, "Forecast and SO must not be added together.");
Check(withSo.GrossStockCoverage == 1.3m && withSo.StockCoverage == 1.3m && withSo.CoverageAfterSo == -0.2m && withSo.RiskLevel == "High", "Coverage must use the larger demand without double-counting SO.");
var largerSo = Row(10, 3); largerSo.OutstandingSo = 30;
Check(largerSo.TotalDemand == 30 && largerSo.SoShortage == 17 && largerSo.RecommendedPo == 17 && largerSo.StockCoverage < 1 && largerSo.RiskLevel == "Critical", "SO above forecast must drive the recommendation and risk.");
var coveredSo = Row(10, 20); coveredSo.OutstandingSo = 10;
Check(coveredSo.SoShortage == 0 && coveredSo.RecommendedPo == 0 && coveredSo.StockCoverage == 3 && coveredSo.RiskLevel == "Safe", "Existing PO covering demand must not trigger a new order.");
var committedStock = Row(130); committedStock.OutstandingSo = 20;
Check(committedStock.GrossStockCoverage == 13 && committedStock.CoverageAfterSo == 11 && !committedStock.IsOverstock, "SO allocation must be considered in overstock classification.");
Check(Row(10).RiskLevel == "High" && Row(20).RiskLevel == "Medium" && Row(30).RiskLevel == "Safe", "Risk boundary incorrect.");
Check(Row(130).RecommendedPo == 0 && Row(120).IsOverstock == false && Row(121).IsOverstock, "Overstock boundary or negative recommendation incorrect.");
Check(!Row(0, days: 90).IsSlowMoving && Row(0, days: 91).IsSlowMoving && !Row(0, days: 180).IsDeadStock && Row(0, days: 181).IsDeadStock, "Aging boundaries incorrect.");
Check(!Row(0, days: 91).IsEligible && !Row(0, days: 181).IsEligible, "Slow/dead items must not be recommended.");
var unknown = Row(5); unknown.LastSaleDate = null;
Check(!unknown.IsDeadStock && !unknown.IsSlowMoving && !unknown.IsEligible, "Unknown last sale must be flagged, not treated as dead or recommended.");
var noSales = Row(10); noSales.SalesLast12Months = 0;
Check(noSales.StockCoverage == null && noSales.RiskLevel == "Tidak tersedia" && noSales.RecommendedPo == 0, "Zero sales handling incorrect.");
noSales.OutstandingSo = 15; noSales.LastSaleDate = null;
Check(noSales.SoShortage == 5 && noSales.RecommendedPo == 5 && noSales.RiskLevel == "High" && !noSales.IsEligible && noSales.GrossStockCoverage == null, "SO shortage without sales must remain visible for manual review.");
var slowWithSo = Row(0, days: 181); slowWithSo.OutstandingSo = 7;
Check(slowWithSo.SoShortage == 7 && slowWithSo.RecommendedPo == 20 && !slowWithSo.IsEligible, "Dead-stock SO shortage must be reviewed manually, not lost.");
row.MonthsWithSales = 5; Check(!row.IsConsistent, "Five months must not be consistent.");
row.MonthsWithSales = 6; Check(row.IsConsistent, "Six months must be consistent.");
var high = Row(10); high.ItemCode = "HIGH";
var critical = Row(0); critical.ItemCode = "CRITICAL";
var report = new PurchasePlanningReport { Rows = new() { high, critical, Row(0, days: 91) } };
Check(report.Recommended.Select(x => x.ItemCode).SequenceEqual(new[] { "CRITICAL", "HIGH" }), "Priority ordering or exclusions incorrect.");
var inactive = Row(0); inactive.IsDisabled = true;
Check(!inactive.IsEligible && inactive.ExclusionReason == "Item nonaktif", "Disabled items must not be recommended automatically.");
Console.WriteLine("Purchase planning checks passed.");
