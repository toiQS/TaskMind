namespace TaskMind.DomainLayer.TaskMind.Domain.Enums;

public enum ProjectTopicTeamStatus
{
    Pending,
    Approved,
    Rejected
}

public enum StudentNominationStatus
{
    AwaitingSchoolReview,
    Pending,
    InterviewInvited,
    Rejected
}

public enum StudentNominationSource
{
    Teacher,
    Student
}

public enum CompanyCollaborationType
{
    ProjectInvitation,
    ExternalRequest
}

public enum CompanyCollaborationStatus
{
    Pending,
    Accepted,
    Rejected
}
