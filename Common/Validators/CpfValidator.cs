namespace desafioMyde.Common.Validators;


public static class CpfValidator
{
    public static bool IsValid(string? cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return false;

        // Keep only digits
        var digits = new string(cpf.Where(char.IsDigit).ToArray());

        if (digits.Length != 11)
            return false;

        // Reject known invalid sequences (all same digit)
        if (digits.Distinct().Count() == 1)
            return false;

        // Validate first check digit
        if (!ValidateDigit(digits, 9))
            return false;

        // Validate second check digit
        if (!ValidateDigit(digits, 10))
            return false;

        return true;
    }

    private static bool ValidateDigit(string digits, int position)
    {
        var sum = 0;
        for (var i = 0; i < position; i++)
            sum += (digits[i] - '0') * (position + 1 - i);

        var remainder = sum % 11;
        var expected = remainder < 2 ? 0 : 11 - remainder;

        return (digits[position] - '0') == expected;
    }
}

