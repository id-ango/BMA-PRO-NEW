using System.Data;
using eSoft.Hutang.Data;
using eSoft.Pembelian.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Accounting.Services;

public sealed class PurchaseDateService
{
    private readonly IConfiguration _configuration;
    private readonly AuditSaveChangesInterceptor _auditInterceptor;

    public PurchaseDateService(IConfiguration configuration, AuditSaveChangesInterceptor auditInterceptor)
    {
        _configuration = configuration;
        _auditInterceptor = auditInterceptor;
    }

    public async Task ChangeDateAsync(int id, DateTime expectedDate, DateTime newDate)
    {
        newDate = newDate.Date;
        if (newDate < new DateTime(1753, 1, 1))
            throw new InvalidOperationException("Tanggal baru tidak valid.");

        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        var beliOptions = new DbContextOptionsBuilder<DbContextBeli>().UseSqlServer(connection)
            .AddInterceptors(_auditInterceptor).Options;
        var hutangOptions = new DbContextOptionsBuilder<DbContextHutang>().UseSqlServer(connection)
            .AddInterceptors(_auditInterceptor).Options;
        await using var beli = new DbContextBeli(beliOptions);
        await using var hutang = new DbContextHutang(hutangOptions);
        await using var transaction = await beli.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await hutang.Database.UseTransactionAsync(transaction.GetDbTransaction());

        var receipt = await beli.IrTransHs.Include(x => x.IrTransDs)
            .SingleOrDefaultAsync(x => x.IrTransHId == id);
        if (receipt == null || receipt.Kode != "82" || string.IsNullOrWhiteSpace(receipt.NoLpb))
            throw new InvalidOperationException("BPB tidak ditemukan atau bukan transaksi pembelian.");
        if (receipt.Tanggal != expectedDate)
            throw new InvalidOperationException("Tanggal BPB telah berubah. Muat ulang daftar dan periksa kembali.");
        if (receipt.Tanggal.Date == newDate)
            throw new InvalidOperationException("Tanggal baru sama dengan tanggal BPB saat ini.");
        if (receipt.Cek == "3")
            throw new InvalidOperationException("BPB sudah berstatus posting dan tidak dapat diubah.");
        if (await beli.IrTransHs.AnyAsync(x => x.NoLpb == receipt.NoLpb && x.IrTransHId != id))
            throw new InvalidOperationException("Nomor BPB tidak unik. Periksa dokumen sebelum mengubah tanggal.");

        var payables = await hutang.ApHutangs.Where(x => x.Dokumen == receipt.NoLpb).ToListAsync();
        if (payables.Count != 1 || payables[0].Kode != "IR" || payables[0].Supplier != receipt.Supplier)
            throw new InvalidOperationException("Hutang terkait tidak ditemukan atau tidak unik. Periksa hutang terlebih dahulu.");
        var payable = payables[0];

        receipt.Tanggal = newDate;
        foreach (var detail in receipt.IrTransDs)
            detail.Tanggal = newDate;
        payable.Tanggal = newDate;
        payable.DueDate = newDate;

        await beli.SaveChangesAsync();
        await hutang.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
