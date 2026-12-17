namespace LibraryApi.Models;

// "Anything with an Id" (the C# version of TS's `T extends { id: number }`).
// The generic repository needs it so it can read and set entity.Id.
public interface IEntity
{
    int Id { get; set; }
}
