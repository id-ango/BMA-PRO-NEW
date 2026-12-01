using System.Data;
using eSoft.Persediaan.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Services;

public sealed class StockAdjustmentCorrectionService
{
    private readonly IConfiguration _configuration;
    private readonly AuditSaveChangesInterceptor _auditInterceptor;

    public StockAdjustmentCorrectionService(IConfiguration configuration, AuditSaveChangesInterceptor auditInterceptor)
    {
        _configuration = configuration;
        _auditInterceptor = auditInterceptor;
    }

    public async Task SaveAsync(int detailId, string document, string itemCode, DateTime date, decimal qty, decimal oldPrice, decimal oldAmount, decimal price, decimal amount)
    {
        const decimal maxValue = 99999999999999.9999m;
        if (price <= 0 || price > maxValue || decimal.Round(price, 4) != price || qty == 0)
            throw new InvalidOperationException("Harga harus positif dan memiliki maksimal empat angka desimal.");
        decimal calculatedPrice;
        try
        {
            calculatedPrice = decimal.Round(amount / qty, 4, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            throw new InvalidOperationException("Nilai adjustment terlalu besar.");
        }
        if (amount == 0 || amount > maxValue || amount < -maxValue || decimal.Round(amount, 4) != amount || calculatedPrice != price)
            throw new InvalidOperationException("Nilai adjustment tidak valid atau telah berubah. Periksa kembali harga dan jumlah.");

        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        var options = new DbContextOptionsBuilder<DbContextPersediaan>().UseSqlServer(connection)
            .AddInterceptors(_auditInterceptor).Options;
        await using var context = new DbContextPersediaan(options);
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var detail = await context.IcTransDs.Include(x => x.IcTransH).SingleOrDefaultAsync(x => x.IcTransDId == detailId);
        if (detail == null || detail.IcTransH == null || detail.IcTransH.Kode != "81" ||
            detail.IcTransH.NoFaktur != document || detail.ItemCode != itemCode || detail.Tanggal.Date != date.Date ||
            detail.QtyShp != qty || detail.Harga != oldPrice || detail.Jumlah != oldAmount)
            throw new InvalidOperationException("Detail adjustment telah berubah. Muat ulang kartu stok dan periksa kembali.");

        detail.Harga = price;
        detail.Jumlah = amount;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
