//calculator exercise that reads input with Console.ReadLine() and parses with int.TryParse
//then performs the operation and prints the result

void Calculator()
{
    Console.WriteLine("Enter a number:");
    string input = Console.ReadLine();
    int number = int.Parse(input);
    Console.WriteLine("Enter another number:");
    input = Console.ReadLine();
    int number2 = int.Parse(input);
    Console.WriteLine("Enter an operation:");
    string operation = Console.ReadLine();
    int result = 0;
    switch (operation)
    {
        case "+":
            result = number + number2;
            break;
        case "-":
            result = number - number2;
            break;
    }
    Console.WriteLine($"The result is {result}");
}

Calculator();