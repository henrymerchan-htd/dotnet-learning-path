// =====================================================================
//  Day 3: interfaces, abstract classes, virtual/override, sealed,
//         composition over inheritance
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Abstract class + virtual/override → polymorphism
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. abstract / virtual / override ===");
List<Animal> animals = [new Dog("Rex"), new Cat("Tom"), new Fish("Nemo")];

foreach (Animal animal in animals)
{
    // Same call, different behaviour: each object answers with ITS OWN version.
    Console.WriteLine(animal.Introduce());
}
// new Animal("x");          // ❌ abstract class: can't be created directly

// ---------------------------------------------------------------------
// 2. Interfaces: "can-do" contracts; a class can implement many
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Interfaces ===");
List<ISwimmer> swimmers = [new Duck(), new Penguin()];
foreach (ISwimmer swimmer in swimmers)
{
    Console.WriteLine(swimmer.Swim());
}

List<IPrintable> printables = [new Invoice(250m), new Duck()];   // unrelated classes, same ability
foreach (IPrintable p in printables)
{
    Console.WriteLine(p.Print());
}

// ---------------------------------------------------------------------
// 3. sealed: nobody can inherit from this class
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. sealed ===");
var settings = new AppSettings();
Console.WriteLine(settings.Theme);
// class MySettings : AppSettings { }   // ❌ error: cannot derive from sealed type

// ---------------------------------------------------------------------
// 4. Composition over inheritance: "has-a" instead of "is-a"
//    The service RECEIVES a notifier (any INotifier) instead of inheriting one.
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Composition ===");
var byEmail = new AppointmentService(new EmailNotifier());
var bySms = new AppointmentService(new SmsNotifier());
byEmail.Book("ana@mail.com");
bySms.Book("555-1234");


// =====================================================================
//  TYPES
// =====================================================================

// ---- 1. Inheritance ----
public abstract class Animal(string name)
{
    public string Name { get; } = name;

    public abstract string Speak();                       // NO body: every child MUST override it

    public virtual string Move() => "walks";              // a default: children MAY override it

    public string Introduce() => $"{Name} says {Speak()} and {Move()}";   // shared by all
}

public class Dog(string name) : Animal(name)
{
    public override string Speak() => "Woof!";
}

public class Cat(string name) : Animal(name)
{
    public override string Speak() => "Meow!";
}

public class Fish(string name) : Animal(name)
{
    public override string Speak() => "...";
    public override string Move() => "swims";             // replaces the default
}

// ---- 2. Interfaces (names start with I) ----
public interface ISwimmer
{
    string Swim();
}

public interface IFlyer
{
    string Fly();
}

public interface IPrintable
{
    string Print();
}

public class Duck : ISwimmer, IFlyer, IPrintable           // many interfaces, no parent class
{
    public string Swim() => "Duck paddles";
    public string Fly() => "Duck flaps";
    public string Print() => "A duck";
}

public class Penguin : ISwimmer                            // swims, but can't fly
{
    public string Swim() => "Penguin dives fast";
}

public class Invoice(decimal total) : IPrintable
{
    public string Print() => $"Invoice total: {total:C}";
}

// ---- 3. sealed ----
public sealed class AppSettings
{
    public string Theme { get; } = "dark";
}

// ---- 4. Composition ----
public interface INotifier
{
    void Send(string to, string message);
}

public class EmailNotifier : INotifier
{
    public void Send(string to, string message) => Console.WriteLine($"Email to {to}: {message}");
}

public class SmsNotifier : INotifier
{
    public void Send(string to, string message) => Console.WriteLine($"SMS to {to}: {message}");
}

public class AppointmentService(INotifier notifier)        // "has a" notifier: swap it freely
{
    public void Book(string contact) => notifier.Send(contact, "Your appointment is booked");
}
