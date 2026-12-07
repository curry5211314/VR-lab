public sealed class MarketRestockProgress
{
    private readonly int perSide;
    private readonly int[] stocked = new int[2];

    public MarketRestockProgress(int perSide)
    {
        if (perSide < 1) throw new System.ArgumentOutOfRangeException(nameof(perSide));
        this.perSide = perSide;
    }

    public int StockedCount => stocked[0] + stocked[1];
    public int StockedOnSide(int side) => stocked[side];
    public bool IsComplete => StockedCount == perSide * 2;
    public bool SideComplete(int side) => stocked[side] == perSide;

    public bool TryStock(int side, int targetIndex)
    {
        if (SideComplete(side) || targetIndex != stocked[side] + 1) return false;

        stocked[side]++;
        return true;
    }
}
