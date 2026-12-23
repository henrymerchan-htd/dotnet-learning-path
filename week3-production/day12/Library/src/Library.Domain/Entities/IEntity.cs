namespace Library.Domain.Entities;

// "Anything with an Id" (the C# version of TS's `T extends { id: number }`).
// Every entity has an identity. The generic repository (Application) relies on it.
public interface IEntity
{
    int Id { get; set; }
}
