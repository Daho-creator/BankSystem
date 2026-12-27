using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;

namespace BankSystem.Configuration;

public static class RegistrationInputFilters
{
    public static string FilterFullName(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsLetter(ch) || ch is ' ' or '-' or '.' or '\'')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    public static string FilterPhone(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (ch is >= '0' and <= '9')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    public static string FilterPassport(string? value) => FilterPhone(value);
}
