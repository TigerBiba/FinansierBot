namespace Domain;

public class Category
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SearchWord { get; set; } = string.Empty;
    public CategoryType Type { get; set; }

    public User User { get; set; } = null!;
}