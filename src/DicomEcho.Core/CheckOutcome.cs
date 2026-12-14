namespace DicomEcho.Core;

/// <summary>Итог проверки DICOM-узла (Ping или Echo).</summary>
public enum CheckOutcome
{
    /// <summary>Ping: TCP-соединение установлено. Echo: C-ECHO-RSP со статусом Success.</summary>
    Success,

    /// <summary>Echo: ответ получен, но статус отличается от Success.</summary>
    StatusFailure,

    /// <summary>Echo: сервер отклонил ассоциацию (A-ASSOCIATE-RJ).</summary>
    AssociationRejected,

    /// <summary>Echo: ассоциация прервана (A-ABORT) или соединение закрыто сервером.</summary>
    AssociationAborted,

    /// <summary>Хост не найден, соединение отклонено или сеть недоступна.</summary>
    NetworkError,

    /// <summary>Нет ответа за отведённое время.</summary>
    Timeout,

    /// <summary>Проверка отменена пользователем.</summary>
    Cancelled,

    /// <summary>Прочие ошибки.</summary>
    Error,
}
