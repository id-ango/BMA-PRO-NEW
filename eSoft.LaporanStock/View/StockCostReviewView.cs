using System;
using System.Collections.Generic;

namespace eSoft.LaporanStock.View
{
    public class StockCostReviewView
    {
        public string ItemCode { get; set; }
        public string NamaItem { get; set; }
        public string Satuan { get; set; }
        public int JnsBrng { get; set; }
        public int CostMethod { get; set; }
        public decimal QtyMaster { get; set; }
        public decimal CostMaster { get; set; }
        public decimal QtyAwal { get; set; }
        public decimal CostAwal { get; set; }
        public decimal QtyMutasi { get; set; }
        public decimal CostMutasi { get; set; }
        public decimal SelisihCost => CostMaster - CostMutasi;
        public bool QtyNolCostTersisa => QtyMaster == 0 && CostMaster != 0;
        public List<StockZeroPriceAdjustmentView> AdjustmentTanpaHarga { get; set; } = new();
    }

    public class StockZeroPriceAdjustmentView
    {
        public string NoFaktur { get; set; }
        public DateTime Tanggal { get; set; }
        public decimal Qty { get; set; }
        public decimal Jumlah { get; set; }
        public decimal? QtySebelumnya { get; set; }
        public decimal? CostSebelumnya { get; set; }
        public decimal? HargaSimulasi { get; set; }
        public decimal? JumlahSimulasi { get; set; }
        public string AlasanTinjau { get; set; }
    }
}
