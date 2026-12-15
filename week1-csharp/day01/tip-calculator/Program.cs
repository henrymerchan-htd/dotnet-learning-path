// =====================================================================
//  Day 1 BUILD: a CLI tip calculator
//  Reads input with Console.ReadLine() and validates it with TryParse.
//  Run: dotnet run   (in a real terminal, because it asks for input)
// =====================================================================

Console.WriteLine("=== Tip calculator ===");

decimal bill = AskForDecimal("Bill amount: ");          // money → decimal (exact base-10 math)
int tipPercent = AskForInt("Tip % (e.g. 15): ", 0, 100);
int people = AskForInt("Split between how many people? ", 1, 50);

decimal tip = bill * tipPercent / 100m;                 // "m" suffix = decimal literal
decimal total = bill + tip;
decimal perPerson = Math.Round(total / people, 2);      // round to cents

Console.WriteLine();
Console.WriteLine($"Tip:        {tip:C}");              // :C = currency format (uses your regional settings)
Console.WriteLine($"Total:      {total:C}");
Console.WriteLine($"Per person: {perPerson:C}");

// Keeps asking until the user types a valid decimal number.
decimal AskForDecimal(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();              // string? : ReadLine returns null at end of input

        // TryParse never throws: it returns true/false and gives the number through "out".
        if (decimal.TryParse(input, out decimal value) && value >= 0)
        {
            return value;
        }

        Console.WriteLine("  Please enter a positive number.");
    }
}

// Keeps asking until the user types a whole number between min and max.
int AskForInt(string prompt, int min, int max)
{
    while (true)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();

        if (int.TryParse(input, out int value) && value >= min && value <= max)
        {
            return value;
        }

        Console.WriteLine($"  Please enter a whole number between {min} and {max}.");
    }
}
