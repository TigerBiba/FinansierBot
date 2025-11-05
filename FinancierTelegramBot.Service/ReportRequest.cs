namespace FinancierTelegramBot.Service;

public record ReportRequest(decimal Amount, int TransactionsCount, decimal AmountIncome, decimal AmountExpense);