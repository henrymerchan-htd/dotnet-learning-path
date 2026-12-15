
var pt = (X: 1, Y: 2);

var slope = (double)pt.Y / (double)pt.X;
Console.WriteLine($"A line from the origin to the point {pt} has a slope of {slope}.");

pt.X = pt.X + 5;
Console.WriteLine($"The point is now at {pt}.");

var pt2 = pt with { Y = 10 };
Console.WriteLine($"The point 'pt2' is at {pt2}.");

var subscript = (A: 0, B: 0);
subscript = pt;
Console.WriteLine(subscript);

var namedData = (Name: "Morning observation", Temp: 17, Wind: 4);
var person = (FirstName: "", LastName: "");
var order = (Product: "guitar picks", style: "triangle", quantity: 500, UnitPrice: 0.10m);

// A record is a named type: reusable, prints nicely, compares by value.
Point pt3 = new Point(1, 2);

var pt4 = pt3 with { X = 3 };   // copy with one change; pt3 is untouched
Console.WriteLine(pt4);         // Point { X = 3, Y = 2 }

// Type declarations (record, class, enum...) must come AFTER all top-level statements
// (otherwise: error CS8803).
public record Point(int X, int Y);
