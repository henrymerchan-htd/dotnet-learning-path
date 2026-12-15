List<string> names = ["Pepe", "Ana", "Felipe"];


names.Add("Maria");
foreach (var name in names)
{
    Console.WriteLine($"Hello {name.ToUpper()}!");
}