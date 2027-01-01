namespace CartIQ.Application.Common.Models;

public class Result<T>
{
    public T ResultItem { get; private set; }
    public bool IsSuccess { get; set; }
    public string Error { get; set; }
    
    internal Result(T resultItem, bool isSuccess)
    {
        ResultItem = resultItem;
        IsSuccess = isSuccess;
    }
    
    internal Result(string error)
    {
        IsSuccess = false;
        Error = error;
    }
    
    public static Result<T> Success(T resultItem)
    {
        return new Result<T>(resultItem: resultItem, isSuccess: true);
    }
    
    public static Result<T> Failure(string error)
    {
        return new Result<T>(error);
    }
}