public sealed class MarketRestockProgress
{
    private readonly int perSide;
    private readonly int[] attempted = new int[2];

    public MarketRestockProgress(int perSide)
    {
        if (perSide < 1) throw new System.ArgumentOutOfRangeException(nameof(perSide));
        this.perSide = perSide;
    }

    public int StockedCount { get; private set; }
    public int NextSlot(int side) => attempted[side] + 1;
    public bool IsComplete => SideComplete(0) && SideComplete(1);
    public bool SideComplete(int side) => attempted[side] == perSide;

    public bool TryResolve(int side, int targetIndex, bool hit)
    {
        if (SideComplete(side) || targetIndex != NextSlot(side)) return false;

        attempted[side]++;
        if (hit) StockedCount++;
        return true;
    }
}
