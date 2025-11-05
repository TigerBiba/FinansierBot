using Domain;
using Microsoft.EntityFrameworkCore;

namespace FinancierTelegramBot.Service.CategoryServices;

public class CategoryService : ICategoryService
{
    private readonly FinancierContext _context;

    public CategoryService(FinancierContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(Guid? id)
    {
        if (id == null)
            return null;
        return await _context.Categories.FirstAsync(c => c.Id == id);
    }

    public async Task<List<Category>> GetCategoriesByUserAsync(Guid userId, CategoryType categoryType)
    {
        return await _context.Categories
            .Where(c => c.UserId == userId && c.Type == categoryType)
            .ToListAsync();
    }

    public async Task<Category> CreateAsync(Guid userId, string name, CategoryType type)
    {
        var newCategory = new Category
        {
            UserId = userId,
            Name = name,
            Type = type,
            SearchWord = name
        };
        await _context.Categories.AddAsync(newCategory);
        await _context.SaveChangesAsync();
        
        return newCategory;
    }

    public bool FindDuplicateName(Guid userId, string name) //проверка идентичности названия
    {
        return _context.Categories.Any(c =>c.UserId == userId && c.Name == name);
    }

    public async Task<Category> AddSearchWordAsync(Guid id, string searchWord)
    {
        var category = await GetByIdAsync(id);
        
        category!.SearchWord = searchWord;
        await _context.SaveChangesAsync();
        return category;
    }

    public bool FindSearchWord(Guid userId, string searchWord)
    {
        return _context.Categories.Any(c => c.UserId == userId && c.SearchWord == searchWord);
    }

    public async Task<Category> GetBySearchWordAsync(Guid userId, string searchWord)
    {
        return await _context.Categories.FirstAsync(c => c.UserId == userId && c.SearchWord == searchWord);
    }

    public async Task DeleteAsync(Guid id)
    {
        var category = await GetByIdAsync(id);
        _context.Categories.Remove(category!);
        await _context.SaveChangesAsync();
    }
}