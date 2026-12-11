using System;

public enum DocumentFlaw
{
    None,               // у гражданских Ч всЄ в пор€дке
    FlagPortMismatch,   // флаг не соответствует порту приписки
    CargoMismatch,      // груз невозможен дл€ этого порта
    ExpiredDate,        // дата выдачи слишком стара€
    MissingFields       // пустые пол€
}