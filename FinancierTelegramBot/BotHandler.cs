using System.Globalization;
using Domain;
using FinancierTelegramBot.Service;
using FinancierTelegramBot.Service.CategoryServices;
using FinancierTelegramBot.Service.TransactionServices;
using FinancierTelegramBot.Service.UserServices;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace FinancierTelegramBot;

public class BotHandler
{
    private readonly TelegramBotClient _botClient;
    private readonly IUserService _userService;
    private readonly ICategoryService _categoryService;
    private readonly ITransactionService _transactionService;
    private readonly CancellationTokenSource _cts = new();
    Dictionary<long, string> _userStates = new();

    public BotHandler(string token, UserService userService, CategoryService categoryService, TransactionService transactionService)
    {
        _userService = userService;
        _categoryService = categoryService;
        _transactionService = transactionService;
        _botClient = new TelegramBotClient(token, cancellationToken: _cts.Token);
    }

    public async Task Run()
    {
        _botClient.OnError += OnError;
        _botClient.OnMessage += OnMessage;
        _botClient.OnUpdate += OnUpdate;
        
        await Task.Delay(Timeout.Infinite, _cts.Token);
    }
    
    private async Task OnMessage(Message msg, UpdateType type) // для старт и доходам, уходам
    {
        var chatId = msg.Chat.Id;
        
        var user = await _userService.GetOrCreateAsync(chatId);

        if (_userStates.TryGetValue(chatId, out var userState))
        {
            switch (userState)
            {
                case "AddIncome":
                {
                    await AddCategoryAsync(chatId, user.Id, msg.Text!, CategoryType.Income, "btnIncome");
                    
                    _userStates.Remove(chatId);
                    return;
                }
                case "AddExpense":
                {
                    await AddCategoryAsync(chatId, user.Id, msg.Text!, CategoryType.Expense, "btnExpense");
                    
                    _userStates.Remove(chatId);
                    return;
                }
                case { } data when data.StartsWith("AddSearchWord:"):
                {
                    string id = data.Split(':')[1];

                    await AddWordAsync(chatId, user.Id, Guid.Parse(id), msg.Text!);
                    
                    _userStates.Remove(chatId);
                    return;
                }
                case { } data when data.StartsWith("TransactionUpdateAmount:"):
                {
                    var id =  data.Split(':')[1];

                    await TransactionUpdateAmountAsync(chatId, Guid.Parse(id), msg.Text!);
                    
                    _userStates.Remove(chatId);
                    return;
                }
                case { } data when data.StartsWith("TransactionUpdateDate:"):
                {
                    var id =  data.Split(':')[1];

                    await TransactionUpdateDateAsync(chatId, Guid.Parse(id), msg.Text!);
                    
                    _userStates.Remove(chatId);
                    return;
                }
            }
        }
    
        if (msg.Text == "/start")
        {
            await _userService.GetOrCreateAsync(chatId);
        
            await ShowStartManu(chatId);
        }
        else
        {
            if(!IsTrueQuery(user.Id,  msg.Text!))
                await _botClient.SendMessage(chatId, "Неизвестный или не правильный запрос, информация о командах: /start");
            else
            {
                string[] query = msg.Text!.Split(' ');

                if (query.Length != 2)
                {
                    var amount = decimal.Parse(query[0]);
                    if (amount > 0)
                        amount = -amount;
                    
                    await _transactionService.AddTransactionAsync(user.Id, null, amount, CategoryType.Expense);

                    await _botClient.SendMessage(chatId, $"Успешное добавление транзакции {amount}");
                }
                else
                {
                    var category = await _categoryService.GetBySearchWordAsync(user.Id, query[0]);
                    
                    var amount = decimal.Parse(query[1]);
                    
                    if(category.Type == CategoryType.Expense && amount > 0)
                        amount = -amount;
                    else if(category.Type == CategoryType.Income && amount < 0)
                        amount = Math.Abs(amount);

                    await _transactionService.AddTransactionAsync(user.Id, category.Id, amount, category.Type);

                    if (category.Type == CategoryType.Income)
                        await _botClient.SendMessage(chatId, $"Успешное пополнение баланса {category.Name} +{amount}");
                    else
                        await _botClient.SendMessage(chatId, $"Успешное трата {category.Name} {amount}");
                }
            }
        }
    }

