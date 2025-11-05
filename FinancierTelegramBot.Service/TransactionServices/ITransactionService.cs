using Domain;

namespace FinancierTelegramBot.Service.TransactionServices;

public interface ITransactionService
{
    Task<Transaction> AddTransactionAsync(Guid userId, Guid? categoryId, decimal amount, CategoryType transactionCategory);
    Task<Transaction> GetByIdAsync(Guid id);
    Task UpdateAmountAsync(Guid id, decimal amount);
    Task UpdateDateAsync(Guid id, DateTime date);
    Task DeleteAsync(Guid id);
    Task<List<Transaction>> GetTransactionsAsync(Guid userId);
    Task RemoveAllCategoryIdAsync(Guid categoryId);
    Task<decimal> GetAllAmountAsync(Guid userId);
    Task<List<Transaction>> GetByUserId(Guid userId);
    Task<ReportRequest> GetReportByTodayAsync(Guid userId);
    Task<ReportRequest> GetReportByWeekAsync(Guid userId);
    Task<ReportRequest> GetReportByMonthAsync(Guid userId);
}