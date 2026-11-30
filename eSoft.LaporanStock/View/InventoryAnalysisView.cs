using System;
using System.Collections.Generic;
using System.Linq;

namespace eSoft.LaporanStock.View
{
    public class InventoryAnalysisReport
    {
        public DateTime AsOfDate { get; set; }
        public int AgingThresholdDays { get; set; } = 180;
        public int SalesHistoryMonths { get; set; } = 12;
        public int CoverageMonths { get; set; } = 3;
        public int LeadTimeMonths { get; set; } = 2;
        public int SafetyStockMonths { get; set; } = 1;
        public List<InventoryAnalysisRow> Rows { get; set; } = new();

        public decimal TotalStockValue => Rows.Sum(x => x.StockValue);
        public decimal DeadStockValue => Rows.Where(x => x.IsDeadStock).Sum(x => x.StockValue);
        public decimal SlowMovingValue => Rows.Where(x => x.IsSlowMoving).Sum(x => x.StockValue);
        public decimal TotalSoRemainingValue => Rows.Sum(x => x.SoRemainingValue);
        public decimal TotalPoRemainingValue => Rows.Sum(x => x.PoRemainingValue);
        public decimal TotalRecommendedPoValue => Rows.Sum(x => x.RecommendedPoValue);
        public decimal TotalStockQty => Rows.Sum(x => x.StockQty);
        public int DeadStockCount => Rows.Count(x => x.IsDeadStock);
        public int HighRiskCount => Rows.Count(x => x.Status == "Risiko Tinggi");

        public IEnumerable<InventoryAnalysisRow> TopValueRows => Rows
            .OrderByDescending(x => x.StockValue)
            .Take(30);

        public IEnumerable<InventoryAnalysisRow> TopAgingRows => Rows
            .Where(x => x.StockQty > 0)
            .OrderByDescending(x => x.DaysSinceLastOut ?? int.MaxValue)
            .ThenByDescending(x => x.StockValue)
            .Take(30);

        public string ExecutiveSummary
        {
            get
            {
                if (!Rows.Any())
                    return "Tidak terdapat data persediaan untuk dianalisis.";

                var deadPercentage = TotalStockValue == 0 ? 0 : DeadStockValue / TotalStockValue * 100;
                return $"Per tanggal {AsOfDate:dd-MM-yyyy}, total nilai persediaan tercatat sebesar {TotalStockValue:N0}. " +
                       $"Sebanyak {DeadStockCount:N0} item dikategorikan sebagai persediaan dengan pergerakan rendah atau tidak bergerak " +
                       $"lebih dari {AgingThresholdDays} hari, dengan nilai {DeadStockValue:N0} ({deadPercentage:N1}%). " +
                       $"Sisa kebutuhan SO tercatat {Rows.Sum(x => x.SoRemainingQty):N2}, sedangkan PO yang masih outstanding sebesar {Rows.Sum(x => x.PoRemainingQty):N2}. " +
                       $"Berdasarkan histori penjualan {SalesHistoryMonths} bulan dan coverage {CoverageMonths} bulan, estimasi nilai PO yang direkomendasikan adalah {TotalRecommendedPoValue:N0}.";
            }
        }
    }

    public class InventoryAnalysisRow
    {
        public string ItemCode { get; set; }
        public string NamaItem { get; set; }
        public string Satuan { get; set; }
        public string Divisi { get; set; }
        public string Category { get; set; }
        public string JenisItem { get; set; }
        public string Lokasi { get; set; }
        public decimal StockQty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal PurchasePriceForeign { get; set; }
        public decimal PurchasePriceLocal { get; set; }
        public string CurrencyCode { get; set; }
        public decimal PurchaseRecommendationPrice => PurchasePriceForeign > 0 ? PurchasePriceForeign : PurchasePriceLocal;
        public string PurchaseRecommendationCurrency => PurchasePriceForeign > 0 ? CurrencyCode?.Trim().ToUpperInvariant() : "IDR";
        public decimal StockValue => StockQty * UnitCost;
        public DateTime? LastOutDate { get; set; }
        public int? DaysSinceLastOut { get; set; }
        public int AgingThresholdDays { get; set; } = 180;
        public decimal SoRemainingQty { get; set; }
        public decimal SoRemainingValue => SoRemainingQty * UnitCost;
        public decimal PoRemainingQty { get; set; }
        public decimal PoRemainingValue => PoRemainingQty * UnitCost;
        public decimal NetAdjustmentQty { get; set; }
        public decimal ProjectedQtyAfterPo => StockQty + PoRemainingQty;
        public decimal SalesQty12Months { get; set; }
        public decimal AverageMonthlySales { get; set; }
        public decimal DemandCoverageQty { get; set; }
        public decimal RecommendedPoQty { get; set; }
        public decimal RecommendedPoValue => RecommendedPoQty * UnitCost;
        public decimal SalesSameMonthLastYearQty { get; set; }
        public decimal SalesFuturePeriodLastYearQty { get; set; }
        public decimal AverageMonthlySalesLastYear { get; set; }
        public decimal SeasonalIndex { get; set; }
        public decimal SeasonalAverageMonthlySales { get; set; }
        public decimal SeasonalDemandCoverageQty { get; set; }
        public decimal SeasonalRecommendedPoQty { get; set; }
        public decimal SeasonalRecommendedPoValue => SeasonalRecommendedPoQty * UnitCost;
        public bool HasSeasonalData => SalesSameMonthLastYearQty > 0 || SalesFuturePeriodLastYearQty > 0 || AverageMonthlySalesLastYear > 0;
        public bool HasSeasonalRecommendation => SeasonalRecommendedPoQty > 0;
        public string DemandAnalysisReason { get; set; }
        public bool HasPurchaseRecommendation => RecommendedPoQty > 0;
        public string Status { get; set; }
        public string Recommendation { get; set; }