    private async Task OnUpdate(Update update)
    {
        var chat = update.CallbackQuery!.Message!.Chat.Id;
        var lastMessageId = update.CallbackQuery.Message.MessageId;
        
        var user = await _userService.GetOrCreateAsync(chat);
        
        await _botClient.DeleteMessage(chat, lastMessageId);
        
        switch (update.CallbackQuery!.Data)
        {
            case "btnMainMenu":
            {
                await ShowMainManu(chat);
                return;
            }
            case "btnReports":
            {
                var amount = await _transactionService.GetAllAmountAsync(user.Id);
                
                var inlineKeyboard = new InlineKeyboardMarkup(
                    new List<InlineKeyboardButton[]>
                    {
                        new []
                        {
                            InlineKeyboardButton.WithCallbackData("За сегодня", "btnGetReportByDay"),
                            InlineKeyboardButton.WithCallbackData("За неделю", "btnReportByWeek"),
                        },
                        GetOneButton("За месяц", "btnGetReportByMonth"),
                        GetOneButton("Назад", "btnMainMenu")
                });

                await _botClient.SendMessage(chat, $"Ваш баланс за всё время: {amount}\n Выберите действие", replyMarkup: inlineKeyboard);
                
                return;
            }
            case "btnMyCategories":
            {
                var inlineKeyboard = new InlineKeyboardMarkup(
                    new List<InlineKeyboardButton[]>
                    {
                        new []
                        {
                            InlineKeyboardButton.WithCallbackData("Доходы", "btnIncome"),
                            InlineKeyboardButton.WithCallbackData("Расходы", "btnExpense"),
                        },
                        GetOneButton("Назад", "btnMainMenu")
                });
                
                await _botClient.SendMessage(chat, "Выбери интересующый тип", replyMarkup: inlineKeyboard);
                
                return;
            }
            case "btnOperations":
            {
                await GetMyTransactions(chat);
                return;
            }
            case "btnIncome":
            {
                await GetMyCategory(chat, CategoryType.Income);
                
                return;
            }
            case "btnExpense":
            {
                await GetMyCategory(chat, CategoryType.Expense);
                
                return;
            }
            case "btnAddIncome":
            {
                await _botClient.SendMessage(chat, "Введи название новой категории👇🏼");
                _userStates[chat] = "AddIncome";
                
                return;
            }
            case "btnAddExpense":
            {
                await _botClient.SendMessage(chat, "Введи название новой категории👇🏼");
                _userStates[chat] = "AddExpense";
                
                return;
            }
            case "btnGetReportByDay":
            {
                var request = await _transactionService.GetReportByTodayAsync(user.Id);
                
                await GetReport(chat, "Дневной", request);
                return;
            }
            case "btnReportByWeek":
            {
                var request = await _transactionService.GetReportByWeekAsync(user.Id);
                
                await GetReport(chat, "Недельный", request);
                return;
            }
            case "btnGetReportByMonth":
            {
                var request = await _transactionService.GetReportByMonthAsync(user.Id);
                
                await GetReport(chat, "Месячный", request);
                return;
            }
            case { } data when data.StartsWith("btnAddSearchWord:"):
            {
                string id = data.Split(':')[1];
                await _botClient.SendMessage(chat, "Введи ключевое слово");
                _userStates[chat] = $"AddSearchWord:{id}";
                
                return;
            }
            case { } data when data.StartsWith("btnCategory:"):
            {
                string id = data.Split(':')[1];

                var category = await _categoryService.GetByIdAsync(Guid.Parse(id));
                
                var inlineKeyboard = new InlineKeyboardMarkup(
                    new List<InlineKeyboardButton[]>
                    {
                        new []
                        {
                            InlineKeyboardButton.WithCallbackData("Добавить/изменить ключевое слово", $"btnAddSearchWord:{id}"),
                            InlineKeyboardButton.WithCallbackData("Удалить", $"btnDeleteCategory:{id}")
                        },
                        GetOneButton("Назад", "btnMyCategories")
                });
                
                await _botClient.SendMessage(chat, $"Название: {category!.Name}, ключевое слово для использования: {category.SearchWord}\nВыбери интересующее дествие", replyMarkup: inlineKeyboard);
                
                return;
            }
            case { } data when data.StartsWith("btnDeleteCategory:"):
            {
                string id = data.Split(':')[1];

                await _transactionService.RemoveAllCategoryIdAsync(Guid.Parse(id));
                
                await _categoryService.DeleteAsync(Guid.Parse(id));
                
                await _botClient.SendMessage(chat, "Успешное удаление категории, все транзакции теперь имеют категорию Прочее",  replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
                return;
            }
            case { } data when data.StartsWith("btnTransaction:"):
            {
                string id = data.Split(':')[1];
                
                var transaction = await _transactionService.GetByIdAsync(Guid.Parse(id));
                
                var inlineKeyboard = new InlineKeyboardMarkup(
                    new List<InlineKeyboardButton[]>
                    {
                        new []
                        {
                            InlineKeyboardButton.WithCallbackData($"{transaction.Amount}", $"btnTransactionUpdateAmount:{id}"),
                            InlineKeyboardButton.WithCallbackData($"{transaction.OccurredAt.Date}", $"btnTransactionUpdateDate:{id}")
                        },
                        new []
                        {
                            InlineKeyboardButton.WithCallbackData("Удалить", $"btnDeleteTransaction:{id}"),
                            InlineKeyboardButton.WithCallbackData("Назад", "btnOperations") 
                        } 
                });

                await _botClient.SendMessage(chat, $"Для правки нажми на то что нужно изменить", replyMarkup: inlineKeyboard);
                return;
            }
            case { } data when data.StartsWith("btnTransactionUpdateAmount:"):
            {
                string id = data.Split(':')[1];
                
                await _botClient.SendMessage(chat, "Введи новое число");
                _userStates[chat] = $"TransactionUpdateAmount:{id}";
                
                return;
            }
            case { } data when data.StartsWith("btnTransactionUpdateDate:"):
            {
                string id = data.Split(':')[1];
                
                await _botClient.SendMessage(chat, "Введи новую дату в формате 01.01.2025");
                _userStates[chat] = $"TransactionUpdateDate:{id}";
                
                return;
            }
            case { } data when data.StartsWith("btnDeleteTransaction:"):
            {
                string id = data.Split(':')[1];
                
                await _transactionService.DeleteAsync(Guid.Parse(id));
                
                await _botClient.SendMessage(chat, "Успешное удаление транзакции", replyMarkup:GetOneButton("Главное меню", "btnMainMenu"));
                
                return;
            }
        }
    }

    private async Task GetReport(long chatId, string reportName, ReportRequest request)
    {
        await _botClient.SendMessage(chatId, $"{reportName} отчёт:\n" + $"Всего операций: {request.TransactionsCount}\n" + $"Доходы {request.AmountIncome}\n" + $"Расходы {request.AmountExpense}\n \n" + $"Сумма по всем транзакциям: {request.Amount}", replyMarkup: GetOneButton("Назад", "btnReports"));
    }
    private Task OnError(Exception exception, HandleErrorSource source)
    {
        Console.WriteLine(exception);
        return Task.CompletedTask;
    }
    
    private async Task ShowMainManu(long chatId)
    {
        var inlineKeyboard = new InlineKeyboardMarkup(
            new List<InlineKeyboardButton[]>
            {
                new []
                {
                    InlineKeyboardButton.WithCallbackData("Посмотреть отчёты", "btnReports"),
                    InlineKeyboardButton.WithCallbackData("Операции", "btnOperations"),
                },
                new [] { InlineKeyboardButton.WithCallbackData("Категории доходов и расходов", "btnMyCategories") } 
        });
    
        await _botClient.SendMessage(chatId, "Главное меню", replyMarkup: inlineKeyboard);
    }
    
    private async Task ShowStartManu(long chatId)
    {
        await _botClient.SendMessage(chatId, "Привет! 👋\n" +   
                                             "Я — бот для учёта доходов и расходов.\n" + 
                                             "Помогу тебе контролировать финансы, вести статистику и анализировать траты.\n"+
                                             "Начни с добавления категории или дохода 👇", 
            replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
    }
    
    private async Task GetMyCategory(long chatId, CategoryType categoryType)
    {
        var user = await _userService.GetOrCreateAsync(chatId);
        
        string btnName;
        string name;
        List<Category> userCategories;
    
        if (categoryType == CategoryType.Income)
        {
            btnName = "btnAddIncome";
            name = "Категории доходов";

            userCategories = await _categoryService.GetCategoriesByUserAsync(user.Id, categoryType);
        }
        else
        {
            btnName = "btnAddExpense";
            name = "Категории расходов";
        
            userCategories = await _categoryService.GetCategoriesByUserAsync(user.Id, categoryType);
        }
        
        var keyboardButtons = userCategories
            .Select(g => new[] { InlineKeyboardButton.WithCallbackData(g.Name, $"btnCategory:{g.Id}") })
            .ToList();
        
        keyboardButtons.Add([
            InlineKeyboardButton.WithCallbackData("Создать категорию", btnName),
            InlineKeyboardButton.WithCallbackData("Назад", "btnMyCategories")
        ]);
        var inlineKeyboard = new InlineKeyboardMarkup(keyboardButtons);

        if (userCategories.Count < 1)
        {
            await _botClient.SendMessage(chatId, $"{name}:\n У вас нет созранённых категорий", replyMarkup: inlineKeyboard);
            return;
        }
        
        var keyboard = new InlineKeyboardMarkup(keyboardButtons);
        await _botClient.SendMessage(chatId, name, replyMarkup: keyboard);
    }

    private async Task GetMyTransactions(long chatId)
    {
        var user = await _userService.GetOrCreateAsync(chatId);
        var transactions = await _transactionService.GetTransactionsAsync(user.Id);
    
        var keyboardsButtons = new List<InlineKeyboardButton[]>();
    
        foreach (var item in transactions)
        {
            string categoryName;
            
            var category = await _categoryService.GetByIdAsync(item.CategoryId);
            if (category == null)
                categoryName = "Прочее";
            else
                categoryName = category.Name;
            
            keyboardsButtons.Add([InlineKeyboardButton.WithCallbackData($"{item.Amount}, {categoryName}, {item.OccurredAt.ToShortDateString()}", $"btnTransaction:{item.Id}")
            ]);
        }
        
        keyboardsButtons.Add(GetOneButton("Назад", "btnMainMenu"));
        var inlineKeyboard = new InlineKeyboardMarkup(keyboardsButtons);
        
        await _botClient.SendMessage(chatId, "Ваши транзакции", replyMarkup: inlineKeyboard);
    }

    private InlineKeyboardButton[] GetOneButton(string name, string route)
    {
        var inlineKeyboard = new [] {
            InlineKeyboardButton.WithCallbackData(name, route)
        };
        
        return inlineKeyboard;
    }

    private bool IsTrueQuery(Guid userId, string message)
    {
        var text = message.Split(' ');

        if (text.Length == 1 && double.TryParse(text[0], out _))
            return true;
        if (text.Length != 2)
            return false;
        if (!_categoryService.FindSearchWord(userId, text[0]))
            return false;
                    
        return true;
    }

    private async Task AddCategoryAsync(long chatId, Guid userId, string name, CategoryType categoryType, string backRoute)
    {
        if (name.StartsWith('/'))
        {
            await _botClient.SendMessage(chatId,"Ошибка, нельзя называть категорию как команду бота", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));

            return;
        }
        if (_categoryService.FindDuplicateName(userId, name))
        {
            await _botClient.SendMessage(chatId,"Ошибка, категория с таким названием уже существует", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));

            return;
        }
        
        var item = await _categoryService.CreateAsync(userId, name, categoryType);
        
        var inlineKeyboard = new [] {
            InlineKeyboardButton.WithCallbackData("Добавить ключевое слово", $"btnAddSearchWord:{item.Id}"),
            InlineKeyboardButton.WithCallbackData("Назад", backRoute) 
        };
        
        await _botClient.SendMessage(chatId, $"✅ Категория {name} успешно добавлена!", replyMarkup: inlineKeyboard);
    }

