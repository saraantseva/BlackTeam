namespace BlackTeam.UI.Services;

public static class GameLocalization
{
    public static string Variant(string? variant) => variant switch
    {
        "American" => "Американский",
        "European" => "Европейский",
        "Spanish" => "Испанский",
        "DoubleExposure" => "Двойное открытие",
        "Pontoon" => "Понтун",
        _ => variant ?? "Неизвестно"
    };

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

    public static string BetType(string? type) => type switch
    {
        "Main" => "Основная",
        "Insurance" => "Страховка",
        "SidePair" => "Пара",
        "SideOverUnder13" => "Больше/меньше 13",
        "SideRoyalMatch" => "Королевская пара",
        _ => type ?? ""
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

    public static string Error(string? message) => message switch
    {
        "Insufficient funds." => "Недостаточно средств на балансе.",
        "Bet out of table limits." => "Ставка выходит за лимиты стола.",
        "Player has already placed a bet this round." => "Вы уже сделали ставку в этом раунде.",
        "At least 2 players must place bets." => "Для раздачи минимум 2 игрока должны сделать ставки.",
        "Split is not allowed." => "Разделение (сплит) сейчас невозможно.",
        "Max splits reached." => "Достигнуто максимальное число сплитов.",
        "Double is not allowed." => "Удвоение сейчас невозможно.",
        "Double after split is not allowed." => "Удвоение после сплита запрещено правилами стола.",
        "Surrender is not allowed." => "Отказ от руки (сдача) запрещён правилами стола.",
        "Surrender only as first action." => "Сдаться можно только первым действием.",
        "It is not your turn for this hand." => "Сейчас ход другого игрока или другой руки.",
        "Previous round is still in progress." => "Предыдущий раунд ещё не завершён.",
        "Table is full." => "За столом нет свободных мест (максимум 7 игроков).",
        "Player is not seated at this table." => "Игрок не сидит за этим столом.",
        "Player session is not authenticated." => "Сессия игрока не авторизована. Выберите игрока заново.",
        "Player session mismatch." => "Ошибка сессии игрока. Обновите страницу.",
        _ => message ?? "Произошла ошибка."
    };
}
