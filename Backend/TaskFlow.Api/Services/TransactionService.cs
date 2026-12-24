using TaskFlow.Api.Common;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Repositories.Interfaces;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Services;

public class TransactionService(ITransactionRepository transactions, AppClock clock) : ITransactionService
{
    public async Task<PagedResponse<TransactionResponse>> SearchAsync(
        int userId, TransactionQuery query, CancellationToken ct)
    {
        var month = MonthRange.Parse(query.Month, clock.Today);
        var (items, total) = await transactions.SearchAsync(userId, month, query, ct);
        return new(items.Select(ToResponse).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<SummaryResponse> GetSummaryAsync(int userId, string? month, CancellationToken ct)
    {
        var range = MonthRange.Parse(month, clock.Today);
        var (income, expense) = await transactions.GetTotalsAsync(userId, range, ct);
        var (allIncome, allExpense) = await transactions.GetTotalsAsync(userId, null, ct);

        return new(range.Label, income, expense, income - expense, allIncome - allExpense);
    }

    public async Task<TransactionResponse> GetAsync(int userId, int id, CancellationToken ct) =>
        ToResponse(await FindAsync(userId, id, ct));

    public async Task<TransactionResponse> CreateAsync(int userId, TransactionRequest request, CancellationToken ct)
    {
        var transaction = new Transaction { UserId = userId, CreatedAt = clock.UtcNow };
        Apply(transaction, request);
        await transactions.AddAsync(transaction, ct);
        return ToResponse(transaction);
    }

    public async Task<TransactionResponse> UpdateAsync(
        int userId, int id, TransactionRequest request, CancellationToken ct)
    {
        var transaction = await FindAsync(userId, id, ct);
        Apply(transaction, request);
        await transactions.SaveChangesAsync(ct);
        return ToResponse(transaction);
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct) =>
        await transactions.RemoveAsync(await FindAsync(userId, id, ct), ct);

    private async Task<Transaction> FindAsync(int userId, int id, CancellationToken ct) =>
        await transactions.GetAsync(userId, id, ct) ?? throw AppException.NotFound("Không tìm thấy giao dịch.");

    private void Apply(Transaction transaction, TransactionRequest request)
    {
        transaction.Type = request.Type!.Value;
        transaction.Category = request.Category!.Value;
        transaction.Amount = request.Amount!.Value;
        transaction.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        transaction.TransactionDate = request.TransactionDate!.Value;
        transaction.UpdatedAt = clock.UtcNow;
    }

    private static TransactionResponse ToResponse(Transaction t) =>
        new(t.Id, t.Type, t.Category, t.Amount, t.Note, t.TransactionDate);
}
