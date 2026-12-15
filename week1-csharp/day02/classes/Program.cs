

var p1 = new Person("John", "Doe", new DateOnly(1990, 1, 1));
var p2 = new Person("Jane", "Doe", new DateOnly(1992, 2, 2));

List<Person> people = new List<Person>() { p1, p2 };

Console.WriteLine(people.Count);

public class Person(string firstName, string lastName, DateOnly birthDate) {
    public string FirstName { get;  } = firstName;
    public string LastName { get;  } = lastName;
    public DateOnly BirthDate { get;  } = birthDate;
}