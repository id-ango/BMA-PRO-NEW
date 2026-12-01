using System;
using System.Collections.Generic;
using System.Linq;
using eSoft.LaporanStock.View;
using eSoft.Persediaan.View;

namespace eSoft.LaporanStock.Services
{
    public class StockCostHistoryMovement
    {
        public DateTime Tanggal { get; set; }
        public decimal Qty { get; set; }
        public decimal Cost { get; set; }
        public int Count { get; set; }
        public bool TanggalTidakSesuai { get; set; }
        public bool KodeTidakDidukung { get; set; }
        public bool AdjustmentTanpaHarga { get; set; }
    }

    public static class StockCostSimulation
    {
        public static void Calculate(StockCostReviewView item, IEnumerable<StockCostHistoryMovement> movements)
        {
            var days = movements.GroupBy(x => x.Tanggal.Date).OrderBy(x => x.Key).ToList();
            var adjustments = item.AdjustmentTanpaHarga.OrderBy(x => x.Tanggal.Date).ToList();
            var qty = item.QtyAwal;
            var cost = item.CostAwal;
            var hasUncertainHistory = qty < 0 || cost < 0 || (qty == 0 && cost != 0);
            var dayIndex = 0;

            foreach (var adjustment in adjustments)
            {
                var date = adjustment.Tanggal.Date;
                while (dayIndex < days.Count && days[dayIndex].Key < date)
                {
                    var day = days[dayIndex++];
                    qty += day.Sum(x => x.Qty);
                    cost += day.Sum(x => x.Cost);
                    hasUncertainHistory |= day.Any(x => x.TanggalTidakSesuai || x.KodeTidakDidukung || x.AdjustmentTanpaHarga)
                        || qty < 0 || cost < 0 || (qty == 0 && cost != 0);
                }

                adjustment.QtySebelumnya = qty;
                adjustment.CostSebelumnya = cost;
                adjustment.HargaSimulasi = null;
                adjustment.JumlahSimulasi = null;
                var sameDay = dayIndex < days.Count && days[dayIndex].Key == date ? days[dayIndex] : null;

                if (adjustment.Jumlah != 0)
                    adjustment.AlasanTinjau = "Harga nol tetapi Jumlah tersimpan tidak nol.";
                else if (item.JnsBrng != (int)jnsBrng.Stock || item.CostMethod != (int)costMethod.Moving_Avg)
                    adjustment.AlasanTinjau = "Item bukan stok dengan metode moving average saat ini.";
                else if (hasUncertainHistory)
                    adjustment.AlasanTinjau = "Riwayat sebelumnya perlu direkonsiliasi sebelum menghitung harga.";
                else if (sameDay == null || sameDay.Sum(x => x.Count) != 1 ||
                    sameDay.Any(x => x.TanggalTidakSesuai || x.KodeTidakDidukung || !x.AdjustmentTanpaHarga) ||
                    sameDay.Sum(x => x.Qty) != adjustment.Qty || sameDay.Sum(x => x.Cost) != adjustment.Jumlah)
                    adjustment.AlasanTinjau = "Urutan mutasi pada tanggal adjustment tidak dapat dipastikan.";
                else if (qty <= 0 || cost <= 0)
                    adjustment.AlasanTinjau = "Qty atau Cost sebelumnya tidak positif; harga pokok tidak dapat dipastikan.";
                else if (qty + adjustment.Qty < 0)
                    adjustment.AlasanTinjau = "Qty setelah adjustment menjadi negatif.";
                else
                {
                    var harga = decimal.Round(cost / qty, 4, MidpointRounding.AwayFromZero);
                    if (harga == 0)
                        adjustment.AlasanTinjau = "Harga pokok dibulatkan menjadi nol; perlu tinjauan manual.";
                    else
                    {
                        adjustment.HargaSimulasi = harga;
                        adjustment.JumlahSimulasi = decimal.Round(adjustment.Qty * harga, 4, MidpointRounding.AwayFromZero);
                        adjustment.AlasanTinjau = null;
                        qty += adjustment.Qty;
                        cost += adjustment.JumlahSimulasi.Value;
                        hasUncertainHistory |= cost < 0 || (qty == 0 && cost != 0);
                        dayIndex++;
                    }
                }
            }
        }
    }
}
