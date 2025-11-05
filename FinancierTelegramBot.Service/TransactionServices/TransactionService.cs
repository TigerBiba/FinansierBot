using Domain;
using Microsoft.EntityFrameworkCore;

namespace FinancierTelegramBot.Service.TransactionServices;

public class TransactionService : ITransactionService
{
    private readonly FinancierContext _financierContext;

    public TransactionService(FinancierContext financierContext)
    {
        _financierContext = financierContext;
    }

    public async Task<Transaction> AddTransactionAsync(Guid userId, Guid? categoryId, decimal amount, CategoryType transactionCategory)
    {
        var newTransaction = new Transaction
        {
            UserId = userId,
            CategoryId = categoryId,
            Amount = amount,
            TransactionCategory = transactionCategory,
            OccurredAt = DateTime.UtcNow,
        };
        
        await _financierContext.Transactions.AddAsync(newTransaction);
        await _financierContext.SaveChangesAsync();
        return newTransaction;
    }

    public async Task<Transaction> GetByIdAsync(Guid id)
    {
        return await _financierContext.Transactions.FirstAsync(x => x.Id == id);
    }

    public async Task UpdateAmountAsync(Guid id, decimal amount)
    {
        var transaction = await GetByIdAsync(id);
        
        transaction.Amount = amount;
        await _financierContext.SaveChangesAsync();
    }

    public async Task UpdateDateAsync(Guid id, DateTime date)
    {
        var transaction = await GetByIdAsync(id);
        
        transaction.OccurredAt = date;
        await _financierContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var transaction = await _financierContext.Transactions.FirstAsync(x => x.Id == id);
        _financierContext.Transactions.Remove(transaction);
        await _financierContext.SaveChangesAsync();
    }

    public async Task<List<Transaction>> GetTransactionsAsync(Guid userId)
    {
        return await  _financierContext.Transactions.Where(x => x.UserId == userId).ToListAsync();
    }

    public async Task RemoveAllCategoryIdAsync(Guid categoryId)
    {
         var transactions = await _financierContext.Transactions.Where(x => x.CategoryId == categoryId).ToListAsync();

         if (transactions.Count == 0)
             return;
         
         foreach (var transaction in transactions)
         {
             transaction.CategoryId = null;
         }
         
         await _financierContext.SaveChangesAsync();
    }

    public async Task<decimal> GetAllAmountAsync(Guid userId)
    {
        var transactions = await GetByUserId(userId);

        return transactions.Sum(x => x.Amount);
    }

    public async Task<List<Transaction>> GetByUserId(Guid userId)
    {
        return await _financierContext.Transactions.Where(x => x.UserId == userId).ToListAsync();
    }

    public async Task<ReportRequest> GetReportByTodayAsync(Guid userId)
    {
        var now =  DateTime.UtcNow;
        
        var transactions = await GetByUserId(userId);

        var amount = transactions
            .Where(t => t.OccurredAt.Date == now.Date)
            .Sum(x => x.Amount);
        
        var transactionsCount = transactions.Count(t => t.OccurredAt.Date == now.Date);
        
        var amountIncome = transactions
            .Where(t => t.OccurredAt.Date == now.Date && t.TransactionCategory == CategoryType.Income)
            .Sum(x => x.Amount);          
        
        var amountExpense = transactions
            .Where(t => t.OccurredAt.Date == now.Date && t.TransactionCategory == CategoryType.Expense)
            .Sum(x => x.Amount);          
        
        return new ReportRequest(amount, transactionsCount,  amountIncome, amountExpense);
    }

    public async Task<ReportRequest> GetReportByWeekAsync(Guid userId)
    {
        var now =  DateTime.UtcNow;
        
        int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
        var startOfWeek = now.AddDays(-diff).Date;
        var endOfWeek = startOfWeek.AddDays(6).Date;
        
        var transactions = await GetByUserId(userId);
        
        var amount = transactions
            .Where(t => t.OccurredAt.Date >= startOfWeek.Date && t.OccurredAt.Date <= endOfWeek.Date)
            .Sum(x => x.Amount);
        
        var transactionsCount = transactions.Count(t => t.OccurredAt.Date >= startOfWeek.Date && t.OccurredAt.Date <= endOfWeek.Date);
        
        var amountIncome = transactions
            .Where(t => t.OccurredAt.Date >= startOfWeek.Date && t.OccurredAt.Date <= endOfWeek.Date && t.TransactionCategory == CategoryType.Income)
            .Sum(x => x.Amount);          
        
        var amountExpense = transactions
            .Where(t => t.OccurredAt.Date >= startOfWeek.Date && t.OccurredAt.Date <= endOfWeek.Date && t.TransactionCategory == CategoryType.Expense)
            .Sum(x => x.Amount);   
        
        return new ReportRequest(amount, transactionsCount, amountIncome, amountExpense);
    }

    public async Task<ReportRequest> GetReportByMonthAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

        var transactions = await GetByUserId(userId);
        
        var amount = transactions
            .Where(t => t.OccurredAt.Date >= startOfMonth.Date && t.OccurredAt.Date <= endOfMonth.Date)
            .Sum(x => x.Amount);
        
        var transactionsCount = transactions.Count(t => t.OccurredAt.Date >= startOfMonth.Date && t.OccurredAt.Date <= endOfMonth.Date);
        
        var amountIncome = transactions
            .Where(t => t.OccurredAt.Date >= startOfMonth.Date && t.OccurredAt.Date <= endOfMonth.Date && t.TransactionCategory == CategoryType.Income)
            .Sum(x => x.Amount);          
        
        var amountExpense = transactions
            .Where(t => t.OccurredAt.Date >= startOfMonth.Date && t.OccurredAt.Date <= endOfMonth.Date && t.TransactionCategory == CategoryType.Expense)
            .Sum(x => x.Amount);   
        
        return new ReportRequest(amount, transactionsCount,  amountIncome, amountExpense);
    }
}