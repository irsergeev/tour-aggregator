namespace TourAggregator.Domain.Metadata;

public static class ActivityTypeCatalog
{
    public static readonly IReadOnlyList<string> Vpoxod =
    [
        "Вело",
        "Водный",
        "Пешие",
        "На байдарках",
        "Восхождения",
        "Сплав",
        "Лыжные",
        "На выходные",
        "Автопутешествия",
        "Мультитуры"
    ];

    public static readonly IReadOnlyList<string> Vostok =
    [
        "Обзорные экскурсии",
        "Многодневные туры",
        "Бронирование жилья",
        "Рыбалка и сафари",
        "Прокат оборудования"
    ];

    public static readonly IReadOnlyList<string> TurclubPik =
    [
        "Пеший поход",
        "Восхождение",
        "Сплав",
        "Вело",
        "Сап",
        "Каяк",
        "Горные лыжи",
        "Сноуборд",
        "Автотур",
        "Треккинг"
    ];
}
