using Domain;

namespace FinancierTelegramBot.Service.CategoryServices;

public interface ICategoryService
{
    Task<Category?> GetByIdAsync(Guid? id);
    Task<List<Category>> GetCategoriesByUserAsync(Guid userId, CategoryType categoryType);
    Task<Category> GetBySearchWordAsync(Guid userId, string searchWord);
    Task<Category> CreateAsync(Guid userId, string name, CategoryType type);
    Task<Category> AddSearchWordAsync(Guid id, string searchWord);
    Task DeleteAsync(Guid id);
    bool FindDuplicateName(Guid userId, string name);
    bool FindSearchWord(Guid userId, string searchWord);
}