        public bool IsSparePart => string.Equals(JenisItem, "Sparepart", StringComparison.OrdinalIgnoreCase);
        public bool IsDeadStock => StockQty > 0 && SoRemainingQty <= 0 && (!LastOutDate.HasValue || (DaysSinceLastOut ?? 0) >= AgingThresholdDays);
        public bool IsSlowMoving => StockQty > 0 && DaysSinceLastOut.HasValue && DaysSinceLastOut.Value >= 90;
    }

    public static class InventoryAnalysisClassification
    {
        public static string Classify(string category, string divisi, string acctSet, string namaItem)
        {
            var source = string.Join(" ", category, divisi, acctSet, namaItem).ToUpperInvariant();
            return source.Contains("SPARE") || source.Contains("SUKU CADANG") ? "Sparepart" : "Umum";
        }

        public static string GetStatus(InventoryAnalysisRow row, int agingThresholdDays)
        {
            if (row.StockQty <= 0)
            {
                if (row.SoRemainingQty > 0)
                    return "Stock Kosong - Ada SO";
                if (row.PoRemainingQty > 0)
                    return "Stock Kosong - Ada PO";
                if (row.SalesQty12Months > 0)
                    return "Stock Habis - Tanpa Pesanan";
                return "Tidak ada stock";
            }

            // Jika ada permintaan SO aktif yang melebihi stock fisik saat ini
            if (row.SoRemainingQty > row.StockQty && row.PoRemainingQty <= row.SoRemainingQty - row.StockQty)
                return "Prioritas SO";

            // Jika stock sudah terikat pesanan pelanggan (SO) yang aktif
            if (row.SoRemainingQty > 0)
            {
                if (row.SoRemainingQty >= row.StockQty)
                    return "Alokasi SO (Siap Kirim)";

                // Ada SO sebagian, sisa stock di atas SO lama tidak keluar
                if ((!row.LastOutDate.HasValue || row.DaysSinceLastOut >= agingThresholdDays) && row.StockValue > 0)
                    return "Sebagian Alokasi SO";
            }

            if ((!row.LastOutDate.HasValue || row.DaysSinceLastOut >= agingThresholdDays) && row.StockValue > 0)
                return row.IsSparePart ? "Sparepart utilisasi rendah" : "Dead Stock";

            if (row.PoRemainingQty > row.SoRemainingQty + row.StockQty)
            {
                if (!row.LastOutDate.HasValue || row.DaysSinceLastOut >= 90)
                    return "Risiko Over Stock";

                return "PO Tanpa Kebutuhan SO";
            }
            if (row.DaysSinceLastOut >= 90)
                return "Slow Moving";
            return "Normal";
        }

        public static string GetRecommendation(string status, bool isSparePart)
        {
            return status switch
            {
                "Prioritas SO" => "Prioritaskan pemenuhan pesanan pelanggan (SO) dan percepat pembelian atau pengiriman.",
                "Alokasi SO (Siap Kirim)" => "Stock sudah terikat pesanan pelanggan (SO). Segera proses pengiriman (Surat Jalan/DO) ke customer. Jangan clearance atau promo.",
                "Sebagian Alokasi SO" => "Sebagian stock terikat pesanan pelanggan (SO) siap kirim; sisa unit di atas SO lama tidak bergerak dan perlu dievaluasi.",
                "Dead Stock" => "Evaluasi promosi penjualan, pemindahan gudang cabang, clearance, atau penghentian pembelian.",
                "Sparepart utilisasi rendah" => "Cek kebutuhan perawatan mesin dan operasional sebelum melakukan clearance.",
                "Risiko Over Stock" => "Tunda pembelian berikutnya dan cek ulang jadwal kedatangan pesanan PO.",
                "PO Tanpa Kebutuhan SO" => "Pesanan ke supplier (PO) melebihi pesanan pelanggan (SO), tetapi barang masih aktif laku. Pantau penjualan sebelum menunda PO.",
                "Rekomendasi PO" => "Riwayat penjualan menunjukkan kebutuhan ke depan belum cukup dari stock dan PO aktif. Disarankan pesan ke supplier.",
                "Slow Moving" => "Penjualan melambat. Pantau pemakaian dan batasi pembelian baru.",
                "Stock Kosong - Ada SO" => "Stock fisik habis, namun ada SO aktif. Prioritaskan pemenuhan SO melalui pengadaan atau percepatan kedatangan PO.",
                "Stock Habis - Tanpa Pesanan" => "Stock fisik habis dan tidak ada SO/PO aktif, namun item masih ada penjualan dalam periode analisa. Evaluasi kebutuhan pembelian ulang bila barang masih aktif laku.",
                "Stock Kosong - Ada PO" => "Stock fisik habis, namun PO aktif sudah ada. Pantau jadwal kedatangan PO dan kebutuhan pesanan customer.",
                "Tidak ada stock" => "Tidak ada saldo fisik barang; cek kebutuhan pesanan bila ada permintaan customer.",
                _ => isSparePart ? "Pantau jadwal pemakaian dan perawatan berkala." : "Persediaan dalam kondisi normal dan lancar."
            };
        }
    }
}
