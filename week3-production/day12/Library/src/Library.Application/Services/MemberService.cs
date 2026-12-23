using Library.Application.Abstractions;
using Library.Application.Dtos;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.Application.Services;

public class MemberService : IMemberService
{
    private readonly IRepository<Member> _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MemberService> _logger;

    public MemberService(IRepository<Member> repository, TimeProvider timeProvider, ILogger<MemberService> logger)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<MemberResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _repository.GetByIdAsync(id, MemberResponse.Projection, cancellationToken);

    public async Task<CreateMemberResult> CreateAsync(CreateMemberRequest request, CancellationToken cancellationToken = default)
    {
        string email = request.NormalizedEmail;

        // CHECK FIRST: the normal case ("this email is already used") gets a clear,
        // specific answer → 409 "Email already in use".
        if (await _repository.AnyAsync(m => m.Email == email, cancellationToken))
        {
            _logger.LogWarning("Could not create member: email {Email} is already in use", email);
            return new CreateMemberResult(CreateMemberStatus.EmailTaken);
        }

        // ...but the check is NOT enough on its own. Two requests with the same email at the
        // SAME moment can both pass the check above, and then both INSERT. The UNIQUE index
        // on Email makes SQL Server reject the second INSERT → DbUpdateException.
        // We don't catch it here: DatabaseExceptionHandler (Step 7) turns it into a 409.
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        Member created = await _repository.AddAsync(request.ToEntity(now), cancellationToken);

        _logger.LogInformation("Created member {MemberId} {Email}", created.Id, created.Email);
        return new CreateMemberResult(CreateMemberStatus.Created, MemberResponse.FromEntity(created));
    }
}
