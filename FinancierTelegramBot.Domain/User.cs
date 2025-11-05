namespace Domain;

public class User
{
    public Guid Id { get; set; }
    public long TelegramId { get; set; }
    
    public List<Category> CustomCategories { get; set; } = []; //кастомные категории дохоов
    public List<Transaction> Transactions { get; set; } = [];
}