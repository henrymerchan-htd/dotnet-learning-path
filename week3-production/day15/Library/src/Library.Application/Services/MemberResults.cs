using Library.Application.Dtos;

namespace Library.Application.Services;

// Day 10 Step 7: the possible outcomes of "create a member".
public enum CreateMemberStatus
{
    Created,
    EmailTaken
}

public record CreateMemberResult(CreateMemberStatus Status, MemberResponse? Member = null);
