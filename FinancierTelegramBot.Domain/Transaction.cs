namespace Domain;

public class Transaction
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? CategoryId { get; set; }
    
    public decimal Amount { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.Now;
    public CategoryType TransactionCategory { get; set; }
    
    public User User { get; set; } = null!;
    public Category Category { get; set; } = null!;
}