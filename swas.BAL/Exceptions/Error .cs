namespace swas.BAL
{
    public class Error
    {
        public static int ExceptionHandle(string message)
        {
            // Call centralized error logging function
            return global::swas.BAL.Utility.Error.ExceptionHandle(message);
        }
    }
}