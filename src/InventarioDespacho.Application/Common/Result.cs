namespace InventarioDespacho.Application.Common;

/// <summary>
/// Resultado de una operación de negocio que puede fallar de forma "esperada"
/// (ej. stock insuficiente, producto inactivo) sin recurrir a excepciones.
/// Los Services de Application devuelven este tipo en vez de lanzar excepciones
/// para los casos que la UI debe poder mostrar como un mensaje comprensible
/// (sección 27 del documento de arquitectura).
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public string? Error { get; }

    protected Result(bool isSuccess, string? error)
    {
        if (isSuccess && error is not null)
        {
            throw new InvalidOperationException("Un resultado exitoso no puede tener un mensaje de error.");
        }

        if (!isSuccess && string.IsNullOrWhiteSpace(error))
        {
            throw new InvalidOperationException("Un resultado fallido debe incluir un mensaje de error.");
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);

    public static Result Failure(string error) => new(false, error);

    public static Result<T> Success<T>(T value) => new(value, true, null);

    public static Result<T> Failure<T>(string error) => new(default, false, error);
}

/// <summary>
/// Variante de <see cref="Result"/> que además transporta un valor cuando la
/// operación tiene éxito (ej. el DTO del movimiento recién creado).
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, string? error) : base(isSuccess, error)
    {
        _value = value;
    }

    /// <summary>
    /// Valor devuelto por la operación. Solo debe leerse cuando <see cref="Result.IsSuccess"/> es true.
    /// </summary>
    public T Value =>
        IsSuccess
            ? _value!
            : throw new InvalidOperationException("No se puede acceder a Value cuando el resultado es un fallo.");
}
