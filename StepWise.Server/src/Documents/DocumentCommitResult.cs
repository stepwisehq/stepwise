using StepWise.Dto;

namespace StepWise.Documents;

public union DocumentCommitResult(SavedDocumentCommit, DuplicateDocumentCommit, RejectedDocumentCommit);

public record SavedDocumentCommit(ICommit Commit);
public record DuplicateDocumentCommit(ICommit Commit);
public record RejectedDocumentCommit(string Reason);
