using FinancierTelegramBot;
using FinancierTelegramBot.Service;
using FinancierTelegramBot.Service.CategoryServices;
using FinancierTelegramBot.Service.TransactionServices;
using FinancierTelegramBot.Service.UserServices;


await using var db = new FinancierContext();

db.Database.EnsureCreated();
//db.Database.EnsureDeleted();
    
var userService = new UserService(db);
var categoryService = new CategoryService(db);
var transactionService = new TransactionService(db);
var token = Environment.GetEnvironmentVariable("BOT_TOKEN");

var bot = new BotHandler(token!, userService, categoryService, transactionService);
    
await bot.Run();