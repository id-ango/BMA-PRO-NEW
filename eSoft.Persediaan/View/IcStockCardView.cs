using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eSoft.Persediaan.View
{
    public class IcStockCardView
    {
        public int IcStockCardId { get; set; }
        public string Kode { get; set; }
        public DateTime Tanggal { get; set; }
        public string Vendor { get; set; }
        public string NamaVendor { get; set; }
        public string NoLpb { get; set; }
        public string NoPrj { get; set; }
        public string ItemCode { get; set; }
        public string Dokumen { get; set; }
        public string Divisi { get; set; }
        public int? ItemGroupId { get; set; }
        public string ItemGroupPath { get; set; }
        public string SearchTags { get; set; }
        public string KodeDivisi { get; set; }
        public string NamaItem { get; set; }
        public string Satuan { get; set; }
        public string Keterangan { get; set; }
        public decimal Harga { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Persen { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Discount { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Qty { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal HrgCost { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Cost { get; set; }
        public string Lokasi { get; set; }
        public string Lokasi2 { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal QtyShp { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Qtybo { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal QtyJual { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal QtyBeli { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal QtyOrder
        {
            get
            {
                return Qty + QtyBeli + QtyJual;
            }
        }

        [Column(TypeName = "decimal(18,4)")]
        public decimal Jumfps { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal JumDpp { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal Jumlah { get; set; }
        [Column(TypeName = "decimal(18,4)")]
        public decimal CostJumlah { get; set; }
        public int? IcTransDId { get; set; }
        public decimal? HargaRataSebelum { get; set; }
        public bool UrutanTanggalTidakPasti { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal HrgJual { get; set; }
        public string Foto { get; set; }
        public int IcCardId { get; set; }
        public string CurrencyCode { get; set; }

        public bool IsSelectedForPrinting { get; set; } = true;
        public bool IsSubTitleSelectedForPrinting { get; set; } = true;
        public bool Disabled { get; set; }

        // OPTIMIZATION: Pre-computed properties for bandwidth reduction
        // These properties are calculated once at data load, not at every render
        public bool HasPurchaseOrder { get; set; }      // Replaces @if (item.QtyBeli != 0) check
        public bool HasSalesOrder { get; set; }         // Replaces @if (item.QtyJual != 0) check
        public bool HasHighlightedQty { get; set; }     // For yellow row highlighting
        public string QtyClass { get; set; }            // CSS class: qty-negative, qty-zero, or empty
        public string QtyOrderClass { get; set; }       // CSS class for QtyOrder column

        // PHASE 2: Virtual scrolling with division grouping
        public bool IsDivisionHeader { get; set; }      // Marks row as division header vs data row
        public int RowNumber { get; set; }              // Sequential row number within division

        // Stock per location (loaded once with the report, shown via expandable badge)
        public List<IcLocationQtyView> LocationQtys { get; set; }
        public bool HasLocationQty { get; set; }
        public bool ShowLocationQty { get; set; }       // Toggle state for location detail row

    }
}
