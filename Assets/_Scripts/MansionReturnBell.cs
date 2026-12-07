public sealed class MansionReturnBell : HomeAppliance
{
    public override bool CanInteract() => MansionJob.Instance != null && MansionJob.Instance.Working;
    public override string Label => "帰る／取り消し（全員で帰宅）";
    public override void Interact() => MansionJob.Instance?.VoteReturn();
}