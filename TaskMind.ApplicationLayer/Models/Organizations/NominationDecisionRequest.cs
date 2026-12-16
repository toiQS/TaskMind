namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Decision to accept or decline a student nomination, with an optional note.
/// <para>VI: Quyết định chấp nhận hoặc từ chối đề cử học viên.</para>
/// </summary>
public sealed record NominationDecisionRequest(string Decision, string Note);
