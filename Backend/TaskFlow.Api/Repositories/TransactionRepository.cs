using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Common;
using TaskFlow.Api.Data;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Repositories.Interfaces;

namespace TaskFlow.Api.Repositories;

public class TransactionRepository(AppDbContext db) : ITransactionRepository
{
    public async Task<(List<Transaction> Items, int Total)> SearchAsync(
        int userId, MonthRange month, TransactionQuery query, CancellationToken ct)
    {
        var rows = InMonth(userId, month);

        if (query.Type is { } type) rows = rows.Where(x => x.Type == type);
        if (query.Category is { } category) rows = rows.Where(x => x.Category == category);

        var total = await rows.CountAsync(ct);
        var items = await rows
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Transaction?> GetAsync(int userId, int id, CancellationToken ct) =>
        db.Transactions.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<(decimal Income, decimal Expense)> GetTotalsAsync(int userId, MonthRange? month, CancellationToken ct)
    {
        var rows = month is { } m
            ? InMonth(userId, m)
            : db.Transactions.AsNoTracking().Where(x => x.UserId == userId);

        var totals = await rows
            .GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Sum = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        decimal Of(TransactionType type) => totals.FirstOrDefault(x => x.Type == type)?.Sum ?? 0;

        return (Of(TransactionType.Income), Of(TransactionType.Expense));
    }

    public async Task<List<CategoryTotal>> GetExpenseByCategoryAsync(int userId, MonthRange month, CancellationToken ct)
    {
        var totals = await InMonth(userId, month)
            .Where(x => x.Type == TransactionType.Expense)
            .GroupBy(x => x.Category)
            .Select(g => new { Category = g.Key, Amount = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Amount)
            .ToListAsync(ct);

        return totals.Select(x => new CategoryTotal(x.Category, x.Amount)).ToList();
    }

    public async Task AddAsync(Transaction transaction, CancellationToken ct)
    {
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(Transaction transaction, CancellationToken ct)
    {
        db.Transactions.Remove(transaction);
        await db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private IQueryable<Transaction> InMonth(int userId, MonthRange month) =>
        db.Transactions.AsNoTracking().Where(x =>
            x.UserId == userId && x.TransactionDate >= month.Start && x.TransactionDate < month.End);
}
