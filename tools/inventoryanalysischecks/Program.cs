using System.Text;
using Accounting.Services;
using eSoft.LaporanStock.View;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var local = new InventoryAnalysisRow { ItemCode = "LOCAL", NamaItem = "Item lokal", Satuan = "PCS", StockQty = 5, SoRemainingQty = 3, PoRemainingQty = 2, RecommendedPoQty = 4, PurchasePriceLocal = 1200, CurrencyCode = "USD" };
var foreign = new InventoryAnalysisRow { ItemCode = "FOREIGN", NamaItem = "Item asing", Satuan = "PCS", StockQty = 2, SoRemainingQty = 1, PoRemainingQty = 6, RecommendedPoQty = 3, PurchasePriceForeign = 1.25m, PurchasePriceLocal = 9999, CurrencyCode = " cny " };
var missingPrice = new InventoryAnalysisRow { ItemCode = "MISSING", NamaItem = "Harga tidak tersedia", RecommendedPoQty = 1 };
var missingCurrency = new InventoryAnalysisRow { ItemCode = "NO-CURRENCY", NamaItem = "Mata uang tidak tersedia", RecommendedPoQty = 1, PurchasePriceForeign = 5 };
Check(local.PurchaseRecommendationPrice == 1200 && local.PurchaseRecommendationCurrency == "IDR", "Harga lokal tidak menggunakan IDR dan Harga.");
Check(foreign.PurchaseRecommendationPrice == 1.25m && foreign.PurchaseRecommendationCurrency == "CNY", "Harga asing atau mata uang tidak sesuai.");
var manyRows = Enumerable.Range(0, 150).Select(i => new InventoryAnalysisRow { ItemCode = $"ITEM-{i:D4}", NamaItem = "Nama item rekomendasi yang cukup panjang", Satuan = "PCS", StockQty = i, SoRemainingQty = 3, PoRemainingQty = 2, RecommendedPoQty = 10, PurchasePriceLocal = 1234.5678m });
foreach (var rows in new[] { Array.Empty<InventoryAnalysisRow>(), new[] { local, foreign, missingPrice, missingCurrency }, manyRows.ToArray() })
{
    var pdf = InventoryAnalysisPdfExporter.GeneratePurchaseRecommendation(new DateTime(2026, 9, 26), rows, "Semua", "Semua", "");
    Check(pdf.Length > 1000 && Encoding.ASCII.GetString(pdf, 0, 5) == "%PDF-", "PDF rekomendasi PO tidak valid.");
}
Console.WriteLine("Inventory analysis PDF checks passed.");
