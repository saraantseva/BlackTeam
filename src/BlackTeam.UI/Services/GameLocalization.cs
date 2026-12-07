namespace BlackTeam.UI.Services;

public static class GameLocalization
{

    public static string RoundStatus(string? status) => status switch
    {
        "Waiting" => "Ожидание игроков",
        "Betting" => "Приём ставок",
        "Dealing" => "Раздача карт",
        "PlayerTurn" => "Ход игроков",
        "DealerTurn" => "Ход дилера",
        "Settling" => "Расчёт ставок",
        "Completed" => "Раунд завершён",
        "Cancelled" => "Отменён",
        _ => status ?? "Ожидание"
    };

    public static string HandStatus(string? status) => status switch
    {
        "Active" => "В игре",
        "Stood" => "Хватит",
        "Busted" => "Перебор",
        "Blackjack" => "Блэкджек!",
        "Surrendered" => "Сдался",
        "Settled" => "Рассчитана",
        _ => status ?? ""
    };

    public static string SeatStatus(string? status) => status switch
    {
        "Active" => "За столом",
        "Disconnected" => "Нет связи",
        "SittingOut" => "Отошёл",
        _ => status ?? ""
    };

    public static string BetStatus(string? status) => status switch
    {
        "Placed" => "Принята",
        "Won" => "Выигрыш",
        "Lost" => "Проигрыш",
        "Pushed" => "Ничья",
        "Surrendered" => "Сдача (50%)",
        "Refunded" => "Возврат",
        _ => status ?? ""
    };

    public static string Error(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "Произошла ошибка.";

        var normalized = NormalizeExceptionMessage(message);

        if (normalized.StartsWith("Could not acquire lock for table", StringComparison.Ordinal))
            return "Стол сейчас занят другой операцией. Попробуйте повторить действие.";

        if (normalized.StartsWith("Action '", StringComparison.Ordinal) &&
            normalized.Contains("' is not allowed in state '", StringComparison.Ordinal))
            return "Это действие недоступно на текущем этапе раунда.";

        return normalized switch
        {
            "Insufficient funds." => "Недостаточно средств на балансе.",
            "Bet out of table limits." => "Ставка выходит за лимиты стола.",
            "Bet amount must be positive." => "Сумма ставки должна быть больше нуля.",
            "Player has already placed a bet this round." => "Вы уже сделали ставку в этом раунде.",
            "No bets placed." => "Ставки ещё не сделаны.",
            "At least 2 players are required at the table to start." => "Для начала раунда за столом должно быть минимум 2 активных игрока.",
            "At least 2 players must place bets." => "Для раздачи минимум 2 игрока должны сделать ставки.",
            "Split is not allowed." => "Разделение (сплит) сейчас невозможно.",
            "Max splits reached." => "Достигнуто максимальное число сплитов.",
            "Double is not allowed." => "Удвоение сейчас невозможно.",
            "Double after split is not allowed." => "Удвоение после сплита запрещено правилами стола.",
            "Surrender is not allowed." => "Отказ от руки (сдача) запрещён правилами стола.",
            "Surrender only as first action." => "Сдаться можно только первым действием.",
            "It is not your turn for this hand." => "Сейчас ход другого игрока или другой руки.",
            "No active hand." => "Нет активной руки для выполнения действия.",
            "Previous round is still in progress." => "Предыдущий раунд ещё не завершён.",
            "Round already completed." => "Раунд уже завершён.",
            "Round already cancelled." => "Раунд уже отменён.",
            "Round not found." => "Раунд не найден или уже завершён.",
            "Table not found." => "Стол не найден.",
            "Table is not active." => "Этот стол сейчас неактивен.",
            "Table session not found." => "Игровая сессия стола не найдена.",
            "Table is full." => "За столом нет свободных мест (максимум 7 игроков).",
            "Player not found." => "Игрок не найден.",
            "Player is not active." => "Аккаунт игрока неактивен.",
            "Player is not seated at this table." => "Игрок не сидит за этим столом.",
            "Player session is not authenticated." => "Сессия игрока не авторизована. Войдите заново.",
            "Player session mismatch." => "Ошибка сессии игрока. Обновите страницу.",
            "Invalid username/email or password." => "Неверный логин/email или пароль.",
            "Username must be between 3 and 50 characters." => "Имя игрока должно содержать от 3 до 50 символов.",
            "Invalid email address." => "Указан некорректный адрес электронной почты.",
            "Password must be at least 4 characters." => "Пароль должен содержать минимум 4 символа.",
            "Username is already taken." => "Это имя игрока уже занято.",
            "Email is already registered." => "Этот email уже зарегистрирован.",
            "Only the table host can cancel the round." => "Отменить раунд может только хост стола.",
            "Shoe is empty." => "В шузе закончились карты.",
            _ => normalized
        };
    }

    private static string NormalizeExceptionMessage(string message)
    {
        var normalized = message.Trim();

        var paramIdx = normalized.IndexOf(" (Parameter '", StringComparison.Ordinal);
        if (paramIdx > 0)
            normalized = normalized[..paramIdx].TrimEnd();

        var legacyParamIdx = normalized.IndexOf("\nParameter name:", StringComparison.Ordinal);
        if (legacyParamIdx > 0)
            normalized = normalized[..legacyParamIdx].TrimEnd();

        return normalized;
    }
}