namespace k8s.Operator.Reconciler;

[Flags]
public enum ReconcilePatchIntent
{
    None = 0,
    Status = 1,
    Spec = 2,
    Metadata = 4,
    StatusAndSpec = Status | Spec,
    StatusAndMetadata = Status | Metadata,
    SpecAndMetadata = Spec | Metadata,
    All = Status | Spec | Metadata
}
