namespace CommitDungeon.History;

/// <summary>Decides which commits become rooms, and on which floor.</summary>
public static class FloorPlan
{
    public const int RoomsPerFloor = 8;
    public const int MaxFloors = 7;
    public const int MaxRooms = RoomsPerFloor * MaxFloors;

    /// <summary>Big repositories are sampled down to this many commits, so that starting a game stays quick.</summary>
    public const int MaxCandidates = MaxRooms * 3;

    /// <summary>
    /// Splits the history (newest first) into floors. The last room of every floor is the boss room:
    /// the biggest diff of that floor, or the very first commit on the last floor.
    /// </summary>
    public static List<List<CommitInfo>> Create(IReadOnlyList<CommitInfo> commits)
    {
        var rooms = Math.Min(commits.Count, MaxRooms);
        var floorCount = Math.Max(1, (rooms + RoomsPerFloor - 1) / RoomsPerFloor);
        var floors = new List<List<CommitInfo>>();

        for (var f = 0; f < floorCount; f++)
        {
            var from = (int)((long)f * commits.Count / floorCount);
            var to = (int)((long)(f + 1) * commits.Count / floorCount);
            var slice = commits.Skip(from).Take(to - from).ToList();

            var boss = f == floorCount - 1 ? slice[^1] : slice.MaxBy(c => c.Lines)!;
            slice.Remove(boss);
            floors.Add([.. CommitLog.Sample(slice, RoomsPerFloor - 1), boss]);
        }
        return floors;
    }
}
