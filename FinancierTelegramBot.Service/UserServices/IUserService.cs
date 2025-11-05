using Domain;

namespace FinancierTelegramBot.Service.UserServices;

public interface IUserService
{
    Task<User> GetOrCreateAsync(long telegramId);
}