    private async Task AddWordAsync(long chatId, Guid userId, Guid categoryId, string word)
    {
        if (word.StartsWith('/'))
        {
            await _botClient.SendMessage(chatId,"Ошибка, нельзя называть ключевое слово как команду бота", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
                        
            _userStates.Remove(chatId);
            return;
        }
        if (_categoryService.FindSearchWord(userId, word))
        {
            await _botClient.SendMessage(chatId,"Ошибка, ключевое слово уже где то исполлзуется", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
                        
            _userStates.Remove(chatId);
            return;
        }
        if (_categoryService.FindDuplicateName(userId, word))
        {
            await _botClient.SendMessage(chatId,"Ошибка, ключевое слово уже где то исполлзуется", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
                        
            _userStates.Remove(chatId);
            return;
        }

        await _categoryService.AddSearchWordAsync(categoryId, word);
        
        await _botClient.SendMessage(chatId,"Успешное изменение ключевого слова", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
    }

    private async Task TransactionUpdateAmountAsync(long chatId, Guid transactionId, string text)
    {
        if (!decimal.TryParse(text, out decimal amount))
        {
            await _botClient.SendMessage(chatId,"Ошибка, введено не число", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
            return;
        }
                    
        var transaction = await _transactionService.GetByIdAsync(transactionId);
        if (transaction.TransactionCategory == CategoryType.Income && amount < 0)
            amount = +amount;
        else if (transaction.TransactionCategory == CategoryType.Expense && amount > 0)
            amount = -amount;

        await _transactionService.UpdateAmountAsync(transactionId, amount);
        
        await _botClient.SendMessage(chatId,"Успешное изменение количества", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
    }
    private async Task TransactionUpdateDateAsync(long chatId, Guid transactionId, string text)
    {
        var culture = new CultureInfo("ru-RU");
                    
        if (!DateTime.TryParse(text, culture, out DateTime date))
        {
            await _botClient.SendMessage(chatId,"Ошибка, неверный формат", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
            return;
        }

        var utcDateTime = date.ToUniversalTime();
                    
        await _transactionService.UpdateDateAsync(transactionId, utcDateTime);
                    
        await _botClient.SendMessage(chatId,"Успешное изменение даты", replyMarkup: GetOneButton("Главное меню", "btnMainMenu"));
    }
}