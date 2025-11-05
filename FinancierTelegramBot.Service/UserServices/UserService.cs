using Domain;
using Microsoft.EntityFrameworkCore;

namespace FinancierTelegramBot.Service.UserServices;

public class UserService : IUserService
{
    private readonly FinancierContext _context;
    
    public UserService(FinancierContext context)
    {
        _context = context;
    }
    
    public async Task<User> GetOrCreateAsync(long telegramId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.TelegramId == telegramId);

        if (user == null)
        {
            var newUser = new User {
                TelegramId = telegramId
            };
            
            await _context.Users.AddAsync(newUser);
            await _context.SaveChangesAsync();
            return newUser;
        }
        return user;
    }
}