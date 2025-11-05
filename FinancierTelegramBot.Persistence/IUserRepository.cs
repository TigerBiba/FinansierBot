using Domain;

namespace FinancierTelegramBot.Persistence;

public interface IUserRepository
{
    Task<User> GetUserAsync(long userId);
}