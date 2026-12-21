using LibraryApi.Dtos;

namespace LibraryApi.Services;

// Day 10 Step 7: members now have a WRITE with a business rule (unique email) → a service.
public interface IMemberService
{
    Task<MemberResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<CreateMemberResult> CreateAsync(CreateMemberRequest request, CancellationToken cancellationToken = default);
}
